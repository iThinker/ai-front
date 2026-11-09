#include "GameChatWidget.h"
#include "Blueprint/WidgetTree.h"
#include "Components/Button.h"
#include "Components/CheckBox.h"
#include "Components/EditableTextBox.h"
#include "Components/TextBlock.h"
#include "Components/VerticalBox.h"
#include "Dom/JsonValue.h"
#include "Dom/JsonObject.h"
#include "Serialization/JsonSerializer.h"
#if WITH_DEV_AUTOMATION_TESTS
#include "Misc/AutomationTest.h"
#endif

namespace
{
int64 NextRequestId = 0;

FString Schema(const TSharedPtr<FJsonValue>& Value)
{
    switch (Value->Type)
    {
    case EJson::Object:
    {
        TArray<FString> Keys;
        Value->AsObject()->Values.GetKeys(Keys);
        Keys.Sort();
        FString Result = TEXT("{");
        for (const FString& Key : Keys)
            Result += FString::Printf(TEXT("%d:"), Key.Len()) + Key + TEXT(":") + Schema(Value->AsObject()->Values[Key]) + TEXT(";");
        return Result + TEXT("}");
    }
    case EJson::Array:
    {
        TArray<FString> Types;
        for (const auto& Item : Value->AsArray()) Types.AddUnique(Schema(Item));
        Types.Sort();
        return TEXT("[") + FString::Join(Types, TEXT("|")) + TEXT("]");
    }
    case EJson::String: return TEXT("string");
    case EJson::Number: return TEXT("number");
    case EJson::Boolean: return TEXT("boolean");
    default: return TEXT("null");
    }
}

bool IsBoundedJson(const FString& Json, FString& OutSchema, FString& OutCanonical)
{
    if (Json.Len() > 16384 || FTCHARToUTF8(*Json).Length() > 16384) return false;
    int32 Depth = 0;
    bool InString = false, Escaped = false;
    for (TCHAR Ch : Json)
    {
        if (InString)
        {
            if (Escaped) Escaped = false;
            else if (Ch == TEXT('\\')) Escaped = true;
            else if (Ch == TEXT('"')) InString = false;
        }
        else if (Ch == TEXT('"')) InString = true;
        else if (Ch == TEXT('{') || Ch == TEXT('[')) { if (++Depth > 8) return false; }
        else if (Ch == TEXT('}') || Ch == TEXT(']')) { if (--Depth < 0) return false; }
    }
    TSharedPtr<FJsonValue> Value;
    auto Reader = TJsonReaderFactory<>::Create(Json);
    if (Depth != 0 || InString || !FJsonSerializer::Deserialize(Reader, Value) || !Value.IsValid()
        || (Value->Type != EJson::Object && Value->Type != EJson::Array)) return false;
    OutSchema = Schema(Value);
    OutCanonical.Empty();
    auto Writer = TJsonWriterFactory<>::Create(&OutCanonical);
    return Value->Type == EJson::Object
        ? FJsonSerializer::Serialize(Value->AsObject().ToSharedRef(), Writer)
        : FJsonSerializer::Serialize(Value->AsArray(), Writer);
}

bool ReplyWithinLimit(int32 Received, int32 Next) { return Next <= 65536 - Received; }

bool ContextChangeCancels(bool Valid, const FString& PreviousSchema, const FString& NewSchema)
{
    return !Valid || (!PreviousSchema.IsEmpty() && PreviousSchema != NewSchema);
}
}

