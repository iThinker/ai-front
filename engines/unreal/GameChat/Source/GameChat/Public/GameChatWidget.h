#pragma once

#include "CoreMinimal.h"
#include "Blueprint/UserWidget.h"
#include "Containers/Ticker.h"
#include "GameChatSession.h"
#include "GameChatWidget.generated.h"

class UButton;
class UCheckBox;
class UEditableTextBox;
class UTextBlock;

/** Starter in-game widget. Supply an authorized session and a game-owned snapshot. */
UCLASS(Blueprintable)
class GAMECHAT_API UGameChatWidget : public UUserWidget
{
    GENERATED_BODY()
public:
    UFUNCTION(BlueprintCallable, Category="Game Chat") void SetSession(UGameChatSession* NewSession);
    /** Shows the widget and asks the game for a fresh snapshot. */
    UFUNCTION(BlueprintCallable, Category="Game Chat") void OpenChat();
    UFUNCTION(BlueprintCallable, Category="Game Chat") void CloseChat();
    /** Capture a fresh local preview after consent was revoked. */
    UFUNCTION(BlueprintCallable, Category="Game Chat") void RefreshPreview();
    /** Sets a JSON object or array, limited with guidance to 16 KiB UTF-8 and 8 nesting levels. */
    UFUNCTION(BlueprintCallable, Category="Game Chat") bool SetContextJson(const FString& Json);
    UFUNCTION(BlueprintCallable, Category="Game Chat") void ClearContext();
    /** Sets optional game-authored guidance, sent only with approved context. */
    UFUNCTION(BlueprintCallable, Category="Game Chat") bool SetGuidance(const FString& Text);
    UFUNCTION(BlueprintCallable, Category="Game Chat") void RefreshStatus();
    UFUNCTION(BlueprintCallable, Category="Game Chat") void CancelRequest();
    UFUNCTION(BlueprintCallable, Category="Game Chat") void ClearChat();
    /** Synchronously provide a fresh, deliberately selected snapshot via SetContextJson. */
    UFUNCTION(BlueprintImplementableEvent, Category="Game Chat") void ContextRequested();
protected:
    virtual void NativeOnInitialized() override;
    virtual void NativeConstruct() override;
    virtual void NativeDestruct() override;
private:
    UFUNCTION() void OnSend();
    UFUNCTION() void OnConsentChanged(bool Enabled);
    UFUNCTION() void OnEvent(int64 RequestId, EGameChatEvent Kind, const FString& Text);
    void UpdateStatus();
    void RefreshContext();
    void RevokeConsent();
    void UpdateScope();
    void AppendTranscript(const FString& Text);
    bool RequestTimedOut(float DeltaTime);
    UPROPERTY() TObjectPtr<UGameChatSession> Session;
    UPROPERTY() TObjectPtr<UTextBlock> Status;
    UPROPERTY() TObjectPtr<UTextBlock> Transcript;
    UPROPERTY() TObjectPtr<UTextBlock> Scope;
    UPROPERTY() TObjectPtr<UEditableTextBox> Input;
    UPROPERTY() TObjectPtr<UCheckBox> Consent;
    UPROPERTY() TObjectPtr<UButton> SendButton;
    FString ContextJson;
    FString Guidance;
    FString ContextSchema;
    bool bChatOpen = false;
    bool bRequestingContext = false;
    bool bSnapshotProvided = false;
    bool bChangingConsent = false;
    int32 ReplyBytes = 0;
    FTSTicker::FDelegateHandle RequestTimer;
    int64 Revision = 0;
    int64 ActiveId = 0;
};
