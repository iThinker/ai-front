#include "gdextension_interface.h"
#include <CommonCrypto/CommonDigest.h>
#include <Security/Security.h>
#include <errno.h>
#include <fcntl.h>
#include <limits.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <sys/file.h>
#include <sys/stat.h>
#include <unistd.h>

/* Strings/dictionaries are pointers; opaque Variant storage covers both precisions. */
typedef struct { uint64_t data; } Builtin;
typedef struct { uint64_t data[8]; } Variant;
_Static_assert(sizeof(void *) == 8, "Only 64-bit desktop Godot is supported");

enum { STORE_OK = 0, STORE_FAILED = 1, STORE_UNAUTHORIZED = 4, STORE_NO_MEMORY = 6,
       STORE_CANT_OPEN = 19, STORE_INVALID = 31, STORE_BUSY = 44 };
enum Method { SET_NAMESPACE, ACQUIRE, READ, WRITE, DELETE, RELEASE };
enum { MAX_VAULT_BYTES = 4 * 1024 * 1024 };
typedef struct {
    char service[128];
    char lock_path[PATH_MAX];
    int lock_fd;
} Store;

static GDExtensionClassLibraryPtr library;
static GDExtensionInterfaceStringNameNewWithLatin1Chars name_new;
static GDExtensionInterfaceStringNewWithUtf8Chars string_new;
static GDExtensionInterfaceStringToUtf8Chars string_utf8;
static GDExtensionInterfaceVariantNewNil variant_nil;
static GDExtensionInterfaceVariantDestroy variant_destroy;
static GDExtensionInterfaceVariantGetType variant_type;
static GDExtensionInterfaceDictionaryOperatorIndex dictionary_index;
static GDExtensionInterfaceClassdbConstructObject object_new;
static GDExtensionInterfaceObjectSetInstance object_set_instance;
static GDExtensionInterfaceClassdbRegisterExtensionClass2 register_class;
static GDExtensionInterfaceClassdbUnregisterExtensionClass unregister_class;
static GDExtensionInterfaceClassdbRegisterExtensionClassMethod register_method;
static GDExtensionVariantFromTypeConstructorFunc from_type[GDEXTENSION_VARIANT_TYPE_VARIANT_MAX];
static GDExtensionTypeFromVariantConstructorFunc to_type[GDEXTENSION_VARIANT_TYPE_VARIANT_MAX];
static GDExtensionPtrDestructor name_destroy, string_destroy, dictionary_destroy;
static GDExtensionPtrConstructor dictionary_new;

static void clear_bytes(void *data, size_t length) {
    volatile unsigned char *bytes = data;
    while (length--) *bytes++ = 0;
}

static char *utf8(const void *value, size_t maximum) {
    GDExtensionInt length = string_utf8(value, NULL, 0);
    if (length < 0 || (uint64_t)length > maximum) return NULL;
    char *result = calloc((size_t)length + 1, 1);
    if (!result) return NULL;
    string_utf8(value, result, length);
    if (strlen(result) != (size_t)length) { clear_bytes(result, (size_t)length); free(result); return NULL; }
    return result;
}

static int set_namespace(Store *store, const char *value) {
    if (store->lock_fd >= 0) return STORE_BUSY;
    if (!value || !value[0] || strlen(value) > 512) return STORE_INVALID;
    for (const unsigned char *p = (const unsigned char *)value; *p; p++)
        if (*p < 32 || *p == 127) return STORE_INVALID;
    unsigned char digest[CC_SHA256_DIGEST_LENGTH];
    CC_SHA256(value, (CC_LONG)strlen(value), digest);
    char id[CC_SHA256_DIGEST_LENGTH * 2 + 1];
    for (size_t i = 0; i < sizeof(digest); i++) snprintf(id + i * 2, 3, "%02x", digest[i]);
    char directory[PATH_MAX];
    size_t length = confstr(_CS_DARWIN_USER_TEMP_DIR, directory, sizeof(directory));
    if (!length || length > sizeof(directory)) return STORE_CANT_OPEN;
    int written = snprintf(store->lock_path, sizeof(store->lock_path), "%saifront-chatgpt-%s.lock", directory, id);
    if (written < 0 || (size_t)written >= sizeof(store->lock_path)) return STORE_CANT_OPEN;
    snprintf(store->service, sizeof(store->service), "AI-front.Godot.ChatGPT.%s", id);
    return STORE_OK;
}