#if WITH_DEV_AUTOMATION_TESTS
IMPLEMENT_SIMPLE_AUTOMATION_TEST(FGameChatContextUpdateTest, "GameChat.Context.UpdatePolicy", EAutomationTestFlags::EditorContext | EAutomationTestFlags::EngineFilter)
bool FGameChatContextUpdateTest::RunTest(const FString& Parameters)
{
    FString Original, ValuesChanged, FieldsChanged, Canonical;
    TestTrue(TEXT("Original snapshot is valid"), IsBoundedJson(TEXT("{\"health\":100,\"location\":\"A\"}"), Original, Canonical));
    TestTrue(TEXT("Value update is valid"), IsBoundedJson(TEXT("{\"health\":90,\"location\":\"B\"}"), ValuesChanged, Canonical));
    TestTrue(TEXT("Expanded snapshot is valid"), IsBoundedJson(TEXT("{\"health\":90,\"location\":\"B\",\"level\":1}"), FieldsChanged, Canonical));
    TestFalse(TEXT("Value update preserves active request"), ContextChangeCancels(true, Original, ValuesChanged));
    TestTrue(TEXT("Scope change cancels active request"), ContextChangeCancels(true, Original, FieldsChanged));
    TestTrue(TEXT("Invalid update cancels active request"), ContextChangeCancels(false, Original, FString()));
    TestTrue(TEXT("Response at limit is accepted"), ReplyWithinLimit(65530, 6));
    TestFalse(TEXT("Response over limit is rejected"), ReplyWithinLimit(65530, 7));
    FString DuplicateScope, ReparsedScope, Reparsed;
    if (IsBoundedJson(TEXT("{\"a\":1,\"\\u0061\":2}"), DuplicateScope, Canonical))
    {
        TestTrue(TEXT("Canonical snapshot is parsed"), IsBoundedJson(Canonical, ReparsedScope, Reparsed));
        TestEqual(TEXT("Canonical snapshot preserves approved structure"), DuplicateScope, ReparsedScope);
    }
    return true;
}
#endif

void UGameChatWidget::NativeOnInitialized()
{
    Super::NativeOnInitialized();
    if (!WidgetTree->RootWidget)
    {
        auto* Box = WidgetTree->ConstructWidget<UVerticalBox>();
        WidgetTree->RootWidget = Box;
        Status = WidgetTree->ConstructWidget<UTextBlock>(); Box->AddChildToVerticalBox(Status);
        Transcript = WidgetTree->ConstructWidget<UTextBlock>(); Box->AddChildToVerticalBox(Transcript);
        auto* Label = WidgetTree->ConstructWidget<UTextBlock>(); Label->SetText(FText::FromString(TEXT("Share current game state"))); Box->AddChildToVerticalBox(Label);
        Scope = WidgetTree->ConstructWidget<UTextBlock>(); Box->AddChildToVerticalBox(Scope);
        Consent = WidgetTree->ConstructWidget<UCheckBox>(); Box->AddChildToVerticalBox(Consent);
        Input = WidgetTree->ConstructWidget<UEditableTextBox>(); Box->AddChildToVerticalBox(Input);
        SendButton = WidgetTree->ConstructWidget<UButton>(); Box->AddChildToVerticalBox(SendButton);
        auto* SendLabel = WidgetTree->ConstructWidget<UTextBlock>(); SendLabel->SetText(FText::FromString(TEXT("Send"))); SendButton->AddChild(SendLabel);
        auto* Preview = WidgetTree->ConstructWidget<UButton>(); Box->AddChildToVerticalBox(Preview);
        auto* PreviewLabel = WidgetTree->ConstructWidget<UTextBlock>(); PreviewLabel->SetText(FText::FromString(TEXT("Review game state"))); Preview->AddChild(PreviewLabel);
        Preview->OnClicked.AddDynamic(this, &UGameChatWidget::RefreshPreview);
        auto* Stop = WidgetTree->ConstructWidget<UButton>(); Box->AddChildToVerticalBox(Stop);
        auto* StopLabel = WidgetTree->ConstructWidget<UTextBlock>(); StopLabel->SetText(FText::FromString(TEXT("Stop"))); Stop->AddChild(StopLabel);
        auto* Clear = WidgetTree->ConstructWidget<UButton>(); Box->AddChildToVerticalBox(Clear);
        auto* ClearLabel = WidgetTree->ConstructWidget<UTextBlock>(); ClearLabel->SetText(FText::FromString(TEXT("Clear"))); Clear->AddChild(ClearLabel);
        SendButton->OnClicked.AddDynamic(this, &UGameChatWidget::OnSend);
        Stop->OnClicked.AddDynamic(this, &UGameChatWidget::CancelRequest);
        Clear->OnClicked.AddDynamic(this, &UGameChatWidget::ClearChat);
        Consent->OnCheckStateChanged.AddDynamic(this, &UGameChatWidget::OnConsentChanged);
    }
    UpdateScope();
}

