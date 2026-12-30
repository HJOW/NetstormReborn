// 초기 요새 자산의 실제 postPop 재정의를 raw SID와 공통 장부에 연결한다.
#pragma once
#include "o/RawCheckingFlag.h" // 원문 checking의 현재 DWORD 뷰와 독립 입력을 구별한다.
#include "o/RawCarrierPostPop.h"
#include "o/RawAuthorityState.h"
#include <array>
#include <span>

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 AssetPostPopPlayer, AssetPostPopState, AssetPostPopHooks 등 형식이 있다.
namespace netstorm::o {
class SquidHash; // 간헐천의 현재 일반 finder 연결에서 실제 네 공간 해시를 빌린다.
// 원본 Player의 신전 네 필드를 유지한다. 복사본을 읽지 않도록 실행 월드가 이 저장소를 공유한다.
struct AssetPostPopPlayer {
    // initialTemple: 초기 신전.
    // initialTempleCopy: 초기 신전 복사.
    // newTemple: 새 신전.
    // newTempleCopy: 새 신전 복사.
    std::uint32_t initialTemple{},initialTempleCopy{},newTemple{},newTempleCopy{};
};
// Gun/Residence/Geyser/Vortex 재정의가 사용하는 전역과 목록이다.
struct AssetPostPopState {
    // inBattle: 내부 전투 여부.
    // boss: boss 여부.
    // fortMode: Fort 모드 여부.
    // checkingForms: 검사 Form 여부.
    // residenceAnimation: 독립 옛 fixture의 savedGame 입력이다. 실제 제품은 아래 공유 복구 전역을 읽는다.
    bool inBattle{},boss{true},fortMode{}; RawCheckingFlag checkingForms{}; bool residenceAnimation{};
    // loadingDepth: 로딩 깊이.
    // templeCount: 신전 개수.
    // selected: 현재 선택한 객체·컨트롤의 번호 또는 토큰.
    std::uint32_t loadingDepth{},templeCount{},selected{};
    // localOwner: 로컬 소유자.
    std::uint8_t localOwner{1};
    // islandType: island 자산을 타입 표에서 찾는 번호.
    // stalagType: islandStalag 받침 자산을 타입 표에서 찾는 번호.
    // slotType: slot 자산을 타입 표에서 찾는 번호.
    std::uint32_t islandType{94},stalagType{95},slotType{133};
    // players: 플레이어.
    std::array<AssetPostPopPlayer,kPlayerCount+1> players{};
    // residences: 거주건물.
    // temples: 신전.
    // geysers: 간헐천.
    SquidPostPopList residences,temples,geysers;
    SquidPostPopList outposts; // DAT0055a70c/CD005670e0: 신전/아웃포스트의 섬 소유권 재계산에 쓰는 별도 목록이다.
    RawAuthorityState* sharedAuthority{}; // 실제 제품은 같은 Client 권한을 빌린다. 실제 SID목록은 아래 별도 shared 포인터로 빌린다.
    bool& Server() { return sharedAuthority ? sharedAuthority->server : inBattle; } // 실제540bc0/CD540a28을 읽는다. 독립 옛 fixture의 battle 열은 역사적으로 같은 서버 입력이었다.
    const bool& Server() const { return sharedAuthority ? sharedAuthority->server : inBattle; } // 실제594fbc 전투 상태와 권한을 섞지 않고 소비 때 현재 owner를 읽는다.
    bool& Boss() { return sharedAuthority ? sharedAuthority->boss : boss; } // Vortex의 실제 권한 소비 시점에서 현재값을 읽는다.
    const bool& Boss() const { return sharedAuthority ? sharedAuthority->boss : boss; } // 순수 독립 모듈의 기존 bool fallback도 유지한다.
    SquidPostPopList* sharedResidences{}; //실제 거주 구역50칸을 Session보다 긴 owner에서 빌린다.
    SquidPostPopList* sharedTemples{}; //실제 신전20칸이며 outposts100칸과 구별한다.
    SquidPostPopList* sharedGeysers{}; //실제 간헐천100칸을 Pop/삭제/AI가 공유한다.
    SquidPostPopList* sharedOutposts{}; //실제 아웃포스트100칸을 지역/캐리어와 공유한다.
    SquidPostPopList& Residences() { return sharedResidences ? *sharedResidences : residences; } //현재 생성/삭제가 같은 목록에 직접 쓴다.
    const SquidPostPopList& Residences() const { return sharedResidences ? *sharedResidences : residences; } //섬/피해 조회도 같은 목록을 빌린다.
    SquidPostPopList& Temples() { return sharedTemples ? *sharedTemples : temples; } //현재 신전 SID와 개수를 반환한다.
    const SquidPostPopList& Temples() const { return sharedTemples ? *sharedTemples : temples; } //신전 조회에 복사본을 만들지 않는다.
    SquidPostPopList& Geysers() { return sharedGeysers ? *sharedGeysers : geysers; } //현재 간헐천 Pop/삭제의 실제 목록이다.
    const SquidPostPopList& Geysers() const { return sharedGeysers ? *sharedGeysers : geysers; } //AI/채집도 같은 활성 목록을 읽는다.
    SquidPostPopList& Outposts() { return sharedOutposts ? *sharedOutposts : outposts; } //지역 소유권과 캐리어의 현재 아웃포스트다.
    const SquidPostPopList& Outposts() const { return sharedOutposts ? *sharedOutposts : outposts; } //원본의 별도100칸 정체성을 보존한다.
    std::uint32_t bridgeType{82}; // WORD setter004ac220/CD004abb00이 통지를 선택하는 독립 TYPE DWORD다.
    const std::uint32_t* currentBridgeType{}; // 실제 World의 같은 현재 BridgeState TYPE를 빌리며 owner는 처리기보다 오래 살아야 한다.
    const std::uint32_t* currentIslandType{};const std::uint32_t* currentStalagType{}; //장기Geyser가finder효과뒤읽는동일표면TYPE주소이며기존typed는값형상태를유지한다.
    std::uint32_t IslandType() const { return currentIslandType ? *currentIslandType:islandType; } //현재후보의TYPE비교위치에서실제섬번호를읽는다.
    std::uint32_t StalagType() const { return currentStalagType ? *currentStalagType:stalagType; } //isle이아닌후보에서현재종유석번호를읽는다.
    std::uint32_t BridgeType() const { return currentBridgeType ? *currentBridgeType : bridgeType; } // WORD 저장 뒤 현재 TYPE 비교에서만 전체 DWORD를 읽는다.
    const bool* sharedSavedGame{}; // 005c85d4: 같은 Client의 복구 여부를 직접 빌리며 Session보다 오래 살아야 한다.
    bool SavedGame() const { return sharedSavedGame ? *sharedSavedGame:residenceAnimation; } // Residence 통지 효과 뒤 현재 복구 값을 읽고 독립 Native 입력도 유지한다.
};
// 외부 몸체를 생략하지 않고 호출 순서대로 연결하는 명시 경계다. 필요한 경계가 없으면 사전 검사에서 거부한다.
struct AssetPostPopHooks {
    std::function<bool()> reserveRegular; // 원본 각각의 new(0x28) 성공 여부다.
    std::function<void(Sid,std::uint32_t,float)> addRegular; // 실제 Regular 생성자에 event·SID·지연을 넘긴다.
    std::function<void(Sid)> createGunProcess; // new(0x38)·GunProcess 생성/부착 전체 경계다.
    std::function<void(Sid,std::uint32_t)> sunAviaryPostPop; // 실제0045ec50의 생성/부착/Damageable 전체 몸체다.
    std::function<void(Sid,std::uint32_t)> rainAviaryPostPop; // 실제0045ed10의 편집 관문/타입60 생성·부착/Damageable 전체 몸체다.
    std::function<void(Sid,std::uint32_t)> windAviaryPostPop; // 실제0045edf0의데빌메이커80BYTE 생성·부착·공통 후처리다.
    std::function<void(Sid)> removeAnimation; // 썬 디스크 발사기의 현재 애니메이션 제거다.
    std::function<bool(Sid)> checkForms; // 현재 Form 체인의 원문 판정값이며 진단 선택은 호출 부모가 맡는다.
    std::function<void(std::string_view,std::string_view,std::uint32_t)> assertion; // 원문 식/파일/행을 보고한다. 복귀하면 현재 전역을 다시 읽고 후처리를 계속한다.
    std::function<std::int32_t(std::int32_t)> gunFrame; // 현재 총 각도에서 실제 Gunanim 프레임을 조회한다.
    std::function<void(Sid,std::int32_t)> setGraph; // 004ad3e0/CD 004adbd0: BYTE 그래프 번호를 쓴다.
    std::function<Sid(float,float)> surface; // Residence의 현재 지면 SID 조회다.
    std::function<void(Sid,std::uint32_t)> setOwner; // 가상 +0x74, Vortex/Residence 파생 분배를 포함한다.
    std::function<void(Sid)> notifySurface; // 연결을 재평가하는 004214a0/CD 00448c10이다.
    std::function<void(Sid)> startBlocker; // 비로딩 바리케이드의 0046ae80/CD 대응 몸체다.
    std::function<void(Sid,std::uint32_t)> geyserRegistration; // 00416720/CD 004d8670(sid,1)이다.
    std::function<std::vector<Sid>(float,float)> atPosition; // 실제 one-point Squid iterator 순서다.
    std::function<void(Sid,std::uint32_t)> unpop; // 가상 +0x48이다.
    std::function<void(Sid,std::uint32_t)> repop; // 가상 +0x4c이다.
    std::function<std::uint32_t(Sid,std::uint32_t)> typeDword; // 현재 타입의 +0x74/+0x130/+0x134를 읽는다.
    std::function<void(std::uint32_t)> playImpactSound; // 타입 +0x74 impactSound 토큰을 실제 Sound 재생에 넘긴다.
    std::function<void()> clearPlacement; // 선택된 Vortex 부류의 배치 커서를 취소한다.
    std::function<std::int32_t(float,float)> islandNumber; // 현재 지면의 섬 번호다.
    std::function<bool(std::int32_t)> islandExists; // 실제 islandList.exists 검사다.
    std::function<Sid(std::int32_t)> islandTemple; // CD의 getVortexSid==0 원본 assert 조회다.
    std::function<void(std::int32_t,Sid)> registerTemple; // 실제 영역 지도에 섬의 Vortex를 기록한다.
    std::function<std::int32_t(float,float)> regionNumber; // 패치는 실제 float 좌표, CD는 ftol/16의 정수 칸을 float로 넘겨 부호 byte를 읽는다.
    std::function<void(Sid,std::uint32_t)> destroy; // 같은 풀의 가상 삭제를 호출한다.
    std::function<bool(Sid,std::uint32_t)> hasContent; // 현재 Content 목록의 slotType/0x10 조회다.
    std::function<void(Sid,std::uint32_t)> createSlot; // RawContainedCreate(type,0,0x10,0x10,0) 연결이다.
    std::function<void()> refreshProduction; // Vortex 비로딩 slot 확인 뒤 0047d890/CD 004773a0이다.
    std::function<void(Sid,std::uint32_t)> sunFencePostPop; // 실제00457560의 이웃/연결선/Regular/Damageable 전체 몸체다.
    std::function<void(Sid,std::uint32_t)> nuggetPostPop; // 실제484f90의 조회/두 할당/게임 난수/Regular/Damageable 전체 몸체다.
    std::function<void(Sid,std::uint32_t)> growingIcePostPop; //150의48ead0/실제new40와현재numFrames/공통후처리다.
    std::function<void(float,float,const std::function<void(Sid)>&)> visitAtPosition; // 간헐천의 현재 finder를 효과와 번갈아 전진한다. 동기 visitor만 허용하며 독립 입력은 기존 atPosition 벡터를 유지한다.
};
// 실제 PE 가상 표 +0x20에 따라 초기 요새 건물의 전용 몸체를 분배한다.
class RawAssetPostPop {
public:
    // 같은 풀/공통 장부/Damageable와 상태를 받는다. 참조 대상은 이 객체보다 오래 살아야 한다.
    RawAssetPostPop(SidPool& pool,std::span<const RiftTypeRecord> types,SquidPostPop& base,
        const RawCarrierPostPop& damageable,AssetPostPopState& state,AssetPostPopHooks hooks);
    // 실제 복원한 가상 표인지 조회한다. 타입 번호로 다른 파생 재정의를 대체하지 않는다.
    static bool HasDedicatedVtable(OriginalEdition edition,std::uint32_t table); //원문전용+20이있는실제VT인지인스턴스없이읽는다.
    // 객체의 가상 표가 여기서 처리하는 postPop 몸체 대상인지 확인한다.
    bool Handles(Sid sid) const;
    // 공간 쓰기 전에 현재 분기가 요구하는 외부 효과와 공통 장부를 확인한다.
    void Validate(Sid sid,std::uint32_t flags,const RawGraphPop* pop=nullptr) const;
    // Gun·제네레이터·거주 구역·바리케이드·간헐천·신전 전체 재정의 순서를 실행한다.
    void PostPop(Sid sid,std::uint32_t flags) const;
    void GeyserPostPop(Sid sid,std::uint32_t flags) const; //현재VT가실제Geyser+20으로선택된장기부모도같은원문전체본문을직접공유한다.
    // 실제9 Player BYTE를 공유한다. 현재 localOwner 포인터를 주면 외부 효과 후에도 그 DWORD를 다시 읽는다.
    // 기록은 PATCH0xb4/CD0xac 크기9개이며 이 모듈보다 오래 살아야 한다. 생략한 owner는 state.localOwner다.
    void BindPlayerRecords(std::span<std::uint8_t> records,const std::uint32_t* currentLocalOwner=nullptr);
    // SquidPostPop 구성 때 같은 풀인지 확인한다.
    const SidPool& Pool() const;
private:
    // 외부 효과 뒤에도 같은 현재 TYPE를 다시 읽고 잘못된 타입 번호는 명시적으로 거부한다.
    const RiftTypeRecord& Type(Sid sid) const;
    // 두 PE 가상 주소를 실제 몸체 부류로 분류한다.
    std::uint32_t Kind(Sid sid) const;
    // 실패 가능한 두 Regular 확보를 각각 실행한다.
    void Regular(Sid sid,std::uint32_t event,float delay) const;
    // Gun 몸체의 네 분기·현재 raw 재조회·flags1 0x1000의 WORD/extra 쓰기다.
    void Gun(Sid sid,std::uint32_t flags,std::uint32_t kind) const;
    // 선택한 원문 진단만 보고한다. 장치 누락은 그 위치에서 명시 오류이며 복귀 시 본문을 계속한다.
    void GunAssertion(std::string_view expression,std::uint32_t line) const;
    // 거주 구역 최초 소유자·목록·예약·연결·패치의 잔여 프레임을 처리한다.
    void Residence(Sid sid,std::uint32_t flags) const;
    // 간헐천 최초 비용 WORD·목록·주변 받침 neutral 프레임·Damageable을 처리한다.
    void Geyser(Sid sid,std::uint32_t flags,bool native=false) const; //독립기존Geyser는기존예외계약이며실제장기입구만Native정수화를선택한다.
    // 신전 공통 몸체 후 각 원소 wrapper의 extra/예약을 처리한다.
    void Vortex(Sid sid,std::uint32_t flags,std::uint32_t kind) const;
    // Damageable 뒤 Player·목록·영역·다른 신전 삭제·slot 생성을 처리한다.
    void VortexBase(Sid sid,std::uint32_t flags) const;
    // 현재 Player의 신전 네 DWORD를 실제 BYTE 저장소에서 읽는다. 미연결 독립 모듈은 기존 상태를 사용한다.
    std::uint32_t PlayerTemple(std::uint32_t owner,std::size_t field) const;
    // 초기/새 신전 및 각각의 복사 필드를 정확DWORD 폭으로 쓰고 다른 Player 바이트를 보존한다.
    void SetPlayerTemple(std::uint32_t owner,std::size_t field,std::uint32_t sid) const;
    // 실제9기록의 판본별 신전 필드 주소를 계산한다. field0..3은 initial/copy/new/copy 순서다.
    std::size_t PlayerTempleOffset(std::uint32_t owner,std::size_t field) const;
    // 현재 외부 battleOwner DWORD 또는 독립 모듈의 localOwner BYTE를 조회한다.
    std::uint32_t LocalOwner() const;
    // pool_: 객체 슬롯의 생성·조회·반납에 사용하는 SID 풀.
    SidPool& pool_;
    // types_: 전투 옵션이 갱신하는 같은 현재 타입 표다. 소유 저장소는 이 객체보다 오래 살아야 한다.
    std::span<const RiftTypeRecord> types_;
    // base_: 파생 처리에서 공통 동작을 위임하는 기본 객체.
    SquidPostPop& base_;
    // damageable_: 피해 가능한 객체의 HP·삭제·후처리 연결.
    const RawCarrierPostPop& damageable_;
    // state_: Gun/Residence/Geyser/Vortex 재정의가 사용하는 전역과 목록이다 (AssetPostPopState).
    AssetPostPopState& state_;
    // hooks_: 외부 저장소 조회와 가상 동작을 연결하는 콜백 묶음 (AssetPostPopHooks).
    AssetPostPopHooks hooks_;
    // playerRecords_: Player 생성·AI·경제와 공유하는 현재9기록이다. 연결되면 state.players 사본을 쓰지 않는다.
    std::span<std::uint8_t> playerRecords_;
    // localOwner_: 효과 콜백이 변경할 수 있는 현재 원본 소유자 DWORD의 장기 주소다.
    const std::uint32_t* localOwner_{};
};
// 같은 풀/해시/현재 TYPE를 빌리는 일반 finder를 만든다. 각 visitor 뒤 Next를 실행하며 외부 저장소는 반환한 장치보다 오래 살아야 한다.
std::function<void(float,float,const std::function<void(Sid)>&)> MakeAssetPostPopFinder(const SidPool& pool,const SquidHash& hash,std::span<const RiftTypeRecord> types,bool native=false);
}
