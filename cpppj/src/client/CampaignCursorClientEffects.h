// 실제 Client의 장치와 현재 Gump 트리를 같은 캠페인 커서에 공급한다.
#pragma once
#include "client/RawCampaignCursor.h"

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 MakeClientCursorPrepareHooks, BindCampaignCursorGumps, MakeCampaignCursorClientEffects 함수가 있다.
namespace netstorm::client {
class Renderer; // 현재 장치 provider는 화면 재생성 뒤에도 다시 조회한다.
class Client; // 장치·글꼴·설정의 장기 소유자다.
class RawButtonControls; // 현재 표시와 입력이 공유하는 단일 Gump 트리다.
// 현재 트리 선택·재귀 수신·게임 부모 SID·직접 수신을 연결한다. 게임 계산과 전송은 유지한다.
CursorPlacementHooks MakeClientCursorPrepareHooks(Client& client,std::function<Renderer&()> renderer={}); // Session 없는 첫 메뉴도 같은 실제Project/dirty를 호출한다.
// 실제 Client 장치로 캠페인 커서 효과에 현재 Gump 트리를 연결한다.
void BindCampaignCursorGumps(CampaignCursorEffects& effects,RawButtonControls& controls);
// 클라이언트와 트리는 반환한 모든 콜백보다 오래 살아야 한다. 미복원 효과는 기존 입력을 보존한다.
CampaignCursorEffects MakeCampaignCursorClientEffects(Client& client,RawButtonControls& controls,
    CampaignCursorEffects effects={});
}