static int acquire(Store *store) {
    if (!store->service[0]) return STORE_INVALID;
    if (store->lock_fd >= 0) return STORE_BUSY;
    int fd = open(store->lock_path, O_RDWR | O_CREAT | O_CLOEXEC | O_NOFOLLOW, 0600);
    if (fd < 0) return STORE_CANT_OPEN;
    struct stat info;
    if (fstat(fd, &info) || !S_ISREG(info.st_mode) || info.st_uid != getuid() || (info.st_mode & 077) != 0) {
        close(fd);
        return STORE_UNAUTHORIZED;
    }
    if (flock(fd, LOCK_EX | LOCK_NB)) {
        int result = errno == EWOULDBLOCK ? STORE_BUSY : STORE_FAILED;
        close(fd);
        return result;
    }
    store->lock_fd = fd;
    return STORE_OK;
}

static void release(Store *store) {
    if (store->lock_fd >= 0) {
        flock(store->lock_fd, LOCK_UN);
        close(store->lock_fd);
        store->lock_fd = -1;
    }
}

static CFMutableDictionaryRef query(Store *store) {
    CFMutableDictionaryRef result = CFDictionaryCreateMutable(NULL, 0, &kCFTypeDictionaryKeyCallBacks, &kCFTypeDictionaryValueCallBacks);
    CFStringRef service = CFStringCreateWithCString(NULL, store->service, kCFStringEncodingUTF8);
    CFDictionarySetValue(result, kSecClass, kSecClassGenericPassword);
    CFDictionarySetValue(result, kSecAttrService, service);
    CFDictionarySetValue(result, kSecAttrAccount, CFSTR("personal-registration"));
    CFRelease(service);
    return result;
}

static int write_value(Store *store, const char *value) {
    if (store->lock_fd < 0) return STORE_UNAUTHORIZED;
    if (!value || strlen(value) > MAX_VAULT_BYTES) return STORE_INVALID;
    CFMutableDictionaryRef item = query(store);
    CFDataRef data = CFDataCreate(NULL, (const UInt8 *)value, (CFIndex)strlen(value));
    const void *keys[] = { kSecValueData };
    const void *values[] = { data };
    CFDictionaryRef update = CFDictionaryCreate(NULL, keys, values, 1, &kCFTypeDictionaryKeyCallBacks, &kCFTypeDictionaryValueCallBacks);
    OSStatus status = SecItemUpdate(item, update);
    if (status == errSecItemNotFound) {
        CFDictionarySetValue(item, kSecValueData, data);
        status = SecItemAdd(item, NULL);
    }
    CFRelease(update);
    CFRelease(data);
    CFRelease(item);
    return status == errSecSuccess ? STORE_OK : STORE_FAILED;
}

static int delete_value(Store *store) {
    if (store->lock_fd < 0) return STORE_UNAUTHORIZED;
    CFMutableDictionaryRef item = query(store);
    OSStatus status = SecItemDelete(item);
    CFRelease(item);
    return status == errSecSuccess || status == errSecItemNotFound ? STORE_OK : STORE_FAILED;
}

static void dictionary_set(Builtin *dictionary, const char *key, GDExtensionVariantType type, const void *value) {
    Builtin name;
    Variant key_variant;
    string_new(&name, key);
    from_type[GDEXTENSION_VARIANT_TYPE_STRING](&key_variant, &name);
    GDExtensionVariantPtr slot = dictionary_index(dictionary, &key_variant);
    variant_destroy(slot);
    from_type[type](slot, (void *)value);
    variant_destroy(&key_variant);
    string_destroy(&name);
}

static void read_value(Store *store, GDExtensionVariantPtr result) {
    char *value = NULL;
    size_t value_length = 0;
    bool ok = false;
    const char *error = "Protected credential storage could not be read.";
    if (store->lock_fd >= 0) {
        CFMutableDictionaryRef item = query(store);
        CFDictionarySetValue(item, kSecReturnData, kCFBooleanTrue);
        CFDictionarySetValue(item, kSecMatchLimit, kSecMatchLimitOne);
        CFTypeRef found = NULL;
        OSStatus status = SecItemCopyMatching(item, &found);
        if (status == errSecItemNotFound) ok = true;
        else if (status == errSecSuccess && found && CFGetTypeID(found) == CFDataGetTypeID()) {
            CFIndex length = CFDataGetLength(found);
            if (length >= 0 && length <= MAX_VAULT_BYTES) {
                value = calloc((size_t)length + 1, 1);
                if (value) {
                    value_length = (size_t)length;
                    memcpy(value, CFDataGetBytePtr(found), (size_t)length);
                    ok = strlen(value) == (size_t)length;
                }
            }
        }
        if (found) CFRelease(found);
        CFRelease(item);
    }
    Builtin dictionary, text, message;
    dictionary_new(&dictionary, NULL);
    string_new(&text, ok && value ? value : "");
    string_new(&message, ok ? "" : error);
    GDExtensionBool success = ok;
    dictionary_set(&dictionary, "ok", GDEXTENSION_VARIANT_TYPE_BOOL, &success);
    dictionary_set(&dictionary, "value", GDEXTENSION_VARIANT_TYPE_STRING, &text);
    dictionary_set(&dictionary, "error", GDEXTENSION_VARIANT_TYPE_STRING, &message);
    from_type[GDEXTENSION_VARIANT_TYPE_DICTIONARY](result, &dictionary);
    dictionary_destroy(&dictionary);
    string_destroy(&text);
    string_destroy(&message);
    if (value) { clear_bytes(value, value_length); free(value); }
}