void UGameChatWidget::NativeConstruct()
{
    Super::NativeConstruct();
    if (Session) Session->Event.AddUniqueDynamic(this, &UGameChatWidget::OnEvent);
    UpdateStatus();
}

void UGameChatWidget::NativeDestruct()
{
    CloseChat();
    if (Session) Session->Event.RemoveDynamic(this, &UGameChatWidget::OnEvent);
    Super::NativeDestruct();
}

void UGameChatWidget::SetSession(UGameChatSession* NewSession)
{
    CancelRequest();
    RevokeConsent();
    ClearContext();
    if (Session) Session->Event.RemoveDynamic(this, &UGameChatWidget::OnEvent);
    Session = NewSession;
    if (Session) Session->Event.AddUniqueDynamic(this, &UGameChatWidget::OnEvent);
    UpdateStatus();
}

void UGameChatWidget::OpenChat()
{
    CloseChat();
    bChatOpen = true;
    SetVisibility(ESlateVisibility::Visible);
    RefreshContext();
}

void UGameChatWidget::RefreshPreview()
{
    if (!bChatOpen) return;
    ClearContext();
    RefreshContext();
}

void UGameChatWidget::CloseChat()
{
    bChatOpen = false;
    RevokeConsent();
    ClearContext();
    SetVisibility(ESlateVisibility::Collapsed);
}

void UGameChatWidget::RefreshContext()
{
    if (!bChatOpen) return;
    bSnapshotProvided = false;
    bRequestingContext = true;
    ContextRequested();
    bRequestingContext = false;
    if (!bSnapshotProvided) { RevokeConsent(); ClearContext(); }
}

bool UGameChatWidget::SetContextJson(const FString& Json)
{
    if (!bChatOpen || (!bRequestingContext && (!Consent || !Consent->IsChecked()))) return false;
    bSnapshotProvided = true;
    ++Revision;
    FString NewSchema, Canonical;
    const bool Valid = IsBoundedJson(Json, NewSchema, Canonical) && FTCHARToUTF8(*(Canonical + Guidance)).Length() <= 16384;
    if (ContextChangeCancels(Valid, ContextSchema, NewSchema)) CancelRequest();
    if (!Valid)
    {
        ClearContext();
        return false;
    }
    if (!ContextSchema.IsEmpty() && ContextSchema != NewSchema) RevokeConsent();
    ContextJson = Canonical;
    ContextSchema = NewSchema;
    UpdateScope();
    return true;
}

bool UGameChatWidget::SetGuidance(const FString& Text)
{
    if (Guidance == Text) return true;
    CancelRequest();
    ++Revision;
    RevokeConsent();
    Guidance.Empty();
    if (Text.Len() > 16384 || FTCHARToUTF8(*(Text + ContextJson)).Length() > 16384) { ClearContext(); return false; }
    Guidance = Text;
    UpdateScope();
    return true;
}

void UGameChatWidget::RefreshStatus() { UpdateStatus(); }

void UGameChatWidget::ClearContext()
{
    CancelRequest();
    RevokeConsent();
    ContextJson.Empty();
    ContextSchema.Empty();
    Guidance.Empty();
    ++Revision;
    UpdateScope();
}

void UGameChatWidget::RevokeConsent()
{
    if (Consent && Consent->IsChecked())
    {
        bChangingConsent = true;
        Consent->SetIsChecked(false);
        bChangingConsent = false;
    }
}

void UGameChatWidget::UpdateScope()
{
    if (Scope) Scope->SetText(FText::FromString(TEXT("Fields and types: ") + ContextSchema + TEXT("\nGuidance: ") + Guidance));
}

void UGameChatWidget::CancelRequest()
{
    const int64 OldId = ActiveId;
    ActiveId = 0;
    if (RequestTimer.IsValid()) { FTSTicker::RemoveTicker(RequestTimer); RequestTimer.Reset(); }
    if (OldId && Session) Session->Cancel(OldId);
}

