#include "GameChatSession.h"

void UGameChatOfflineSession::Send_Implementation(int64 RequestId, const FGameChatRequest& Request)
{
    PublishEvent(RequestId, EGameChatEvent::Completed, TEXT("Offline fixture: no AI request was made."));
}