static void invoke(enum Method method, Store *store, const void *argument, GDExtensionVariantPtr result) {
    char *text = argument ? utf8(argument, method == SET_NAMESPACE ? 512 : MAX_VAULT_BYTES) : NULL;
    int64_t status = STORE_INVALID;
    switch (method) {
        case SET_NAMESPACE: status = set_namespace(store, text); break;
        case ACQUIRE: status = acquire(store); break;
        case READ: read_value(store, result); return;
        case WRITE: status = write_value(store, text); break;
        case DELETE: status = delete_value(store); break;
        case RELEASE: release(store); variant_nil(result); return;
    }
    if (text) { clear_bytes(text, strlen(text)); free(text); }
    from_type[GDEXTENSION_VARIANT_TYPE_INT](result, &status);
}

static void method_call(void *userdata, GDExtensionClassInstancePtr instance, const GDExtensionConstVariantPtr *args,
                        GDExtensionInt count, GDExtensionVariantPtr result, GDExtensionCallError *error) {
    enum Method method = (enum Method)(intptr_t)userdata;
    int expected = method == SET_NAMESPACE || method == WRITE;
    if (count != expected || (expected && variant_type(args[0]) != GDEXTENSION_VARIANT_TYPE_STRING)) {
        error->error = GDEXTENSION_CALL_ERROR_INVALID_ARGUMENT;
        error->argument = 0;
        error->expected = GDEXTENSION_VARIANT_TYPE_STRING;
        variant_nil(result);
        return;
    }
    error->error = GDEXTENSION_CALL_OK;
    Builtin argument;
    if (expected) to_type[GDEXTENSION_VARIANT_TYPE_STRING](&argument, (void *)args[0]);
    invoke(method, instance, expected ? &argument : NULL, result);
    if (expected) string_destroy(&argument);
}

static void method_ptrcall(void *userdata, GDExtensionClassInstancePtr instance, const GDExtensionConstTypePtr *args, GDExtensionTypePtr result) {
    enum Method method = (enum Method)(intptr_t)userdata;
    Variant returned;
    invoke(method, instance, method == SET_NAMESPACE || method == WRITE ? args[0] : NULL, &returned);
    if (method != RELEASE) to_type[method == READ ? GDEXTENSION_VARIANT_TYPE_DICTIONARY : GDEXTENSION_VARIANT_TYPE_INT](result, &returned);
    variant_destroy(&returned);
}

static GDExtensionObjectPtr create_instance(void *userdata) {
    (void)userdata;
    Store *store = calloc(1, sizeof(Store));
    if (!store) return NULL;
    store->lock_fd = -1;
    Builtin base, name;
    name_new(&base, "RefCounted", false);
    name_new(&name, "AIFrontCredentialStore", false);
    GDExtensionObjectPtr object = object_new(&base);
    object_set_instance(object, &name, store);
    name_destroy(&name);
    name_destroy(&base);
    return object;
}

static void free_instance(void *userdata, GDExtensionClassInstancePtr instance) {
    (void)userdata;
    release(instance);
    free(instance);
}

static void initialize(void *userdata, GDExtensionInitializationLevel level) {
    (void)userdata;
    if (level != GDEXTENSION_INITIALIZATION_SCENE) return;
    Builtin name, base, empty_name, argument_name, empty_string;
    name_new(&name, "AIFrontCredentialStore", false);
    name_new(&base, "RefCounted", false);
    name_new(&empty_name, "", false);
    name_new(&argument_name, "value", false);
    string_new(&empty_string, "");
    /* Internal backend: created through ClassDB, never an editor-visible scene type. */
    GDExtensionClassCreationInfo2 info = { .is_exposed = false, .create_instance_func = create_instance, .free_instance_func = free_instance };
    register_class(library, &name, &base, &info);
    const char *names[] = { "set_namespace", "acquire", "read", "write", "delete", "release" };
    for (int method = SET_NAMESPACE; method <= RELEASE; method++) {
        Builtin method_name;
        name_new(&method_name, names[method], false);
        GDExtensionPropertyInfo argument = { .type = GDEXTENSION_VARIANT_TYPE_STRING, .name = &argument_name, .class_name = &empty_name, .hint_string = &empty_string, .usage = 6 };
        GDExtensionPropertyInfo returned = { .type = method == READ ? GDEXTENSION_VARIANT_TYPE_DICTIONARY : GDEXTENSION_VARIANT_TYPE_INT, .name = &empty_name, .class_name = &empty_name, .hint_string = &empty_string, .usage = 6 };
        GDExtensionClassMethodArgumentMetadata metadata = GDEXTENSION_METHOD_ARGUMENT_METADATA_NONE;
        GDExtensionClassMethodInfo binding = {
            .name = &method_name, .method_userdata = (void *)(intptr_t)method,
            .call_func = method_call, .ptrcall_func = method_ptrcall,
            .method_flags = GDEXTENSION_METHOD_FLAGS_DEFAULT, .has_return_value = method != RELEASE,
            .return_value_info = &returned, .argument_count = method == SET_NAMESPACE || method == WRITE,
            .arguments_info = &argument, .arguments_metadata = &metadata
        };
        register_method(library, &name, &binding);
        name_destroy(&method_name);
    }
    string_destroy(&empty_string);
    name_destroy(&argument_name);
    name_destroy(&empty_name);
    name_destroy(&base);
    name_destroy(&name);
}

