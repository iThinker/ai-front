#pragma once

#include "CoreMinimal.h"
#include "UObject/Object.h"
#include "GameChatSession.generated.h"

USTRUCT(BlueprintType)
struct GAMECHAT_API FGameChatRequest
{
    GENERATED_BODY()
    UPROPERTY(BlueprintReadOnly, Category="Game Chat") FString Message;
    UPROPERTY(BlueprintReadOnly, Category="Game Chat") int64 ContextRevision = 0;
    UPROPERTY(BlueprintReadOnly, Category="Game Chat") bool HasContext = false;
    UPROPERTY(BlueprintReadOnly, Category="Game Chat") FString ContextJson;
    UPROPERTY(BlueprintReadOnly, Category="Game Chat") FString Guidance;
};

UENUM(BlueprintType)
enum class EGameChatEvent : uint8 { Delta, Completed, Error, Cancelled };

DECLARE_DYNAMIC_MULTICAST_DELEGATE_ThreeParams(FGameChatEvent, int64, RequestId, EGameChatEvent, Kind, const FString&, Text);

/** Inject a provider-specific session. Events must be emitted on the game thread. */
UCLASS(Blueprintable, BlueprintType)
class GAMECHAT_API UGameChatSession : public UObject
{
    GENERATED_BODY()
public:
    UPROPERTY(BlueprintAssignable, Category="Game Chat") FGameChatEvent Event;
    UFUNCTION(BlueprintNativeEvent, BlueprintCallable, Category="Game Chat") bool IsAvailable() const;
    virtual bool IsAvailable_Implementation() const { return false; }
    UFUNCTION(BlueprintNativeEvent, BlueprintCallable, Category="Game Chat") FString AuthState() const;
    virtual FString AuthState_Implementation() const { return TEXT("unavailable"); }
    UFUNCTION(BlueprintNativeEvent, BlueprintCallable, Category="Game Chat") void Send(int64 RequestId, const FGameChatRequest& Request);
    virtual void Send_Implementation(int64 RequestId, const FGameChatRequest& Request) {}
    UFUNCTION(BlueprintNativeEvent, BlueprintCallable, Category="Game Chat") void Cancel(int64 RequestId);
    virtual void Cancel_Implementation(int64 RequestId) {}
    /** Publish a provider event; terminal events are Completed, Error and Cancelled. */
    UFUNCTION(BlueprintCallable, Category="Game Chat") void PublishEvent(int64 RequestId, EGameChatEvent Kind, const FString& Text) { if (IsInGameThread()) Event.Broadcast(RequestId, Kind, Text); }
};

/** Deterministic local demonstration; performs no network or account access. */
UCLASS(BlueprintType)
class GAMECHAT_API UGameChatOfflineSession : public UGameChatSession
{
    GENERATED_BODY()
public:
    virtual bool IsAvailable_Implementation() const override { return true; }
    virtual FString AuthState_Implementation() const override { return TEXT("ready"); }
    virtual void Send_Implementation(int64 RequestId, const FGameChatRequest& Request) override;
};
