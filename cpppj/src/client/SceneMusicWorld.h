// 장면 음악 감독이 곡을 고를 때 묻는 두 월드 조회(희생 의식 중인가, 메타 대기실인가)를 현재 Client 저장소에서 읽는다.
#pragma once
#include "o/SidPool.h"
#include <cstdint>
#include <functional>

namespace netstorm::o { struct PlayerWorldState; } // 현재 플레이어 전역의 실제 소유자다.
// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 SceneMusicWorldHooks 형식과 두 조회 함수가 있다.
namespace netstorm::client {
class RawSurfaceStorage;class ClientChallengeGlobals; // 객체·공간·사제 목록과 메타 참가자 기록의 장기 소유자다.

// 희생 판정이 차례로 부르는 하위 조회다. 실제 제품은 SceneSacrificing(storage,…)이 채우고, 시험은 기록하는 대역을 넣는다.
struct SceneMusicWorldHooks {
    std::function<std::uint32_t(std::uint32_t)> priest; // 소유자의 첫 살아 있는 사제 번호다. 없으면 0이다(004921f0).
    std::function<o::Sid(float,float)> altar; // 사제 좌표에서 반경 3칸 안의 첫 제단이다. 없으면 0이다(004b2140).
    std::function<std::uint32_t(o::Sid)> count; // 제단의 현재 가상 +80 값이다. 의식의 진행 단계를 정한다.
};
// 플레이어의 제단에서 희생 의식이 진행 중(1단계 이상)인지다. 제단의 프레임은 count를 부르기 전 값을 쓴다(00449220).
bool SceneSacrificing(const o::SidPool& pool,std::uint32_t owner,const SceneMusicWorldHooks& hooks);
// 실제 저장소의 사제 목록·공간 해시·타입 표로 같은 판정을 한다. 10.78 저장소만 받는다.
bool SceneSacrificing(RawSurfaceStorage& storage,std::uint32_t owner);
// 메타 대기실에서 전투 섬에 자리를 잡고 기다리는 중인지다. 메타 모드 → 플레이어를 앎 → 현재 소유자 → 참가자 +a4 순서로 읽는다(0042cbd0).
// 메타 기록이 아직 없으면(Current 0) 거짓이다. 원본은 이 경우를 검사하지 않고 빈 주소를 읽는다.
bool SceneWaitingRoom(bool challenge,const o::PlayerWorldState& player,const ClientChallengeGlobals& globals);
// 소유자 조회를 함수로 받는 같은 본체다. 조회가 끝난 뒤의 현재 메타 기록을 읽으므로 원본 관측을 그대로 재생할 수 있다.
bool SceneWaitingRoom(bool challenge,std::uint32_t known,const std::function<std::uint32_t()>& owner,const ClientChallengeGlobals& globals);
}