static void deinitialize(void *userdata, GDExtensionInitializationLevel level) {
    (void)userdata;
    if (level != GDEXTENSION_INITIALIZATION_SCENE) return;
    Builtin name;
    name_new(&name, "AIFrontCredentialStore", false);
    unregister_class(library, &name);
    name_destroy(&name);
}

/* GDExtension deliberately exposes a generic function pointer discovery ABI. */
#pragma clang diagnostic push
#pragma clang diagnostic ignored "-Wcast-function-type-mismatch"
__attribute__((visibility("default"))) GDExtensionBool aifront_credentials_init(GDExtensionInterfaceGetProcAddress get, GDExtensionClassLibraryPtr instance, GDExtensionInitialization *init) {
    library = instance;
    name_new = (GDExtensionInterfaceStringNameNewWithLatin1Chars)get("string_name_new_with_latin1_chars");
    string_new = (GDExtensionInterfaceStringNewWithUtf8Chars)get("string_new_with_utf8_chars");
    string_utf8 = (GDExtensionInterfaceStringToUtf8Chars)get("string_to_utf8_chars");
    variant_nil = (GDExtensionInterfaceVariantNewNil)get("variant_new_nil");
    variant_destroy = (GDExtensionInterfaceVariantDestroy)get("variant_destroy");
    variant_type = (GDExtensionInterfaceVariantGetType)get("variant_get_type");
    dictionary_index = (GDExtensionInterfaceDictionaryOperatorIndex)get("dictionary_operator_index");
    object_new = (GDExtensionInterfaceClassdbConstructObject)get("classdb_construct_object");
    object_set_instance = (GDExtensionInterfaceObjectSetInstance)get("object_set_instance");
    register_class = (GDExtensionInterfaceClassdbRegisterExtensionClass2)get("classdb_register_extension_class2");
    unregister_class = (GDExtensionInterfaceClassdbUnregisterExtensionClass)get("classdb_unregister_extension_class");
    register_method = (GDExtensionInterfaceClassdbRegisterExtensionClassMethod)get("classdb_register_extension_class_method");
    GDExtensionInterfaceGetVariantFromTypeConstructor from = (GDExtensionInterfaceGetVariantFromTypeConstructor)get("get_variant_from_type_constructor");
    GDExtensionInterfaceGetVariantToTypeConstructor to = (GDExtensionInterfaceGetVariantToTypeConstructor)get("get_variant_to_type_constructor");
    GDExtensionInterfaceVariantGetPtrDestructor destroy = (GDExtensionInterfaceVariantGetPtrDestructor)get("variant_get_ptr_destructor");
    GDExtensionInterfaceVariantGetPtrConstructor construct = (GDExtensionInterfaceVariantGetPtrConstructor)get("variant_get_ptr_constructor");
    const int types[] = { GDEXTENSION_VARIANT_TYPE_BOOL, GDEXTENSION_VARIANT_TYPE_INT, GDEXTENSION_VARIANT_TYPE_STRING, GDEXTENSION_VARIANT_TYPE_DICTIONARY };
    for (size_t i = 0; i < sizeof(types) / sizeof(types[0]); i++) { from_type[types[i]] = from(types[i]); to_type[types[i]] = to(types[i]); }
    name_destroy = destroy(GDEXTENSION_VARIANT_TYPE_STRING_NAME);
    string_destroy = destroy(GDEXTENSION_VARIANT_TYPE_STRING);
    dictionary_destroy = destroy(GDEXTENSION_VARIANT_TYPE_DICTIONARY);
    dictionary_new = construct(GDEXTENSION_VARIANT_TYPE_DICTIONARY, 0);
    init->minimum_initialization_level = GDEXTENSION_INITIALIZATION_SCENE;
    init->initialize = initialize;
    init->deinitialize = deinitialize;
    init->userdata = NULL;
    return true;
}
#pragma clang diagnostic pop