void UGameChatWidget::ClearChat()
{
    CancelRequest();
    if (Transcript) Transcript->SetText(FText::GetEmpty());
    if (Input) Input->SetText(FText::GetEmpty());
}

void UGameChatWidget::OnConsentChanged(bool Enabled)
{
    if (bChangingConsent) return;
    CancelRequest();
    ++Revision;
    if (!Enabled) { ClearContext(); return; }
    if (!bChatOpen) { RevokeConsent(); return; }
    if (ContextJson.IsEmpty()) { RevokeConsent(); AppendTranscript(TEXT("Review game state before sharing.\n")); }
}

void UGameChatWidget::OnSend()
{
    if (!bChatOpen || !Input || !Session || !Session->IsAvailable()) { UpdateStatus(); return; }
    FString Message = Input->GetText().ToString();
    if (Message.Len() > 16384 || Message.TrimStartAndEnd().IsEmpty() || FTCHARToUTF8(*Message).Length() > 16384) return;
    CancelRequest();
    if (Consent && Consent->IsChecked())
    {
        RefreshContext();
        if (!Consent->IsChecked() || ContextJson.IsEmpty()) { AppendTranscript(TEXT("Game state changed or could not be refreshed; review it before sending.\n")); return; }
    }
    ActiveId = ++NextRequestId;
    ReplyBytes = 0;
    RequestTimer = FTSTicker::GetCoreTicker().AddTicker(FTickerDelegate::CreateUObject(this, &UGameChatWidget::RequestTimedOut), 120.0f);
    FGameChatRequest Request;
    Request.Message = Message;
    Request.ContextRevision = Revision;
    Request.HasContext = Consent && Consent->IsChecked() && !ContextJson.IsEmpty();
    if (Request.HasContext) { Request.ContextJson = ContextJson; Request.Guidance = Guidance; }
    Input->SetText(FText::GetEmpty());
    AppendTranscript(TEXT("You: ") + Message + TEXT("\nAssistant: "));
    Session->Send(ActiveId, Request);
}

void UGameChatWidget::OnEvent(int64 RequestId, EGameChatEvent Kind, const FString& Text)
{
    if (!IsInGameThread() || !RequestId || RequestId != ActiveId) return;
    const int32 Bytes = Text.Len() > 65536 ? 65537 : FTCHARToUTF8(*Text).Length();
    if (!ReplyWithinLimit(ReplyBytes, Bytes))
    {
        CancelRequest();
        AppendTranscript(TEXT("Response exceeded the local limit.\n"));
        return;
    }
    ReplyBytes += Bytes;
    if (Kind == EGameChatEvent::Delta) AppendTranscript(Text);
    else
    {
        ActiveId = 0;
        if (RequestTimer.IsValid()) { FTSTicker::RemoveTicker(RequestTimer); RequestTimer.Reset(); }
        if (Kind == EGameChatEvent::Completed) AppendTranscript(Text + TEXT("\n"));
        else if (Kind == EGameChatEvent::Error) AppendTranscript(TEXT("Error: ") + Text + TEXT("\n"));
        else AppendTranscript(TEXT("Cancelled\n"));
    }
}

void UGameChatWidget::AppendTranscript(const FString& Text)
{
    if (!Transcript) return;
    FString History = Transcript->GetText().ToString() + Text;
    while (FTCHARToUTF8(*History).Length() > 262144) History.RightChopInline(FMath::Min(1024, History.Len()));
    Transcript->SetText(FText::FromString(History));
}

bool UGameChatWidget::RequestTimedOut(float DeltaTime)
{
    RequestTimer.Reset();
    if (ActiveId)
    {
        CancelRequest();
        AppendTranscript(TEXT("Request timed out.\n"));
    }
    return false;
}

void UGameChatWidget::UpdateStatus()
{
    const bool Available = Session && Session->IsAvailable();
    if (Status) Status->SetText(FText::FromString(Available ? TEXT("Provider available") : TEXT("Provider unavailable")));
    if (SendButton) SendButton->SetIsEnabled(Available);
}
