// 원본 00449220(희생 의식 중)과 0042cbd0(대기실)의 판정을 현재 Client 저장소에 연결한다. 곡·시각·난수는 건드리지 않는다.
#include "client/SceneMusicWorld.h"
#include "client/ClientChallengeGlobals.h"
#include "client/NativeFortSaveVirtual.h"
#include "client/RawSurfaceWorld.h"
#include "o/RawPlayerWorld.h"
#include "o/RawPriestLookup.h"
#include "o/RawSquidFinder.h"
#include "o/RawTempleRitual.h"
#include <bit>
#include <cmath>
#include <stdexcept>

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 두 조회 함수의 본문이 있다.
namespace netstorm::client {
// 이 파일 안에서만 쓰는 도우미다: Word, Center.
namespace {
constexpr std::size_t kX=14,kY=18,kFrame=36; // 객체 슬롯의 X·Y 좌표와 프레임 위치다.
constexpr std::size_t kBattleSeat=0xa4; // 메타 참가자 기록에서 전투 섬에 자리를 잡았는지를 담는 DWORD 위치다.
constexpr std::uint32_t kAltarGenus=0x400000U; // 제단 부류를 나타내는 TYPE flags2 비트다.
constexpr int kRadius=3; // 사제 둘레에서 제단을 찾는 반경(칸)이다.
// 바이트 네 개를 little endian DWORD로 읽는다.
std::uint32_t Word(std::span<const std::uint8_t> bytes,std::size_t at) { std::uint32_t value=0;for (std::size_t index=0;index<4;++index) value|=static_cast<std::uint32_t>(bytes[at+index])<<(index*8U);return value; } // 낮은 바이트부터 합친다.
// 좌표를 원본처럼 거의 올림한 칸 번호로 바꾼다. 계산할 수 없는 좌표는 거부한다.
int Center(float value) {
    const double raised=static_cast<double>(value)+0.99999F;
    if (!std::isfinite(raised) || raised<-2147483648.0 || raised>=2147483648.0) throw std::out_of_range("장면 음악 제단 좌표 범위");
    return static_cast<int>(static_cast<float>(static_cast<int>(raised)));
}
}

bool SceneSacrificing(const o::SidPool& pool,std::uint32_t owner,const SceneMusicWorldHooks& hooks) {
    const auto priest=hooks.priest(owner);if (!priest) return false;
    const auto raw=pool.Slot(o::Sid{static_cast<std::uint16_t>(priest)});
    const auto altar=hooks.altar(std::bit_cast<float>(Word(raw,kX)),std::bit_cast<float>(Word(raw,kY)));if (!altar.value) return false;
    const auto frame=std::bit_cast<std::int32_t>(Word(pool.Slot(altar),kFrame)); // count가 프레임을 바꿔도 앞서 읽은 값을 쓴다.
    return o::RawTempleRitual::StageFromCount(o::OriginalEdition::Patch1078,frame,hooks.count(altar))!=0;
}
bool SceneSacrificing(RawSurfaceStorage& storage,std::uint32_t owner) {
    SceneMusicWorldHooks hooks;
    hooks.priest=[&storage](auto player) { o::PriestPostPopState state;state.sharedPriests=&storage.sidLists.priests;return o::RawPriestLookup(storage.pool,state).Find(player); };
    hooks.altar=[&storage](float x,float y) {
        const int column=Center(x),row=Center(y);o::RawSquidFinder finder(storage.pool,storage.hash,storage.types);
        for (auto sid=finder.Begin({column-kRadius,row-kRadius,column+kRadius,row+kRadius},1);sid.value;sid=finder.Next()) if (storage.types[storage.pool.Slot(sid)[10]].flags2&kAltarGenus) return sid; // 묻히지 않은 첫 제단 부류를 고른다.
        return o::Sid{};
    };
    hooks.count=[&storage](o::Sid sid) { return storage.FortSaveVirtual().Level(sid); };
    return SceneSacrificing(storage.pool,owner,hooks);
}
bool SceneWaitingRoom(bool challenge,std::uint32_t known,const std::function<std::uint32_t()>& owner,const ClientChallengeGlobals& globals) {
    if (!challenge || !known) return false;
    const auto participant=owner();return globals.Current() && Word(globals.Participant(participant),kBattleSeat)!=0;
}
bool SceneWaitingRoom(bool challenge,const o::PlayerWorldState& player,const ClientChallengeGlobals& globals) { return SceneWaitingRoom(challenge,player.playerKnown,[&player] { return player.battleOwner; },globals); }
}
