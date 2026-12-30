// 본섬 표면·noIsland·다리와 파생 받침을 실제 raw 풀/Graph/Kernel로 소유하는 새 월드 연결부다.
#pragma once
#include "o/RawBoardAngle.h"
#include "o/RawManaBoltRegular.h" // 같은 장기 대상 검색/정기 상태를 Session보다 오래 유지한다.
#include "o/RawRitualRegular.h" // 의식계의 같은 분기 본문과 현재 제단 상태를 장기로 공유한다.
#include "o/RawForcefieldLifecycle.h" // 보호막 정기는 현재 사제 역할/진단과 같은 Host를 사용한다.
#include "o/RawSquidContainedUnpop.h" // 같은 실제 SID 풀의 종속 해제와 UpdateContents 예약을 연결한다.
#include "o/RawAmbientWind.h"
#include "o/GameClock.h"
#include "client/RawProcessHostStorage.h"
#include "o/RawAuthorityState.h"
#include "o/RawBattleBroadcast.h" // 같은현재연결표를사용하는Squid패킷송신경계다.
#include "o/RawCheckingFlag.h" // Editor/Session이같은Client진단owner를빌린다.
#include "o/RawGameAuxState.h"
#include "o/RawDamageablePreDestroy.h" // 같은 장기 피해가능 객체 전처리/검색 상태를 공유한다.
#include "o/RawBombPreDestroy.h" //Point Blast의고유전처리도같은물리/현재폭발과공통부모를공유한다.
#include "o/RawPathRuntime.h" // 현재 Dude 경로 좌표를 실제 Runtime 대여에 전달한다.
#include "o/RawFactoryPostPop.h" // 같은 Factory 후처리/레벨 보정을 장기 보유한다.
#include "o/RawBalloonBody.h" // 벌룬의 실제 그림자·후처리·삭제 본체를 같은 장기 물리에 연결한다.
#include "o/RawFlyerPreDestroy.h" // Flyer의 현재 WORD 대상 삭제와 Damageable 부모를 공유한다.
#include "client/SoundProcess.h" // TYPE별 중복 소리 장부는 Client 수명으로 공유한다.
#include "o/RawWindFlyer.h" // 같은 장기 풀/현재 피해율의 더스트 데빌 정기를 사용한다.
#include "o/RawAcidFence.h" // 아크/애시드의 같은 전체 정기·검색과 현재 역할을 장기로 조립한다.
#include "o/RawPlayerRegular.h" // Player 정기가 같은 현재 전역과 실제 장기 Host를 직접 사용한다.
#include "o/RawPlayerWorld.h" // 실제 Player 전처리도 같은 현재 기록과 공통 삭제를 사용한다.
#include "o/RawDamageableRelease.h" // 실제 현재 권한/TYPE/공간으로 종속을 해방한다.
#include "o/RawDamageablePostDestroy.h" // 같은 HP/Graph/목록/Host로 후처리한다.
#include "o/RawGeyserLifetime.h" // 실제 간헐천 고유 수명 접두를 보존한다.
#include "o/RawIceTower.h" //실제아이스파괴/성장/후처리를같은물리와Host에연결한다.
#include "o/RawFenceNeighbors.h" //현재TYPE/동맹의실제방향별최근접검색을공유한다.
#include "o/RawFenceLine.h" //기존연결선의같은물리탐색/삭제다.
#include "o/RawFenceCreate.h" //내부표식과화면포스필드의실제생성이다.
#include "o/RawFenceMarkerClear.h" //현재끝점태그의실제표식정리다.
#include "o/RawFenceRebuild.h" //현재동맹/사거리의전체연결재생성이다.
#include "o/RawFencePostPop.h" //최초후처리의실제예약/공통부모다.
#include "o/RawFenceRegular.h" //같은Host에서프레임/연결갱신을수행한다.
#include "o/RawFenceLifetime.h" //삭제전처리와이웃갱신이같은장기본체를사용한다.
#include "o/RawAssetPostPop.h" //장기Geyser가현재TYPE/목록과같은기존원문몸체를빌린다.
#include "o/RawNuggetRegular.h" //너겟의기존왕복/낙하/현재가상삭제를장기기본Host에연결한다.
#include "o/RawNuggetPostPop.h" //실제두Regular확보와같은Host의기본부모다.
#include "o/FortSerializationGlobals.h" //실제 Template/Core/객체의005c89b8 owner를같이pin한다.
#include "o/RawBoardTarget.h"
#include "o/RawPathSearch.h" //원문거리표의한소유자를Client물리에보존한다.
#include "o/RawGraph.h"
#include "o/RawIslandRuntime.h"
#include "o/ChunkMap.h"
#include "o/RawPriestPostPop.h"
#include "o/RawPriestForcefield.h" // 사제 고유 삭제와 보호막 조회를 같은 장기 본체로 조립한다.
#include "o/RawDaisDeletion.h" // 다이스/제단의 고유 삭제 순서와 현재 Player 정리를 공유한다.
#include "o/RawPriestParticipation.h" // 삭제 뒤1..8 참여 상태를 같은 현재 목록/Carrier로 갱신한다.
#include "o/RawBridgeConnect.h"
#include "o/SquidDisplay.h"
#include "o/RawBridgeEvents.h"
#include "o/RawBuildingSpace.h"
#include "o/RawIslandPostPop.h"
#include "o/RawSurfaceLifecycle.h"
#include "o/RawSquidDestroyDispatch.h"
#include "o/SquidFactory.h"
#include "o/SquidFormDispatch.h"
#include "o/DependFormHost.h" // 장기 감시 본체와 현재 World 알림 경계를 명시적으로 선언한다.
#include "o/RawCarrierRegular.h" // 현재 내용물/기한 본문을 장기 보유한다.
#include "o/RawContentPreviewProcess.h" // 같은 실제 Host 타이머보다 로직이 오래 살아야 한다.
#include "o/RawBombRegular.h" // 같은 공통 주문 Regular와 실제 현재 TYPE/권한을 장기 공유한다.
#include "o/RawBombPostPop.h" // 세 주문 효과의 최초 예약도 같은 장기 난수와 Host를 빌린다.
#include "o/RawDudeSpawn.h" // 최초 Dude 후처리는 같은 population과 실제 프레임을 공유한다.
#include "o/ContentFormLifetime.h" // 실제 정렬/삭제 본문과 현재 경제 상태를 Client 수명으로 공유한다.
#include "o/GumpFormHost.h" // 같은 장기 UI Form과 실제 현재 등록표 알림을 연결한다.
#include "o/SquidFrameBinding.h"
#include "o/SquidDestroyLifecycle.h"
#include "o/SquidOwner.h"
#include "o/SquidReward.h" // Native HP/보상은 같은 Client 물리와 전역을 장기 공유한다.
#include "o/RawStateSidLists.h"
#include <functional>
#include <memory>
#include <span>
#include <string>
#include <vector>
#include <optional>

namespace netstorm::o { struct AssetRegularState;class RawFlare;class RawDudeRegular;class RawDudeBehavior;class RawDudeTask;struct TerrainBitmapState;class RawBuriedPostPop;class RawBuriedRegular; } //장기본문의완전형식은Storage구현에서만필요하다.
// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 RawSurfaceRewardDevices, RawSurfaceLifetimeBindings, RawSurfaceDependBindings 등 형식이 있다.
namespace netstorm::client {
class GameAssets; // 실제 Client가 먼저 읽은 자산의 정체성을 물리 저장소와 공유한다.
class ClientPlayerRecords; // 현재 Player 배열을 조회할 때만 수명을 pin하는 실제 장기 owner다.
struct RawPriestWorldState; // 현재 사제 전역의 장기 단일 저장소를 전방 선언한다.
struct PriestPlacementAssets; // 실제 Canon/핫스폿/SHP와 진단을 Native Client 수명에 한 번 보관한다.
class NativeFortSaveVirtual; //저장/보상 가상 조회가 같은 현재 Pool/TYPE/Hash를 빌리는 순수 장치다.
// 실제 분산 SP와 현재 편집 모드의 owner를 보존하며 Session/World를 소유하지 않는다.
struct RawSurfaceRewardDevices {
    std::shared_ptr<o::ScrambledSpStore> sp; // 같은 ClientSpGlobals의 실제 저장소를 aliasing 소유권으로 빌린다.
    std::shared_ptr<const std::uint32_t> editor; // 같은 GameplayGlobals의 실제 editor DWORD 주소를 보존한다.
    std::function<void()> refreshSp; // 실제 현재 예산 serial의 Push/Attach/깊이 복원을 호출한다.
    std::function<void(std::uint32_t,std::int32_t)> creditWallet; // 원본 조기 반환 뒤 같은 Player/brain 지갑에 가산한다.
};
// 현재 World의 큰 낙하/파편 종단만 약하게 빌리며 장기 물리나 모드를 복사하지 않는다.
struct RawSurfaceLifetimeBindings {
    std::function<void(o::Sid)> fallWalker; // 원문의 선택된 실제 이동 유닛 낙하를 현재 모듈에 전달한다.
    std::function<void(const o::BridgeLifecycleEvent&)> bridgeEffect; // 현재 실제 파편/소리 콜백이며 빈 성공을 허용하지 않는다.
    std::function<std::shared_ptr<void>()> pin; // 선택 호출 동안만 실제 외곽 Runtime 소유권을 보유한다.
};
struct RawSurfaceDependBindings { // 현재 World의 실제 감시 알림만 짧게 소유하며 장기 감시 쌍/공장과 구별한다.
    o::DependFormNotice notice; // 기존 Session의 가상+34 소비자이며 비어 있으면 장기 현재 VT 분배를 직접 사용한다.
    std::function<std::shared_ptr<void>()> pin; // 선택한 알림이 정상/예외 반환할 때까지 실제 전체 Runtime을 보유한다.
};
struct RawSurfaceGumpBindings { // 실제 UI 등록표 또는 현재 World의 가상 UI 통지 소비자를 그 owner 수명으로 빌린다.
    o::GumpFormNotice notice; // 전체 등록ID와 현재 부모 WORD를 기존 실제 UI 가상+4에 전달한다.
    std::function<std::shared_ptr<void>()> pin; // 현재 UI 저장소/전체 World를 선택 호출의 정상·예외 복귀까지 보유한다.
};
struct RawSurfaceCarrierBindings { // 선택된 큰 이동/낙하와 전용 owner만 실제 현재 Runtime에서 빌린다.
    std::function<std::uint32_t(std::uint32_t)> movementType; // 기존488fe0의 현재 이동 프로세스 선택이다.
    std::function<bool(o::Sid,std::uint32_t)> hasPath; // 같은 실제 풀의4b1a90 조회다.
    std::function<void(o::Sid,float,std::uint32_t)> escape; // 기존429010의 전체 회피 본문이다.
    std::function<float(o::Sid,std::uint32_t)> falling; // 기존426ef0의 전체 낙하/해방 본문이다.
    std::function<void(o::Sid,std::uint32_t)> setOwner; // 사제/메타의 전용 가상74는 기존 전체 소유권 분배를 쓴다.
    std::function<std::shared_ptr<void>()> pin; // 선택 호출의 정상/예외 반환까지 실제 전체 Runtime을 보유한다.
};
struct RawSurfaceDudeBindings { // 실제 경로/목표 진입점과 선택된 이동 종류만 현재 Runtime으로 빌린다.
    std::function<std::uint32_t(std::uint32_t)> movementType; // 기존 전체488fe0 현재 선택기다.
    std::function<o::RawPathPoint(o::Sid)> entrance; // 기존 전체4505a0 진입점이다.
    std::function<bool(o::Sid,o::RawPathPoint,bool)> move; // 기존 전체450760의 속도/경로/현재 프레임 처리다.
    std::function<std::shared_ptr<void>()> pin; // 실제 전체 Runtime의 선택 호출 수명이다.
};
struct RawSurfaceResidenceBindings { // Fort 전용 Dude 효과만 현재 Runtime 수명으로 빌린다.
    std::function<std::array<float,2>(o::Sid)> entrance; // 기존 실제 발자국 진입점이다.
    std::function<o::Sid(float,float,std::uint32_t)> spawn; // 기존 실제 생성/소유자/Pop이다.
    std::function<void(o::Sid,std::uint32_t,float)> task; // 기존 실제 Host 작업 예약이다.
    std::function<std::shared_ptr<void>()> pin; // 현재 실제 전체 Runtime을 선택 호출 동안 유지한다.
};
struct RawSurfaceFactoryBindings { // 큰 업그레이드/플레어만 현재 World 수명으로 빌린다.
    std::function<void(o::Sid,float)> begin; // 기존 전체 예측 그림/건설/감시쌍 본문이다.
    std::function<float(o::Sid)> finish; // 기존 전체 완료/현재AI 통지 본문이다.
    std::function<void(o::Sid,std::int32_t,std::uint32_t)> flare; // 실제 현재 플레어 생성기다.
    std::function<std::shared_ptr<void>()> pin; // 선택 호출 동안 실제 전체 Runtime을 보유한다.
};
struct RawSurfaceVortexDevices { // 같은 장기 Construction owner를 실제 선택 호출 동안만 pin한다.
    std::function<bool(o::Sid,std::uint32_t)> ascend; // 기존 전체 RawVortexAscend::Tick이다.
    std::function<std::uint32_t(std::uint32_t)> foreignIslands; // 실제 현재 섬 count/존재/owner 순회를 사용한다.
    std::function<std::uint32_t(float,float)> islandNumber; // 같은 현재 Hash0/지형의 원문 지역 getter다.
};
struct RawSurfaceVortexBindings { // 큰 이탈 UI/실제 송수신/Descend만 현재 전체 Runtime으로 빌린다.
    std::function<void(std::uint32_t)> leavingNotice; // 현재 Player 이름과 실제 로그/채팅 안내다.
    std::function<void(o::Sid,std::uint32_t)> leave; // 기존 방송 뒤 같은51h 수신 본문을 직접 호출한다.
    std::function<void(float,float)> descend; // 기존 Fort 지역/현재 서버/명령 큐 본문이다.
    std::function<std::shared_ptr<void>()> pin; // 선택된 큰 호출의 정상/예외 반환까지 전체 owner를 보유한다.
};
struct RawSurfaceAttackBindings { // 선택된 큰 빔/피해/분해 효과만 실제 현재 Runtime으로 빌린다.
    std::function<bool(o::Sid,o::Sid)> mayTarget; // 현재 Gun 문맥/Player+54/친군사격을 기존 실제 표적 본문으로 판정한다.
    std::function<void(o::Sid,o::Sid)> beam; // 기존472700의 shortZap 빔/소리 전체다.
    std::function<void(o::Sid,std::int32_t,std::uint8_t,o::Sid)> damage; // 기존 피격 분배기의 현재 가상98 전체다.
    std::function<void(o::Sid,o::Sid,o::Sid,std::int32_t)> dissolve; // 기존450510의 실제 화면/18 프로세스 전체다.
    std::function<std::shared_ptr<void>()> pin; // 정상/예외 복귀까지 실제 전체 Runtime을 보유한다.
};
struct RawSurfacePlayerBindings { // State getter와 Notify의 기존 큰 본문만 현재 전체 Runtime 수명으로 대여한다.
    std::function<std::span<std::uint8_t>(std::uint32_t)> state; // 같은 현재 manager의 실제 State getter다.
    std::function<void(std::uint32_t)> changed; // getter 뒤 다시 읽은 현재 Template의 실제 Notify다.
    std::function<std::shared_ptr<void>()> pin; // 반환 State span 쓰기와 Notify까지 전체 owner를 보존한다.
};
struct RawSurfacePriestBindings { // 큰 회복/추락/기도/의식 프레임만 실제 현재 Runtime으로 빌린다.
    o::RegularHandler unique; // 기존602~605 실제 몸체와 전체 후단을 선택한다.
    std::function<std::shared_ptr<void>()> pin; // 선택한 호출의 정상/예외 반환까지 전체 Runtime을 보유한다.
};
struct RawSurfaceRitualBindings { // 선택된 큰 의식만 실제 현재 Runtime 수명으로 대여한다.
    std::function<void(o::Sid)> progress,release,removeAnimation,ritual; // 실제 다이스 진행·해방·애니메이션 제거·사제 검색/의식 본문이다.
    std::function<void(o::Sid,std::uint32_t)> escapeFrame; // 실제 다이스 이탈의 가상Count/프레임/난수 본문이다.
    std::function<float(o::Sid)> sacrificeAdvance; // 실제44a200의 현재 코드표/완료 처리다.
    std::function<std::shared_ptr<void>()> pin; // 선택 호출의 정상/예외 복귀까지 실제 전체 Runtime을 보유한다.
};
struct RawSurfaceDamageableBindings { // 현재 큰 가상98 분배만 World 수명으로 빌린다.
    std::function<std::int32_t(o::Sid,std::uint32_t,std::int32_t,std::uint32_t)> hitPoints; // 기존 Session의 실제 가상98 전체 분배기다.
    std::function<std::shared_ptr<void>()> pin; // 선택된 효과가 정상/예외 반환할 때까지 실제 전체 Runtime을 보유한다.
};
struct RawSurfaceBombBindings { // 실제 현재 큰 주문 후단만 weak로 빌리고 정기 본문/메모리는 Client가 보유한다.
    std::function<void(o::Sid,std::uint32_t,std::uint32_t)> notice; // 실제45a6c0의 시전 플레어와 같은 현재 Session 본문이다.
    std::function<std::uint32_t(o::Sid,std::span<std::uint32_t>)> targets; // 기존41e4b0 전체 검색/현재 가상bc를 실행한다.
    std::function<void(std::uint32_t,std::uint32_t,std::span<const std::uint8_t>)> receive; // 실제420bf0의 기존 전체 수신 본문이다.
    std::function<std::shared_ptr<void>()> pin; // 선택된 후단의 정상/예외 복귀까지 실제 전체 Runtime을 보유한다.
};
struct RawSurfaceContentDevices { // 같은 실제 현재 전역과 Client 장치만 보유하며 Session을 강하게 소유하지 않는다.
    std::shared_ptr<const std::uint32_t> cursor,localOwner,contentType; // preview/로컬 Player/내용물 TYPE의 실제 주소를 aliasing owner로 보존한다.
    o::ContentLifetimeHooks effects; // 커서 leaf 취소·입력 큐·실제 전송·위치 소리이며 wallet/SP는 같은 Reward가 처리한다.
};
struct RawSurfaceContentBindings { // 현재 큰 부모/포획 통지만 전체 Runtime의 수명으로 약하게 빌린다.
    o::ContentFormNotice notice; // 파생 부모의 현재 VT+24를 기존 전체 Session 본문에 전달한다.
    o::ContentPriestNotice captured; // 정렬/부모 통지 뒤 실제 사제 포획 안내를 같은 현재 Runtime에서 실행한다.
    std::function<std::shared_ptr<void>()> pin; // 선택 호출의 정상/예외 복귀까지 전체 외곽 owner를 보유한다.
};
// 현재 Client의 순수 UI 기억/전역 소리를 공통 삭제의 장기 장치로 빌린다.
struct RawSurfaceDeletionDevices {
    std::function<void(std::uint32_t,std::uint32_t,std::uint32_t)> rememberPlacement; // 같은 선택 owner의 실제 rememberedPoint/mouseType을 쓴다.
    std::function<void(o::Sid)> unitLost; // 실제 같은 SoundPlayer의 unitLost.wav를 재생한다.
};
// Session 파생 종속 삭제만 현재 World 수명으로 빌리고 반납 뒤 저장하지 않는다.
struct RawSurfaceDeletionBindings {
    o::SquidDeletionHooks hooks; // 현재 Session의 기존 실제 파생 forward를 그대로 사용한다.
    std::function<std::shared_ptr<void>()> pin; // 이미 공개된 실제 전체 Runtime을 선택 호출 동안만 보유한다.
};
// 실제 현재 finder/마스크 owner와 선택된 큰 생성/시각 효과를 Client 수명으로 빌린다.
struct RawSurfaceDamageableDevices {
    std::shared_ptr<o::ContainedFinderState> finder; // 같은 GameplayGlobals의 현재 검색 상태이며 값 사본이 아니다.
    std::shared_ptr<const std::uint32_t> allowedGenus; // 실제00542640 owner를 aliasing 소유권으로 보존한다.
    std::function<void(o::Sid)> collapse,explosion; // 선택된 실제 파편/폭발 모듈만 현재 전체 Runtime을 빌린다.
    std::function<void(const o::DamageableSoundEvent&)> sound; // 실제 같은 Client 소리 장치로 전역/위치 소리를 재생한다.
    std::function<void(float,float,std::uint32_t,std::uint16_t)> spawnPriest; // 실제 해방 사제 생성에 원문 type/WORD를 전달한다.
    std::function<void(o::Sid,std::int32_t,bool)> dropDude; // 실제 같은 Dude 드롭 생성기의 현재 호출이다.
    std::function<void(float,float,std::uint32_t,std::uint32_t)> dropIsland; // 선택된 실제 받침 정리의 좌표/flags/owner를 전달한다.
};
struct RawSurfaceResourceDevices { //같은Client게임난수와선택된큰자산장치만장기로빌린다.
    std::function<o::GameRandom&()> random; //새seed/snapshot없이실제현재GameRandom한개를조회한다.
    std::function<void(o::Sid)> carrierCheck; //실제가상cc의현재Carrier검사를선택위치에서호출한다.
    o::RegularHandler damageableRegular; //실제피해사건의현재큰세계종단이며자연기본사건은장기본문이직접판정한다.
    std::function<void(o::Sid)> startConstruction; //실제abstract/현재Form조회뒤건설Start만선택해호출한다.
    std::function<bool(o::Sid,std::uint32_t)> destroy; //선택된 현재 가상 삭제의 수락/거부를 그대로 반환하며 NoWorld 미복원을 성공으로 꾸미지 않는다.
    std::function<void(o::Sid,std::uint32_t)> geyserRegistration; //현재Player9/brain순회의실제416720등록부모다.
    o::RegularHandler carrierRegular; // 벌룬의 비3 사건에서만 현재 실제 Carrier 본체와 전체 Runtime을 빌린다.
};
struct RawSurfaceFlareDevices { // 실제 Client의 억제 시각과 같은 위치 음향만 장기로 빌린다.
    std::shared_ptr<const double> suppression; // 같은 ClientLocalStateGlobals005c85f0 주소를 aliasing owner로 보존한다.
    std::function<void(float,float,std::string_view,std::uint32_t)> sound; // 실제 SoundPlayer의 위치 소리를 선택 시 재생한다.
};
struct RawCameraViewState; // 카메라의 실제 물리는 ClientCameraGlobals가 소유한다.
struct RawSurfaceManaDevices { // 같은 현재 카메라 주소와 위치 소리를 Client 수명으로 빌린다.
    std::shared_ptr<const RawCameraViewState> camera; // 같은0059a900 snapshot이며 픽셀/float 원점을 복사하지 않는다.
    std::function<void(float,float,std::string_view)> sound; // 선택한 위치 소리만 실제 SoundPlayer에 전달한다.
};
struct RawSurfaceProcessDevices { //실제Client현재선택/선택해제부모만장기로빌린다.
    std::function<std::uint32_t()> selected; //현재전체DWORD선택전역이며Form이라는이유로0/WORD를합성하지않는다.
    std::function<void()> clearSelection; //실제현재Client선택정리부모를선택된효과위치에서호출한다.
};
struct RawSurfaceTransmissionDevices { //실제Client의현재Registry/Player장치만Storage수명으로보관한다.
    std::function<void(std::span<std::uint8_t>)> broadcast; //현재Player/NULL/로컬선택뒤대상별같은버퍼를실제가상+4에넘긴다.
    std::function<bool(std::int32_t)> connected; //writer뒤현재Player+50bit1만읽는48f4b0이다.
    std::function<void(std::int32_t,std::span<std::uint8_t>)> send; //현재4e2dc0관문과선택된실제Registry송신이다.
};
struct RawSurfacePopBindings { //현재실제Pop writer만짧게빌리며해제뒤죽은World를호출하지않는다.
    std::function<void(o::Sid,std::uint32_t)> transmit; //원문Activate뒤의같은Squid전송/방송부모다.
    o::BattlePacketSend broadcast; //기존독립fixture가관측하는writer반환크기의const계약이다.
    std::function<bool(std::int32_t)> connected; //기존독립World가명시연결한현재Player관문이다.
    std::function<void(std::int32_t,std::span<const std::uint8_t>)> send; //기존독립대상전송의const관측계약이다.
    std::function<std::int32_t(o::Sid,std::span<std::uint8_t>,std::uint32_t)> processPacket; //외부rawKernel을쓰는현재World는자기실제Host를사용한다.
    std::function<std::shared_ptr<void>()> pin; //실제현재전체Runtime의선택호출수명이며binding자체의shared소유권과구별한다.
};
struct RawSurfaceDisplayBindings { //같은장기표시의현재카메라/Renderer장치또는짧은World대여다.
    std::function<void()> changed; //현재World의기존호스트표시갱신관찰이며World없는경로에는이짧은관찰자가없다.
    std::function<o::SquidDisplayView()> view; //현재카메라snapshot/실제Root지도영역이며새기본viewport를만들지않는다.
    std::function<bool()> suppressed; //현재Renderer의원문전체갱신억제전역이다.
    std::function<void(o::SquidDisplayRect,std::uint32_t)> invalidate; //계산된실제그림/그림자범위를같은dirty표에기록한다.
    std::function<void(std::span<const std::uint8_t>)> metaRefresh; //기존 어댑터 이름이며 현재 메타/일반 Sprite VT의 실제88 장치를 공통으로 요구한다.
    std::function<std::shared_ptr<void>()> pin; //현재World의실제전체owner를dirty/카메라callback반환까지보유한다.장기Client장치는비워둔다.
};
// Session보다 오래 사는 실제 Pool/공간/자산 배열이다. Runtime 모듈의 수명과 구별한다.
class RawSurfaceStorage : private o::SquidDisplaySink {
private:
    std::shared_ptr<o::RawAuthorityState> authority_; // Pool의 현재 서버 포인터와 World 실행기보다 먼저 만들고 마지막에 반납한다.
    std::shared_ptr<o::FortSerializationGlobals> serializationGlobals_; //실제Client의장기판본/깊이owner이며World/Sessioncallback을소유하지않는다.
    std::uint32_t localLoadingDepth_{1}; //독립SurfaceWorld의기존초기깊이1 fallback만보존한다. 실제Client는공유owner를필수연결한다.
    std::shared_ptr<o::RawGameAuxState> gameAux_; // 실제 장부/게임 TYPE 참조보다 먼저 구성한다.
    o::RawCheckingFlag checking_; // 대여/World반납뒤에도같은현재Client진단DWORD를읽는다.독립저장소기본값은0이다.
    o::SquidPostPopDevices postPopDevices_; //현재실제Client AI/로컬owner/선택의장기장치다.
    std::weak_ptr<const RawSurfacePopBindings> popRuntime_; //현재typed장치/외부Kernel만짧게빌리고반납뒤장기기본전송을사용한다.
    std::weak_ptr<const RawSurfaceLifetimeBindings> surfaceLifetimeRuntime_; // 현재 World 반납 뒤 큰 파생 종단 주소를 남기지 않는다.
    std::weak_ptr<const RawSurfaceDependBindings> dependRuntime_; // World의 실제 알림 callback을 강하게 역소유하지 않는다.
    std::weak_ptr<const RawSurfaceGumpBindings> gumpRuntime_; // 현재 World의 실제 UI 통지 소비자는 강하게 역소유하지 않는다.
    std::weak_ptr<const RawSurfaceGumpBindings> gumpUiRuntime_; // Session 밖에서도 같은 현재 UI 등록표를 실제 UI owner 수명으로만 빌린다.
    RawSurfaceDamageableDevices damageableDevices_; // 실제 Client와 장기 전역만 소유하며 Session 주소를 저장하지 않는다.
    std::weak_ptr<ClientPlayerRecords> playerRecords_; // 현재 실제 Player owner만 약하게 빌리며 span/base를 캐시하지 않는다.
    bool playerRecordsBound_{}; // 최초 Client 결합만 허용하며 owner 반납을 새 초기화로 대체하지 않는다.
    RawSurfaceDeletionDevices deletionDevices_; // 실제 Client 장치만 장기 보관하며 Session을 소유하지 않는다.
    std::weak_ptr<const RawSurfaceDeletionBindings> deletionRuntime_; // 현재 파생 종속 효과만 weak로 빌린다.
    void RestoreDeletionGlobals(); // fresh 대여와 같은 owner 결합 뒤 현재 원문 주소만 복구하며 값은 쓰지 않는다.
    RawSurfaceRewardDevices rewardDevices_; // 같은 실제 SP/모드 owner를 처리기보다 오래 보관한다.
    RawSurfaceResourceDevices resourceDevices_; //실제Client장치만보관하며짧은Session주소를저장하지않는다.
    RawSurfaceFlareDevices flareDevices_; // 현재 억제/음향 owner는 효과 본문과 Host보다 오래 유지한다.
    RawSurfaceManaDevices manaDevices_; // 현재 카메라 owner와 소리 장치는 정기/도착 본문보다 오래 유지한다.
    RawSurfaceContentDevices contentDevices_; // 같은 Client 전역 alias와 현재 장치를 본체보다 오래 유지한다.
    std::weak_ptr<const RawSurfaceCarrierBindings> carrierRuntime_; // 큰 선택 효과만 약하게 빌려 죽은 Session을 역소유하지 않는다.
    std::weak_ptr<const RawSurfaceDudeBindings> dudeRuntime_; // 실제 현재 큰 이동 효과만 약하게 대여한다.
    std::weak_ptr<const RawSurfaceResidenceBindings> residenceRuntime_; // 선택한 Dude 효과만 현재 owner를 빌린다.
    std::weak_ptr<const o::TerrainBitmapState> residenceTerrain_; // 실제 현재 fringeType 저장소의 약한 대여다.
    std::function<std::uint32_t()> residenceTheme_; // 실제 장기 설정 owner를 선택 호출할 장치다.
    std::weak_ptr<const RawSurfaceFactoryBindings> factoryRegularRuntime_; // 현재 큰 후단만 약하게 빌리고 프레임/난수는 장기 현재값을 사용한다.
    RawSurfaceVortexDevices vortexDevices_; // Session을 캡처하지 않는 같은 장기 Construction 장치다.
    std::weak_ptr<const RawSurfaceVortexBindings> vortexRuntime_; // 실제 현재 큰 후단만 약하게 대여한다.
    std::unique_ptr<o::AssetRegularState> vortexState_; // 신전의 현재 모드/진단 참조를 같은 주소에 보존한다.
    std::weak_ptr<const RawSurfaceAttackBindings> attackRuntime_; // 장기 물리는 Session을 강하게 역소유하지 않는다.
    std::weak_ptr<const RawSurfacePlayerBindings> playerRegularRuntime_; // Session을 강하게 역소유하지 않는 현재 Template 후단이다.
    std::weak_ptr<const RawSurfacePriestBindings> priestRuntime_; // 전체 Session을 강하게 역소유하지 않는 현재 고유 후단이다.
    std::weak_ptr<const RawSurfaceRitualBindings> ritualRuntime_; // 장기 분기 본문은 Session을 강하게 역소유하지 않는다.
    std::weak_ptr<const RawSurfaceDamageableBindings> damageableRuntime_; // 선택한 가상98만 약하게 빌려 Session 역소유를 피한다.
    std::weak_ptr<const RawSurfaceBombBindings> bombRuntime_; // 큰 주문 후단만 현재 World 수명으로 빌려 오래된 Session을 강하게 보유하지 않는다.
    std::weak_ptr<const RawSurfaceContentBindings> contentRuntime_; // 파생 Session 효과만 빌려 반납 뒤 죽은 콜백을 보유하지 않는다.
    RawSurfaceProcessDevices processDevices_; //실제Native선택/정리장치만보관하며World/Session을캡처하지않는다.
    RawSurfaceTransmissionDevices transmissionDevices_; //실제Client만명시연결하며Source포인터로Native정책을추정하지않는다.
    std::weak_ptr<o::RawSquidContainedUnpop> currentContainedUnpop_; //현재Session의파생종단만약하게빌린다.
    std::function<void(std::uint32_t,std::uint32_t,std::uint32_t)> contentCommand_; //같은Client입력큐의실제452fe0장치다.
    RawSurfaceDisplayBindings displayDevices_; //실제Client장치만장기보관하며Frame/UI객체를소유하지않는다.
    std::weak_ptr<const RawSurfaceDisplayBindings> displayRuntime_; //현재World의표시변화관찰/기존view는짧은대여만빌린다.
    std::optional<std::string>* displayAssertionDetail_{}; // 같은 Client의005e4798 소유자를 빌리며 Storage보다 오래 살아야 한다.
    std::function<void(std::string_view,std::string_view,std::uint32_t)> displayAssertion_; // 현재 표시 진단 장치이며 World/Session callback을 보관하지 않는다.
    std::function<double()> graphClock_; // Client 수명 동안 현재 게임 시각을 읽는 장치다. World 대여/반납은 교체하지 않는다.
    std::function<void(std::int32_t,std::string_view)> graphTrace_; // 실제 Client의 현재 로그 장치를 빌리며 World보다 오래 살아 있다.
    bool patchDestroyDiagnostics_{}; // 실제 Client만 명시 선택하며 독립 typed World와 CD는 기존 삭제 계약을 유지한다.
    std::function<void()> allocationDump_; //CD 소진에서만 선택하는 현재 Client 객체 덤프 장치다.
    std::function<void(std::string_view)> allocationTell_; //CD 회수 뒤 같은 Client 공통 Tell 부모를 호출한다.
public:
    // 대여 중에는 두 번째 월드가 같은 풀을 초기화하지 못하게 한다.
    class Use {
    public:
        ~Use(); // 월드의 모든 모듈을 반납한 뒤 대여만 해제한다. Kernel을 정리하지 않는다.
        Use(const Use&)=delete;Use& operator=(const Use&)=delete; // 동일 대여를 복사해 조기 해제하지 않는다.
    private:
        friend class RawSurfaceStorage;
        explicit Use(RawSurfaceStorage& storage); // 이미 검증한 단일 소유자의 반납 경계다.
        RawSurfaceStorage& storage_; // 실제 물리 소유자는 대여보다 오래 살아야 한다.
    };
    ~RawSurfaceStorage(); // 최종 ProcessHost/Kernel을 실제 Pool/TYPE보다 먼저 반납한다.
    bool UsesNativePostPopDevices() const { return static_cast<bool>(postPopDevices_.aiNotice); } //실제Client장치의결합수명만조회하며게임상태/ACK를생성하지않는다.
    void BindPostPopDevices(o::SquidPostPopDevices devices); //현재Client큰하위와원문자연관문을연결만한다.
    o::SquidPop& Pop(); //같은공간/장부/표시와현재전송경계를사용하는실제Pop부모다.
    o::SquidUnpop& Unpop(); //같은void/Hash/spot/건물옆면/현재종속종단을실행한다.
    o::SquidPostPop& PostPop(); //공통장부와실제표면접두를장기소유하며파생대여는반납한다.
    o::SquidFrame& Frame(); //같은현재Pop/Unpop/표시로일반프레임변경을실행한다.
    o::RawBridgeConnect& Connections(); //현재연결생성/색/소유자전파의동일실제몸체다.
    o::RawIslandPostPop& Surface(); //현재noIsland의실제프레임/받침/소유자전파접두다.
    o::RawSquidContainedUnpop& ContainedUnpop(); //현재공통종속/부모통지/UI입력의장기종단이다.
    void BindContainedUnpop(const std::shared_ptr<o::RawSquidContainedUnpop>& binding); //현재동일Pool의Session파생종단만약하게결합한다.
    void BindContentCommand(std::function<void(std::uint32_t,std::uint32_t,std::uint32_t)> command); //실제Client입력getter를연결만한다.
    void BindSavedGame(bool& savedGame); //실제Client의현재005c85d4를첫World전부터같이읽는다.
    void BindPopRuntime(const std::shared_ptr<const RawSurfacePopBindings>& runtime); //현재실제writer만weak로빌린다.
    bool UsesNativeTransmissionDevices() const { return static_cast<bool>(transmissionDevices_.broadcast); } //실제Native송신장치의명시결합수명만조회하며typed/GameState/성공값을추정하지않는다.
    void BindTransmissionDevices(RawSurfaceTransmissionDevices devices); //첫Factory/Host/World앞에현재Client장치만연결한다.
    std::int32_t SerializeProcessForm(o::SquidProcess& process,std::span<std::uint8_t> buffer,bool parentChanged,std::uint32_t force); //같은실제Kernel객체의파생writer에현재헤더와caller의같은예약을넘긴다.
    std::uint32_t CurrentProcessSelection() const; //Native공통삭제의선택비교위치에서실제Client전체DWORD를현재조회한다.
    void BindResourceDevices(RawSurfaceResourceDevices devices); //첫자원파생앞에실제장기장치만연결하며난수/생성/대여는실행하지않는다.
    void BindRewardDevices(RawSurfaceRewardDevices devices); // 첫 Native 사용 전에 실제 장치만 연결하며 SP/난수/World를 초기화하지 않는다.
    void BindDamageableDevices(RawSurfaceDamageableDevices devices); // 첫 실제 모듈 전 현재 owner/장치만 결합한다.
    o::DamageablePreDestroyState& DamageablePreGlobals(); // 같은 사제 TYPE의 장기 전역 뷰다.
    o::DamageableReleaseState& DamageableReleaseGlobals(); // 같은 장기 허용 genus를 실제 소비자가 공유한다.
    o::DamageablePostDestroyState& DamageablePostGlobals(); // 현재 battle/boss/population/사건의 장기 owner다.
    o::RawDamageablePreDestroy& DamageablePre(); // 현재 실제 전처리/해방/공통 Pre를 World 없이 제공한다.
    void BindCarrierReplenishment(std::function<void()> replenish); //최초Carrier앞에실제Client보충부모만결합하며호출하지않는다.
    o::RawCarrierPreDestroy& CarrierPre(); //현재finder·Damageable·보충부모를같은장기물리에서사용한다.
    void BindRegionLifecycle(std::function<void(o::Sid,std::uint32_t)> vortexOwner,std::function<void(o::Sid,std::uint32_t)> vortexPre,std::function<void(float,float)> region); //실제장기owner의약한연결만보유하며신전/도장/Player를호출하지않는다.
    void BindBuriedResource(std::shared_ptr<o::GameRandom> random,std::function<std::uint32_t(std::uint32_t)> choose); //같은난수alias와약한실제보상owner만결합하고배치/추첨은실행하지않는다.
    o::RawBuriedPostPop& BuriedPostPop(); //같은현재boss/로딩/BridgeTYPE·Host/공통부모를장기로제공한다.
    o::RawBuriedRegular& BuriedRegular(); //현재프레임/같은전역난수의실제오벨리스크사건0/1을제공한다.
    o::RawDamageableRelease& DamageableRelease(); // 현재 물리의 실제 해방 몸체를 공유한다.
    o::RawDamageablePostDestroy& DamageablePost(); // 현재 실제 후처리/공통 Post를 공유한다.
    o::RawBombPreDestroy& BombPre(); //현재502370의41e960을World없이같은장기폭발/소리/공통부모에연결한다.
    o::RawFlyerPreDestroy& FlyerPre(); // 현재 +8 WORD 대상 삭제 뒤 같은 장기 Damageable 전처리를 실행한다.
    void BindPlayerRecords(std::weak_ptr<ClientPlayerRecords> records); // 최초 메뉴 전에 현재 실제 owner만 결합하고 배열을 초기화하지 않는다.
    void PlayerPreDestroy(o::Sid sid,std::uint32_t flags); // 현재 Player 필드의 세 주소 계산과 공통 Pre를 원문 순서로 실행한다.
    void ResidencePostDestroy(o::Sid sid,std::uint32_t flags); // 일반 거주 구역의 장기50칸 목록을 압축한 뒤 공통 Post를 실행한다.
    void DudePostDestroy(o::Sid sid,std::uint32_t flags); // 기존450920 본체를 같은 장기30칸 population에 연결한다.
    o::RawPriestForcefield& PriestForcefield(); // 현재 TYPE/역할/Pool/해시의 동일 조회기를 Session 없이 사용한다.
    o::RawPriestPreDestroy& PriestPre(); // 같은 장기 사제 목록·보호막 가상 삭제·Carrier 부모를 공유한다.
    o::RawPriestParticipation& PriestParticipation(); // 같은 장기 목록/원소유자 상태와 실제 Carrier를 사용하는 전체 참여 조회다.
    o::RawDaisDeletion& DaisDeletion(); // 같은 현재 역할·공간·Player/부모로 네 고유 삭제 본문을 분배한다.
    void BindDaisFinish(std::function<void(o::Sid)> finish); // 최초 Client의 실제 희생 완료 진입만 연결하고 Runtime/게임 상태는 읽지 않는다.
    o::RawBalloonBody& BalloonBody(); // 실제 두 VT의 그림자·Robust·PostPop·Pre를 같은 장기 본체에 조립한다.
    float BalloonRegular(o::Sid sid,std::uint32_t event,std::uint32_t count,float payload); // Cloud Floater 사건3은 같은 프레임, 나머지는 현재 Carrier Runtime으로 전달한다.
    o::RawGeyserLifetime& GeyserLifetime(); // 같은 지면 목록/기본프레임/현재 편집 모드를 사용한다.
    o::IceTowerTypes& IceTowerGlobals(); //같은현재완성형/성장형/noIsland TYPE주소만빌리며값을초기화하지않는다.
    o::RawIceTower& IceTower(); //전체파괴/성장형후처리/주기를World없이같은현재Pool/Host에조립한다.
    void BindFenceAlliances(std::function<std::uint32_t(std::uint32_t,std::uint32_t)> read); //첫메뉴전실제Player의약한현재행/열getter만연결한다.
    o::RawFenceNeighbors& FenceNeighbors(); //현재TYPE사거리/Player동맹을같은실제검색기에서읽는다.
    o::RawFenceLine& FenceLine(); //현재포스필드역할의기존연결선을같은가상삭제로정리한다.
    o::RawFenceMarkerCreate& FenceMarkers(); //같은중심/현재역할/실제Factory로내부표식을만든다.
    o::RawFenceShieldCreate& FenceShields(); //현재역할/프레임의화면포스필드를실제생성한다.
    o::RawFenceMarkerClear& FenceMarkerClear(); //같은표식역할/중심/해시의현재연결태그를정리한다.
    o::RawFenceRebuild& FenceRebuild(); //동맹/거리/표식/포스필드의전체원문재생성을공유한다.
    o::RawFencePostPop& FencePostPop(); //실제Regular확보뒤최초접두와Damageable부모를호출한다.
    o::RawFenceRegular& FenceRegular(); //장기Host의같은현재프레임/재생성/부모를제공한다.
    o::RawFenceLifetime& FenceLifetime(); //삭제전처리의스냅샷/정리/실제두예약/부모를공유한다.
    void BindDeletionDevices(RawSurfaceDeletionDevices devices); // 첫 공통 삭제 전에 실제 UI/소리 장치만 연결한다.
    void BindDeletionRuntime(const std::shared_ptr<const RawSurfaceDeletionBindings>& runtime); // 현재 World의 실제 파생 종단만 짧게 빌린다.
    o::SquidDestroyLifecycle& CommonDeletion(); // 같은 장기 공통 깊이/장부/Graph/보상을 실제 Native caller가 공유한다.
    o::SquidRewardState& RewardState(); // 같은 장기 전역 뷰를 Session과 보상 caller가 공유한다.
    o::SquidReward& Reward(); // 같은 Pool/TYPE/장부의 장기 HP·보상을 필요한 순간 한 번 구성한다.
    void BindProcessDevices(RawSurfaceProcessDevices devices); //첫Host/삭제기전현재Client장치만결합하며선택/삭제를실행하지않는다.
    void BindSurfaceLifetimeRuntime(const std::shared_ptr<const RawSurfaceLifetimeBindings>& runtime); // 현재 같은 World의 실제 큰 효과만 짧게 빌린다.
    void BindDependRuntime(const std::shared_ptr<const RawSurfaceDependBindings>& runtime); // 현재 World의 실제 알림/수명만 weak로 빌리며 감시 본체는 바꾸지 않는다.
    o::DependFormHost& DependForms(); // 같은 Pool·현재 공장/TYPE·가상 삭제를 World 밖에서도 사용하는 장기 감시 본체다.
    void BindContentDevices(RawSurfaceContentDevices devices); // 첫 Host/World 앞에서 실제 현재 주소/장치만 연결하고 값을 쓰지 않는다.
    void BindContentRuntime(const std::shared_ptr<const RawSurfaceContentBindings>& runtime); // 큰 통지의 실제 현재 대여만 weak로 보관한다.
    const std::uint32_t& ContentType() const; // Native는 실제 finder의 현재 DWORD를 빌리고 독립 저장소는 기존 containedType을 읽는다.
    o::ContentLifetimeState& ContentState(); // 같은 cursor/owner/권한/너겟 주소와 장기 수입 명령을 빌린다.
    o::ContentFormHost& ContentForms(); // Native Session/NoWorld가 같은 정렬·부착·현재 TYPE 본체를 사용한다.
    o::ContentFormLifetime& ContentLifetime(); // 같은 Reward/공통 깊이/Factory Unpop의 실제 장기 삭제 본문이다.
    void NoticeContent(o::Sid parent,o::Sid form,std::uint32_t reason); // 실제 빈 부모와 파생 부모를 현재 VT로 구분한다.
    o::GumpFormHost& GumpForms(); // 같은 공장/현재 TYPE·가상 삭제와 실제 UI 등록표를 사용하는 장기 Gump 본체다.
    void BindGumpRuntime(const std::shared_ptr<const RawSurfaceGumpBindings>& runtime); // 현재 World의 실제 UI 통지를 weak로 빌리며 장기 Form 본체를 바꾸지 않는다.
    void BindGumpUiRuntime(const std::shared_ptr<const RawSurfaceGumpBindings>& runtime); // 첫 메뉴 이전 실제 UI 등록표와 그 저장소 pin을 weak로 연결한다.
    void NotifyDependency(o::Sid watcher,o::Sid watched,o::Sid form); // 현재 자산83개와 내장 Form 네 클래스의 실제+34를 직접 선택한다.
    o::RawSquidDestroyDispatch& VirtualDestroy(); // 현재 Pool/Graph/boss/editor를 읽는 같은 장기 가상10 몸체다.
    o::RawSurfaceLifecycle& SurfaceLifetime(); // 같은 공통 삭제/Host/TYPE를 사용하는 실제 표면 수명이다.
    o::RawBridgeEvents& BridgeRegular(); // 현재 권한/디버그/다리 TYPE와 같은 이웃·공장·소유/Pop·삭제를 사용하는 장기 다리 Regular다.
    float ImpactRegular(o::Sid sid,std::uint32_t event,std::uint32_t count,float payload); // 실제 충돌 anim의 현재 프레임/가상 삭제 본문을 같은 장기 물리에서 실행한다.
    o::BombRegularState& BombState(); // 현재 Boss/로컬 Player getter·5fh 헤더를 같은 장기 주소에서 읽는다.
    std::span<std::int32_t> BombCastTimes(); // TYPE+1b8의 같은 장기188DWORD를 최초 로딩 뒤 공유한다.
    std::span<std::int32_t> BombSpawns(); //TYPE+1c8의 같은 장기188DWORD를 소환/후속 조회가 직접 공유한다.
    o::RawBombRegular& BombRegular(); // 현재 프레임/시전 시간과 실제 큰 후단을 사용하는 같은 정기 본문이다.
    o::RawCarrierRegular& CarrierRegular(); // 현재 TYPE/권한/내용물과 같은 Host를 연결하는 유일한 Native 본문이다.
    bool HasCarrierRegular(o::Sid sid) const; // 실제42a750의 직접6VT만 분배한다.
    void BindCarrierRuntime(const std::shared_ptr<const RawSurfaceCarrierBindings>& runtime); // 현재 큰 하위의 실제 대여만 연결한다.
    o::RawFactoryPostPop& FactoryPostPop(); //현재 목록/TYPE/역할과 장기 예약·공통 후처리를 같은 본체로 공유한다.
    void BindDudeRuntime(const std::shared_ptr<const RawSurfaceDudeBindings>& runtime); // 큰 현재 이동 하위만 대여하며 게임 상태는 초기화하지 않는다.
    o::RawDudeRegular& DudeRegular(); // 같은 공급원/순환/현재 사건/난수/프레임의 장기 정기 본문이다.
    o::RawDudePostPop& DudePostPop(); // 최초 QA/30칸 목록/I 프레임과 공통 후처리를 Session 없이 제공한다.
    o::RawBombPostPop& BombPostPop(); // 세 효과의 중복 검사/실제 할당/현재 난수/예약 접두를 제공한다.
    o::RawAssetPostPop& ResourceAssetPostPop(); // Geyser·Generator·장식 Gun·Arc·Acid가 공유하는 장기 자산 전용 후처리 본문이다(1267).
    o::RawForcefieldPostPop& ForcefieldPostPop(); // 보호막 최초 두 예약(frame0.08/check0.01)을 Session 없이 제공한다(1267).
    void BindFlareDevices(RawSurfaceFlareDevices devices); // 첫 효과 전에 실제 억제 시각/소리 장치만 결합한다.
    o::RawFlare& Flare(); // 같은 현재 TYPE/프레임·난수/생성·공간·Host의 유일한 Native 효과 본문이다.
    void BindManaDevices(RawSurfaceManaDevices devices); // 첫 효과 전에 같은 현재 카메라와 위치 음향만 연결한다.
    o::ManaBoltRegularState& ManaState(); // 같은00532750 간격/005325e0 배치 간격을 재대여 뒤에도 유지한다.
    o::RawManaBoltArrival& ManaArrival(); // 같은 실제 finder·Host·현재 프로세스 역할과 도착 본문이다.
    o::RawManaBoltRegular& ManaRegular(); // 현재 TYPE/프레임/SHP·카메라·가상 공간을 공유하는 유일한 Native 정기다.
    o::AltarSacrificeState& AltarState(); //00532698/69c의 같은 현재 지연/확률을 Session과 공유한다.
    void BindVortexDevices(RawSurfaceVortexDevices devices); // 최초 메뉴 전에 실제 장기 상승/섬 getter만 결합한다.
    void BindVortexRuntime(const std::shared_ptr<const RawSurfaceVortexBindings>& runtime); // 큰 이탈/Descend 후단을 초기화 없이 약하게 공개한다.
    o::AssetRegularState& VortexState(); // 현재 fort/권한/진단 주소를 빌리며 값 사본을 만들지 않는다.
    float VortexRegular(o::Sid sid,std::uint32_t event,std::uint32_t count,float payload); // 네 VT의4dc220/thunk 정기를 한 원문 본문으로 실행한다.
    void BindAttackRuntime(const std::shared_ptr<const RawSurfaceAttackBindings>& runtime); // 현재 큰 효과만 weak로 공개한다.
    SoundProcessState& SoundState(); // 같은 현재 프레임/TYPE별 중복 장부를 모든 Native 소리 호출자에게 빌린다.
    void BindAttackSound(SoundList& names,std::function<void(float,float,std::uint32_t)> sound); // 첫 Session 전에 같은 실제 이름표와 위치 소리 장치만 결합한다.
    std::span<std::uint32_t> ActiveSounds(); // 원문 TYPE+6c의 현재 토큰을 주소 복사 없이 공유한다.
    float AttackDamageRate(o::Sid source,o::Sid target) const; // 가상bc=4d4d40의 현재 TYPE+1b0/+1b4/+48을 읽는다.
    o::RawWindFlyer& WindFlyer(); // 기존45e8b0/45e9a0을 같은 장기 물리와 현재 큰 후단에 연결한다.
    o::RawArcSpire& ArcSpire(); // 같은 현재 TYPE/프레임/동맹/편집/Hash와 실제 부모를 사용하는 정기다.
    o::RawAcidFence& AcidFence(); // 같은 현재 권한/친군사격/여섯 역할/Host와 검색을 사용하는 정기다.
    o::RawAcidZap& AcidZap(); // 같은 현재 역할/헤더·소리/실제삭제와 큰 분해 수신 부모다.
    o::AcidFenceTypes& AcidTypes(); // 원문 여섯 현재 TYPE DWORD의 주소를 빌린다.
    o::AcidZapState& AcidState(); // 원문 제단/성장형 제외 TYPE 주소를 빌린다.
    o::FormPacketHeader& AcidHeader(); // Session 생성/반납에 덮이지 않는 현재 메시지/프로토콜/길이다.
    bool ReserveAttackRegular(); // 같은 실제 확보 메모리의 성공/실패만 반환한다.
    void ConstructAttackRegular(o::Sid sid,std::uint32_t event,float payload); // 확보한 같은 주소에 Regular를 구성하고 현재 Host에 붙인다.
    void BindPlayerRegularState(std::shared_ptr<o::PlayerWorldState> state); // 첫 메뉴 전에 같은 Client의 현재 두 owner 주소만 alias로 보유한다.
    void BindPlayerRegularRuntime(const std::shared_ptr<const RawSurfacePlayerBindings>& runtime); // 선택된 실제 Template 후단만 weak로 공개한다.
    float PlayerRegular(o::Sid sid,std::uint32_t event,std::uint32_t count,float payload); // 같은 현재 Player·battle·로그/진단·실제 확보/Host 본문을 실행한다.
    bool ReservePlayerRegular(); // 원문 new28의 실제 확보 실패를 보존하며 성공 상수를 쓰지 않는다.
    void ConstructPlayerRegular(o::Sid sid,std::uint32_t event,float payload); // 확보했던 같은 주소에서 Regular를 구성하고 현재 Host에 부착한다.
    RawPriestWorldState& PriestState(); // 현재 사제 전역을 재초기화 없이 Session/NoWorld에 빌린다.
    void BindPriestRuntime(const std::shared_ptr<const RawSurfacePriestBindings>& runtime); // 고유602~605의 실제 현재 Runtime을 weak로 공개한다.
    float PriestRegular(o::Sid sid,std::uint32_t event,std::uint32_t count,float payload); // 실제494580의 같은 분기/현재 Carrier를 실행한다.
    void BindRitualRuntime(const std::shared_ptr<const RawSurfaceRitualBindings>& runtime); // 선택된 큰 의식의 현재 대여와 pin만 공개한다.
    float RitualRegular(o::Sid sid,std::uint32_t event,std::uint32_t count,float payload); // Rune/제단/보호막/다이스의 원문 네 VT를 같은 현재 부모로 분배한다.
    o::RawForcefieldRegular& ForcefieldRegular(); // 현재 사제TYPE/진단/프레임/검색/삭제를 공유하는 같은 보호막 정기다.
    o::RawDudeBehavior& DudeBehavior(); // 같은 지면/현재 task/종속 삭제의 장기 부모다.
    o::RawDudeTask& DudeTask(); // 같은 실제 Host/시각/WORD의 장기 작업 예약기다.
    void SetDudeWord(o::Sid sid,std::uint32_t value); //4ac220의 현재 WORD 저장 뒤 실제 Bridge 통지다.
    void DudeAssert(std::uint32_t line); // 원문 표현/파일/행을 같은 실제 진단 장치에 전달한다.
    void BindResidenceDevices(const std::shared_ptr<const o::TerrainBitmapState>& terrain,std::function<std::uint32_t()> theme); // 첫 메뉴 전 현재 지형/설정만 연결한다.
    void BindResidenceRuntime(const std::shared_ptr<const RawSurfaceResidenceBindings>& runtime); // 현재 Dude 효과의 실제 수명만 빌린다.
    float ResidenceRegular(o::Sid sid,std::uint32_t event,std::uint32_t count,float payload); // 같은 현재 주민/장식/신전/난수의 정기 본문이다.
    float FactoryRegular(o::Sid sid,std::uint32_t event,std::uint32_t count,float payload); //현재 TYPE/가상80/난수/프레임과 같은 공통 HP 부모를 사용한다.
    void BindFactoryRegularRuntime(const std::shared_ptr<const RawSurfaceFactoryBindings>& runtime); //현재 큰 후단의 대여만 공개한다.
    float DecorationRegular(o::Sid sid,std::uint32_t event,std::uint32_t count,float payload); // 두 실제VT의462420을 현재 HP/권한/같은 공통 부모에 연결한다.
    void BindDamageableRuntime(const std::shared_ptr<const RawSurfaceDamageableBindings>& runtime); // 현재 큰 가상98의 실제 대여만 연결한다.
    void BindBombRuntime(const std::shared_ptr<const RawSurfaceBombBindings>& runtime); // 현재 후단 대여만 연결하고 본문/상태를 초기화하지 않는다.
    bool HasBombRegular(o::Sid sid) const; // 실제 현재 VT가 장기 연결한 연결한7VT인지 직접 확인한다.
    std::size_t BombSearchReservations() const; // 실제 확보한400BYTE 버퍼 개수를 진단하며 별도 성공 카운터를 만들지 않는다.
    float DiscRegular(o::Sid sid,std::uint32_t event,std::uint32_t count,float payload); // 실제 썬 디스크의 현재 TYPE 방향/클러스터 수와 프레임 지정기를 공유한다.
    o::RawSquidDestroy& BaseDestroy(); //Native공통삭제깊이/Unpop/Pool의장기실제owner다.
    void BroadcastProcessForm(std::int32_t length); //실제writer의양수반환뒤같은공통2048BYTE를Native대상별가상송신에넘긴다.
    o::RawSquidTransmission& Transmission(); //공통2048BYTE/헤더/압축전역과실제현재FormHost를장기로공유한다.
    void UnpopAsset(o::Sid sid,std::uint32_t flags); //현재TYPE와동일Unpop/표시·종속장치를사용하고정상뒤현재World의호스트changed만알린다.
    void SetAssetOwner(o::Sid sid,std::uint32_t owner); //같은실제가상owner분배를World없이선택하며장부/현재모드를복제하지않는다.
    o::RawPopResult PopAsset(o::Sid sid,float x,float y,std::uint32_t flags); //원문PATCH는좌표/spot뒤현재TYPE/SHP를읽으며CD의기존사전크기계약은유지한다.
    void RepopAsset(o::Sid sid,std::uint32_t flags); //현재같은슬롯의float좌표로실제가상Pop을다시실행한다.
    o::RawGraph& Graph(); //같은현재장부/Graph물리와TYPE/진단/시계를World없이빌린다.
    o::RawSquidNeighbors& Neighbors(); //같은Pool/Hash/spot/현재발자국을읽는장기조회기다.
    o::RawBuildingSpace& Building(); //현재isle/다리TYPE와같은공간을Pop/Unpop이공유한다.
    o::SquidOwner& Owner(); //같은현재모드/장부/PlayerFactory의공통가상owner몸체다.
    o::SquidDisplay& Display(); //같은TYPE/SHP/진단과현재Renderer로실제표시부모를World없이제공한다.
    void BindDisplayDevices(RawSurfaceDisplayBindings devices); //첫실제Client물리준비뒤현재Renderer/카메라getter만결합하며조회/난수/그리기는실행하지않는다.
    void BindDisplayRuntime(const std::shared_ptr<const RawSurfaceDisplayBindings>& runtime); //같은현재World대여만weak로공개하고만료뒤장기Client장치를쓴다.
    bool DestroyAsset(o::Sid sid,std::uint32_t flags); //현재 Client 장치에서 실제 가상 삭제 bool을 빌리며 World 주소를 보관하거나 성공을 합성하지 않는다.
    bool NotifyAssetDependency(o::Sid receiver,o::Sid parent,std::uint32_t value); // 현재83자산 VT의 실제+34를 호출하며 다른 Form VT만 false로 돌려 기존 Host가 처리하게 한다.
    o::Sid CreateAsset(std::uint32_t type,std::uint32_t flags=0); //기존 World의 changed prefix 뒤 같은 현재 Factory Create를 실행하고 새 World를 요구하지 않는다.
    NativeFortSaveVirtual& FortSaveVirtual(); //현재 Robust/HasLevel/Count의 동일 장기 조회기를 처음 필요할 때 구성하며 World/파일/등록을 만들지 않는다.
    PriestPlacementAssets& PlacementAssets(); // 같은 최초 자산의 Canon/핫스폿/형상·현재 진단을 World 없이 빌린다.
    void BroadcastAssetPacket(std::span<std::uint8_t> packet); // 같은 호출별 mutable 버퍼를 현재 Native Player/Source 방송 장치에 직접 전달한다.
    o::SquidFactory& Factory(); //같은Pool/현재TYPE/HP·깊이/진단으로실제Create를World없이실행하며Acquire/reset/Host대여를추가하지않는다.
    RawProcessHostStorage& Processes(); // 같은 Storage의 장기 Host/상태와 현재 World 대여를 제공한다.
    RawSurfaceStorage(o::OriginalEdition edition,std::span<const o::RiftTypeRecord> inputTypes,std::span<const o::RiftTypeFrames> inputFrames,std::span<const o::SquidDisplayShape> inputShapes,const GameAssets* source=nullptr,std::shared_ptr<o::RawAuthorityState> authority={},std::shared_ptr<o::RawGameAuxState> gameAux={}); // 배열은 최초 한 번만 확보한다.
    RawSurfaceStorage(const RawSurfaceStorage&)=delete;RawSurfaceStorage& operator=(const RawSurfaceStorage&)=delete; // 현재 모든 실행기가 빌리는 실제 물리를 복제하지 않는다.
    RawSurfaceStorage(RawSurfaceStorage&&)=delete;RawSurfaceStorage& operator=(RawSurfaceStorage&&)=delete; // Graph/Pool/공간 참조가 남은 객체의 주소를 이동하지 않는다.
    std::unique_ptr<Use> Acquire(); // 기존 Pool/해시/spot 및 fresh Graph/집계3표의 일반 설치 의미를 같은 물리에서 유지하며 TYPE 수정은 보존한다.
    std::unique_ptr<Use> AcquirePrepared(); // 명시 Native 정리/prefix 뒤 같은 Pool/Hash/spot/Graph/집계3표/모드/종류를 재초기화하지 않고 대여한다.
    bool Borrowed() const; // 현재 실제 월드가 물리를 빌렸는지 읽는다.
    std::uint64_t Generation() const; // 성공한 월드 대여 횟수이며 원본 게임 값으로 쓰지 않는다.
    const std::shared_ptr<o::RawAuthorityState>& Authority() const { return authority_; } // Client 전역/Session과 같은 실제 서버·권한 주소의 정체성이다.
    const std::shared_ptr<o::RawGameAuxState>& GameAux() const { return gameAux_; } // 같은 Gameplay/Host가 pin하는 실제 게임 보조 owner다.
    void BindSerializationGlobals(std::shared_ptr<o::FortSerializationGlobals> globals); //실제같은깊이owner를대여전한번연결하며값/reset/권한은쓰지않는다.
    std::uint32_t& LoadingDepth(); //실제Template/Core와같은현재깊이를읽고쓴다. 독립Surface만기존1fallback을쓴다.
    const std::uint32_t& LoadingDepth() const; //Pop진입마다동일주소를빌리고시점별사본을동기화하지않는다.
    void BindChecking(o::RawCheckingFlag checking); // 비소유현재뷰또는독립자체값을수명안전하게복사하며bool사본을동기화하지않는다.
    o::RawCheckingFlag Checking() const override { return checking_; } // 호출위치에서현재owner를읽을수있는같은뷰다.
    void BindDisplayDiagnostics(std::optional<std::string>& detail,std::function<void(std::string_view,std::string_view,std::uint32_t)> assertion); // 첫 World 이전에 같은 Client 상세/진단 수명을 연결한다.
    void RecordDisplayFrameError(std::uint32_t type,std::int32_t frame,std::uint32_t abstract); //현재 같은 TYPE/shape로43d40의 상세를 저장한다.
    void RecordAssertionDetail(std::string_view text); // 00436d20처럼 전달된 문구를 같은 Client 상세 소유자에 복사하며 원문 포인터를 보관하지 않는다.
    void AssertDisplay(std::string_view expression,std::string_view file,std::uint32_t line) const; // 선택된 원문 진단 장치가 복귀하면 caller도 계속한다.
    void EnablePatchDestroyDiagnostics(); // 첫 실제 PATCH World 전에 같은 Client의 공통 삭제 진단 경로를 선택한다.
    std::optional<o::SquidDestroyDiagnostics> DestroyDiagnostics() const; // 선택된 경우 같은 장기 owner의 현재 진단/로그만 World에 빌려 준다.
    void BindAllocationDiagnostics(std::function<void()> dump,std::function<void(std::string_view)> tell); //CD 소진의 객체 덤프와 Tell을 World보다 긴 Client 수명으로 연결한다.
    void BindGraphTrace(std::function<void(std::int32_t,std::string_view)> trace); // 첫 World 전에 현재 Client의 로그 writer를 연결한다.
    void UpdateAmbientWind(o::GameRandom& random); // 같은 Client 난수를 한 번/선택 시 두 번 소비하며 현재 세 바람 전역을 갱신한다.
    o::AmbientWindState wind; // 실제 PE 최초0/1/0이며 World Acquire/반납에서 재초기화하지 않는 Client 수명이다.
    o::BoardAngleDiagnostics AngleDiagnostics() const; // 같은 현재 Client checking/원문 진단을 각도 부모에 빌린다.
    void BindGraphClock(std::function<double()> clock); // 같은 Client GameClock 장치를 장기 owner가 빌린다.
    double ReadGraphClock() const; // 독립 저장소는0이며 실제 장치는 현재 정지/누적 시간을 반영한다.
    void TraceGraph(std::int32_t level,std::string_view text) const; // 현재 장치가 있으면 원문 수준/텍스트를 그대로 전달한다.
    std::uint32_t& GeyserType() { return gameAux_->GeyserType(); } // 모든 실제 타입 소비자의 현재 DWORD다.
    const std::uint32_t& GeyserType() const { return gameAux_->GeyserType(); } // 대여/반납으로 타입 주소를 교체하지 않는다.
    const GameAssets* Source() const; // Client 자산 정체성이다. 독립 raw 검사에서는 nullptr이다.
    std::function<bool(o::Sid)> destroyGuard; // 모든 삭제 앞에서 묻는다. 참이면 지우지 않는다. 비어 있으면 관문이 없다. 21차 캠페인만 연결하고 떠날 때 비운다. (2026-12-30 CP1595: 21차 캠페인)
    std::function<std::optional<o::ArcSpireLink>(o::Sid,o::Sid)> arcLink; // 이어진 두 아크 스파이어(부모, 이웃)의 배율이다. 비어 있으면 원래 계산이다. 21차 캠페인만 연결한다. (2026-12-30 CP1601: 21차 조정)
    std::function<double(o::Sid)> unitScale; // 비행 공격의 유닛별 피해 배율이다. 비어 있으면 종류별 값이다. 21차 캠페인의 업그레이드만 연결한다.
    std::vector<o::RiftTypeRecord> types; // 같은 수정 가능한 전역 TYPE이며 Session마다 원본 파일로 덮어쓰지 않는다.
    std::vector<o::RiftTypeFrames> frames;std::vector<o::SquidDisplayShape> shapes; // 자산보다 짧고 모든 Session보다 긴 프레임/셰이프 배열이다.
    std::vector<std::vector<o::FrameCode>> codes; // Graph의 동일 프레임 코드 배열이다.
    o::SidPool pool;o::SquidHash hash;std::vector<std::uint8_t> spots; // Reset(0)은 기존 SID 바이트/공간 배열의 주소를 유지한다.
    std::uint32_t disallowSquidAllocation{}; //005c8458의최초BSS0이며모든World가같은금지DWORD를빌린다.
    o::RawPathSearchStorage pathSearchWork; //59514c/595150의실제배열은World재대여때초기화하지않고진단과같이빌린다.
    o::BoardTargetState boardTargetState; //545370/545374 실패점을 Pool과 같은 장기 수명에 두고 Board/AI가 직접 빌린다.
    o::RawGraphStorage graph; // 기록255행과 flood4096DWORD만 장기 보유한다. 실행기/TYPE snapshot/복구 정책은 World 지역이다.
    o::SquidPostPopList recentGeysers; //00595094/count와595098의고정5DWORD이며정적SID8목록과다른실제Client수명이다.
    std::array<std::uint32_t,9> geyserPlayerDirections{16448,4,0,6,2,7,3,5,1}; //0053181c의현재9DWORD이며World대여/반납에서새표로교체하지않는다.
    o::RawStateSidLists sidLists; //실제 정적 SID8목록/count와 등록20포인터를 World/Session 전후에 보존한다.
    o::RawTotalMadeStorage totalMade; // 현재 로컬/누적 로컬/전역256DWORD만 장기 보유하며 ownerFactories/로딩 정책은 World 지역이다.
    o::RawIslandStorage islands;o::ChunkMap chunks; // 같은3204BYTE 섬과 mode/크기/256×12BYTE 청크를 Session 전후에도 유지한다. 실행기/효과는 포함하지 않는다.
    std::array<std::uint32_t,o::kPlayerCount+1> priestOwnerState{}; //00595428..00595448의9DWORD 최초BSS0이다. 실제 사제 SID목록/count는 sidLists에 있고 지갑은 포함하지 않는다.
    o::SquidPostPopState postPopState{.sharedTotalMade=&totalMade,.sharedTotalCost=&gameAux_->TotalCost(),.sharedProviders=&sidLists.providers,.sharedFactories=&sidLists.factories}; //공통depth/생산dirty/Graph와실제장부의주소를World뒤에도유지한다.
    o::SquidDeletionState deletionState{.sharedLostX=&gameAux_->LostX(),.sharedLostY=&gameAux_->LostY()}; //공통pre/post의현재분할/선택/억제와손실위치를같은장기owner로빌린다.
    o::IslandPostPopState islandPostPopState{1,false}; //독립기존깊이만fallback으로보존하고실제Client는위공유깊이/저장게임주소를읽는다.
    std::uint32_t containedType{6},containedGumpType{3},containedUiEvent{0x02000039}; //원문공통내용물/Gump/UpdateContents의같은현재장기전역이다.
    o::BuildingSpaceState buildingSpaceState; //독립World의기존terrain인자fallback이며실제Client는현재GameAux isle TYPE를직접읽는다.
    o::SquidOwnerMode ownerMode; // 미니맵과 현재 월드가 같은 실제 세 모드 값을 읽는다.
    o::BridgeConnectState links; // 생산 UI와 현재 월드가 같은 실제 표면 종류 전역을 읽는다.
    o::BridgeDecayScanState bridgeDecayScan; //0052f96c/970·005453a8/b8의 같은 현재 스캔 범위·커서·기한을 World 반납 뒤에도 유지한다.
    float bridgeDecayPeriod{10.0F}; //0052f968의 원문 최초float10이며 Native 정리는 이 현재 값을 읽고 덮어쓰지 않는다.
private:
    o::SquidDisplayView CurrentDisplayView() const; //현재짧은대여또는같은Client의실제카메라/viewport만조회한다.
    bool Suppressed() const override; //선택된현재Renderer/World의전체표시억제를읽는다.
    void Invalidate(o::SquidDisplayRect rectangle,std::uint32_t flags) override; //현재실제dirty표또는기존World표시소비자에전달한다.
    void FrameError(std::uint32_t type,std::int32_t frame,std::uint32_t abstract) override; //43d40의실제상세owner를사용한다.
    void Assertion(std::string_view expression,std::string_view file,std::uint32_t line) override; //정상복귀하는실제Client진단이다.
    void MetaRefresh(std::span<const std::uint8_t> bytes) override; //파생메타갱신은선택된실제장치가없으면명시실패한다.
    void RefreshChecking(); //이미존재하는실행기의진단view만갱신하고새모듈/World/Native효과는만들지않는다.
    void NoteChanged(); //현재World의기존호스트changed관찰만알리며원문게임상태를새로쓰지않는다.
    void TransmitPop(o::Sid sid,std::uint32_t flags); //현재World가없어도같은장기writer/실제Registry를사용한다.
    float ResourceDamageableRegular(o::Sid sid,std::uint32_t event,std::uint32_t count,float payload); //44b900의현재사건/abstract/현재Form관문뒤필요한실제큰하위만선택한다.
    o::RawNuggetRegular& ResourceNuggetRegular(); //현재프레임/공간/권한/같은Regular확보메모리의실제장기본문이다.
    void DefaultResourcePostPop(o::Sid sid,std::uint32_t flags); //현재실제VT의Geyser/Nugget/직접Carrier·Damageable본문만분배한다.
    o::RawCarrierPostPop& ResourceCarrierPostPop(); //실제같은로딩깊이/권한/TYPE/지면소유자/공통깊이를장기로연결한다.
    bool AllocateResourceRegular(); //원문new28의동일확보메모리이며실패뒤난수를소비하지않는다.
    void ConstructResourceRegular(o::Sid sid,std::uint32_t event,float payload); //확보한같은객체주소에서현재Host에생성·부착한다.
    void EmitDefaultAssetEffect(const o::SquidDestroyEvent& event); //현재VT의실제Pre/Post/부모통지를같은장기삭제부모에분배한다.
    void NotifyAviaryHome(o::Sid home,std::uint32_t method); // 서버 관문 뒤 같은 장기 Pool/Host/현재 TYPE/시각/난수로 실제 세 홈 통지 본문을 공유한다.
    o::SquidDestroyHooks DefaultProcessAssetHooks(); //실제선택/전송과자산가상효과를같은장기부모에연결한다.
    void DeliverDependNotice(o::Sid watcher,o::Sid watched,o::Sid form); // 현재 World 알림의 실제 pin/함수 사본을 선택하거나 장기 가상34를 직접 실행한다.
    void DeliverGumpNotice(std::uint32_t owner,o::Sid parent); // 현재 World/실제 UI owner를 pin한 뒤 기존 등록표 통지의 함수 사본을 호출한다.
    o::SquidFormDispatch& ProcessFormDispatch(); // 같은 공통 삭제 깊이에 실제 자산 가상10과 Process/Depend Form을 등록한다.
    float HandleDefaultRegular(o::Sid sid,std::uint32_t event,std::uint32_t count,float payload); //PE의현재VT+5c가복원된원문base인경우만해당본문을실행한다.
    std::int32_t WriteDefaultForm(o::SquidProcess& process,bool parentChanged,std::uint32_t force); //Dais/Construction의실제writer를같은공통버퍼로분배하며다른파생누락은선택위치에서드러낸다.
    o::BridgeConnectHooks SurfaceObjects(); //연결/받침이공유하는같은실제Factory/Owner/Pop/Frame/통지다.
    std::unique_ptr<PriestPlacementAssets> placementAssets_; // 같은 자산을 빌린 건설/배치 모듈과 Host보다 나중에 반납한다.
    std::unique_ptr<o::RawSquidContainedUnpop> containedUnpop_; //현재실제공통종단은Pool/현재전역보다짧고World보다길다.
    std::unique_ptr<o::RawGraph> graph_; //Graph배열/스택과현재장부는앞의같은장기물리이며생성은재초기화하지않는다.
    std::unique_ptr<o::RawSquidNeighbors> neighbors_; //현재이웃/finder는같은실제공간과주소고정TYPE를사용한다.
    std::unique_ptr<o::RawBuildingSpace> building_; //건물옆면의실제WORD지도/진단을장기보유한다.
    std::unique_ptr<o::SquidOwner> owner_; //공통소유자변경은같은장부와모드를공유한다.
    std::unique_ptr<o::SquidDisplay> display_; //현재같은Pool/TYPE/SHP의장기표시실행기이며Host/공장보다먼저소멸하지않는다.
    std::unique_ptr<o::SquidPostPop> postPop_; //같은공통depth/장부와현재표면접두를유지한다.
    std::unique_ptr<o::SquidUnpop> unpop_; //현재Hash/spot/표시와종속해제를공유한다.
    std::unique_ptr<o::SquidPop> pop_; //현재공간쓰기를실행하고실제postPop/전송을선택한다.
    std::unique_ptr<o::SquidFrame> frame_; //장기Pop/Unpop/표시의같은인스턴스를빌린다.
    std::unique_ptr<o::RawBridgeConnect> connections_; //현재표면연결과공통owner를실행한다.
    std::unique_ptr<o::RawIslandPostPop> surface_; //현재깊이/저장게임과동일받침생성접두다.
    std::unique_ptr<o::SquidFactory> factory_; //공통장부/Pool보다먼저반납하고장기Host가마지막Regular를반납할때까지실제공장을유지한다.
    o::CarrierPostPopState resourceCarrierState_; //현재원문권한/로딩/간헐천TYPE주소만빌리며지역기본값으로복제하지않는다.
    o::AssetPostPopState resourceAssetState_; //장기Geyser경로가소비하는실제목록/표면TYPE주소이며다른자산용사본은사용하지않는다.
    std::unique_ptr<o::RawDudeRegular> dudeRegular_; // 같은 장기 물리/현재 전역만 빌리는 정기 본문이다.
    std::unique_ptr<o::DudeSpawnState> dudePostPopState_; // 후처리가 소비하는 population 참조이며 PATCH에서 생성용 값형 필드는 사용하지 않는다.
    std::unique_ptr<o::RawDudePostPop> dudePostPop_; // 같은 최초 후처리를 현재 Session과 NoWorld 분배가 함께 빌린다.
    std::unique_ptr<o::RawBombPostPop> bombPostPop_; // 실제 장기 난수와 Host만 빌리며 Session 반납 뒤에도 유지한다.
    std::unique_ptr<o::RawDudeBehavior> dudeBehavior_; // 같은 지도와 population/작업기를 빌린다.
    std::unique_ptr<o::RawDudeTask> dudeTask_; // 같은 실제 Host/시각을 빌리고 Host 정리 때까지 유지한다.
    std::unique_ptr<o::RawFactoryPostPop> resourceFactoryPostPop_; // 같은 장기 상태를 빌리고 Host보다 먼저 반납하지 않는다.
    std::unique_ptr<o::RawCarrierPostPop> resourceCarrier_; //같은공통PostPop을직접호출하는장기실제부모다.
    std::unique_ptr<o::RawAssetPostPop> resourceGeyser_; //Geyser전용본문만공유하며다른자산의가상등록을합성하지않는다.
    std::unique_ptr<o::RawForcefieldPostPop> resourceForcefield_; //보호막의 두 독립 new40 시도를 같은 장기 확보 메모리/Host로 수행한다(1267).
    std::unique_ptr<o::RawNuggetRegular> resourceNuggetRegular_; //장기기본Host의실제왕복/낙하본문이며현재Sessionoverride를보존한다.
    o::SquidRewardState rewardState_; // Session 이후에도 같은 현재 장기 모드/TYPE/비율을 읽는다.
    std::unique_ptr<o::SquidReward> reward_; // Pool/TYPE/장부보다 먼저 반납하며 지역 Session callback을 저장하지 않는다.
    o::BridgeDecayMode nativeDestroyMode_; // Native의 현재 authority/editor 주소를 결합하기 전 불변 기본 구조만 제공한다.
    std::unique_ptr<o::SquidDestroyLifecycle> commonDeletion_; // 같은 장기 HP/Graph/장부보다 먼저 반납한다.
    std::unique_ptr<o::RawSquidDestroyDispatch> virtualDestroy_; // 같은 BaseDestroy/이웃/Graph보다 먼저 반납한다.
    std::unique_ptr<o::RawSurfaceLifecycle> surfaceLifetime_; // 같은 공통 삭제보다 먼저 반납하며 큰 효과는 weak 대여만 사용한다.
    o::BridgeEventState nativeBridgeEventState_; // 독립 몸체의 참조 저장소이며 Native는 실제 세 전역 포인터를 결합해 현재 값을 읽는다.
    std::unique_ptr<o::RawBridgeEvents> nativeBridgeEvents_; // Session/World를 소유하지 않고 같은 장기 물리/공통 부모보다 먼저 반납한다.
    o::DamageablePreDestroyState damageablePreState_;o::DamageableReleaseState damageableReleaseState_; // 두 실제 장기 TYPE/허용 마스크 owner다.
    o::DamageablePostDestroyState damageablePostState_; // 실제 현재 모드/목록/사건을 같은 주소에서 읽는다.
    std::unique_ptr<o::RawDamageableRelease> damageableRelease_; // Pool/TYPE/검색 전역보다 먼저 반납한다.
    std::unique_ptr<o::RawDamageablePreDestroy> damageablePre_; // 장기 실제 효과 장치와 같은 공통 Pre를 빌린다.
    std::unique_ptr<o::RawBombPreDestroy> bombPre_; //같은현재폭발장치와공통부모보다먼저반납할Point Blast전처리다.
    std::unique_ptr<o::RawFlyerPreDestroy> flyerPre_; // Pool과 Damageable보다 먼저 반납하는 실제 전처리다.
    std::unique_ptr<o::RawCarrierPreDestroy> carrierPre_; //같은finder/Damageable보다먼저반납하는실제장기Carrier전처리다.
    std::shared_ptr<RawPriestWorldState> priestState_; // 현재 사제 상태는 Host보다 나중에 반납하고 Session 역참조를 넣지 않는다.
    o::PriestPostPopState priestDeletionState_; // 고유 목록/owner 상태는 앞의 장기 실제 저장소 주소만 빌린다.
    std::unique_ptr<o::RawPriestForcefield> priestForcefield_; //Pool/TYPE/현재 역할보다 먼저 반납할 실제 조회기다.
    std::unique_ptr<o::RawPriestPreDestroy> priestPre_; // 역순 파괴로 참조하는 조회/목록/Carrier보다 먼저 반납한다.
    std::unique_ptr<o::RawPriestParticipation> priestParticipation_; // 같은 사제 목록/Carrier/역할보다 먼저 반납하는 실제 조회다.
    std::function<void(o::Sid)> daisFinish_; // 선택된 실제 Client 장치가 현재 전체 Runtime을 pin하며 Session을 저장하지 않는다.
    std::unique_ptr<o::RawDaisDeletion> daisDeletion_; // 고유 삭제 실행기는 참조하는 실제 물리/Player/참여 조회보다 먼저 반납한다.
    std::unique_ptr<o::RawBalloonBody> balloonBody_; // 역순 파괴로 참조하는 Carrier 전처리/후처리·공간·프레임보다 먼저 반납한다.
    std::function<void()> carrierReplenishment_; //실제장기보충owner를약하게빌리는Client장치이며Session을소유하지않는다.
    std::function<void(o::Sid,std::uint32_t)> vortexOwner_; //실제신전가상74의장기owner를약하게빌린다.
    std::function<void(o::Sid,std::uint32_t)> vortexPre_; //네신전의현재삭제전처리를선택할때만owner를pin한다.
    std::function<void(float,float)> regionChanged_; //Outpost가두목록제거뒤같은장기투표/도장을선택한다.
    std::unique_ptr<o::RawDamageablePostDestroy> damageablePost_; // 같은 HP/목록/공통 Post를 빌린다.
    std::unique_ptr<o::RawGeyserLifetime> geyserLifetime_; // 같은 피해가능 객체 수명보다 먼저 반납한다.
    o::IceTowerTypes iceTowerTypes_; //현재GameAux/표면역할의동일주소를본체보다오래보유한다.
    std::unique_ptr<o::RawIceTower> iceTower_; //같은전역/Pool/Host를빌리며World/Session을캡처하지않는다.
    std::function<std::uint32_t(std::uint32_t,std::uint32_t)> fenceAlliances_; //실제Player를선택호출동안만pin하는현재동맹장치다.
    std::unique_ptr<o::RawFenceNeighbors> fenceNeighbors_; //현재TYPE/Playergetter를빌리는동일검색기다.
    std::unique_ptr<o::RawFenceLine> fenceLine_; //같은현재포스필드역할/가상삭제다.
    std::unique_ptr<o::RawFenceMarkerCreate> fenceMarkers_; //같은현재중심/Factory의실제표식생성기다.
    std::unique_ptr<o::RawFenceShieldCreate> fenceShields_; //현재프레임표/포스필드역할을빌린다.
    std::unique_ptr<o::RawFenceMarkerClear> fenceMarkerClear_; //같은실제물리와표식역할을공유한다.
    std::unique_ptr<o::RawFenceRebuild> fenceRebuild_; //앞선실제검색/생성/정리본체를호출한다.
    std::unique_ptr<o::RawFencePostPop> fencePostPop_; //같은Host와공통장부의최초후처리다.
    std::unique_ptr<o::RawFenceRegular> fenceRegular_; //같은현재프레임과선택된일반부모다.
    std::unique_ptr<o::RawFenceLifetime> fenceLifetime_; //나머지펜스하위보다먼저반납되는수명부모다.
    std::unique_ptr<NativeFortSaveVirtual> fortSaveVirtual_; //같은 Storage/GameAux를 빌리는 실제 조회기이며 해당 소유자보다 먼저 반납한다.
    std::unique_ptr<o::RawNuggetPostPop> resourceNugget_; //같은Host/난수/확보메모리의너겟후처리다.
    std::shared_ptr<o::GameRandom> buriedRandom_; //실제Client난수의aliasowner로참조수명을보증하고별도seed를만들지않는다.
    std::function<std::uint32_t(std::uint32_t)> buriedChoose_; //실제장기보상owner는약하게빌려Storage역참조순환을피한다.
    std::unique_ptr<o::RawBuriedPostPop> buriedPostPop_; //같은현재전역/실제두할당/공통부모를사용한다.
    std::unique_ptr<o::RawBuriedRegular> buriedRegular_; //현재Frame과난수보다먼저반납하고Host종료까지살아있다.
    std::unique_ptr<o::RegularProcess> resourceRegular_; //할당과생성사이동일new28의소유권만보존한다.
    std::unique_ptr<o::RawSquidDestroy> baseDestroy_; //같은Native공통pre/post깊이를World반납뒤에도보존한다.
    std::unique_ptr<o::DependFormHost> dependForms_; // 장기 Host/분배기 정리가 끝날 때까지 같은 공장·삭제기보다 먼저 반납하지 않는다.
    std::unique_ptr<o::GumpFormHost> gumpForms_; // 실제 Host와 분배기 정리까지 현재 공장/공통 삭제보다 짧은 장기 UI Form 수명이다.
    o::ContentFormState contentFormState_; // 같은 현재 battle/checking/TYPE와 Client 진단 장치를 정렬 본체가 빌린다.
    o::ContentLifetimeState contentLifetimeState_{.notice=0x020000b4U}; //005429c4의 실제 초기 수입 명령이며 Session 대여에서 덮어쓰지 않는다.
    std::unique_ptr<o::ContentFormHost> contentForms_; // 장기 상태/Factory보다 먼저 반납하는 동일 정렬 본체다.
    std::unique_ptr<o::ContentFormLifetime> contentLifetime_; // 같은 Reward/공통 삭제/정렬 본체보다 먼저 반납한다.
    std::array<std::int32_t,188> bombCastTimes_{}; // 원본 TYPE+1b8의 현재 값이며 Session마다 별도 표를 만들지 않는다.
    bool bombCastTimesLoaded_{}; // 최초 자산 값만 한 번 보충하고 재대여 때 현재 값을 덮지 않는다.
    std::array<std::int32_t,188> bombSpawns_{}; //원본 TYPE+1c8의 현재 signed spawns이며 World/Session마다 초기화하지 않는다.
    bool bombSpawnsLoaded_{}; //최초 자산 속성만 한 번 로드하고 이후 현재값을 보존한다.
    o::BombRegularState bombState_{.effect={0x5f,1,0}}; // 보호 PE 헤더5f01과00544c6c의 최초 BSS WORD0을 유지한다.
    std::vector<std::unique_ptr<std::uint32_t[]>> bombSearchMemory_; // 실제 new400의 중첩 호출별 확보/해제 소유권을 LIFO로 보유한다.
    std::unique_ptr<o::RawContentPreviewProcess> contentPreviewLogic_; // 같은 Host의 모든 타이머보다 오래 살며 Session을 참조하지 않는다.
    std::unique_ptr<o::ContentPreviewProcess> pendingContentPreview_; // 원문new18 성공부터 부착까지의 단일 확보 소유권이다.
    std::unique_ptr<o::RawCarrierRegular> carrierRegular_; // 현재 필드 getter와 실제 Client 장치를 빌린다.
    std::unique_ptr<o::RawBombRegular> bombRegular_; // 상태/TYPE/프레임/실제 장치보다 먼저 반납하는 같은 정기 본문이다.
    std::unique_ptr<o::RawFlare> flare_; // Host가 잔류 Regular를 정리할 때까지 같은 효과 본문을 유지한다.
    std::unique_ptr<void,void(*)(void*)> flareReservation_{nullptr,[](void* memory) { ::operator delete(memory); }}; // new28부터 실제 Regular 생성까지 같은 확보 메모리 한 개다.
    o::ManaBoltRegularState manaState_; // 실제 간격과 spacing은 Session 생성/반납에서 재설정하지 않는다.
    o::ManaBoltArrivalState manaArrivalState_; // 현재 프로세스 종류와 같은 간격 주소를 도착 본문에 공급한다.
    std::unique_ptr<o::RawManaBoltArrival> manaArrival_; // 같은 대상 검색/도착 본문은 정기보다 오래 유지한다.
    std::unique_ptr<o::RawManaBoltRegular> manaRegular_; // Host 정리까지 현재 장기 대상 검색과 물리를 빌린다.
    std::unique_ptr<void,void(*)(void*)> manaReservation_{nullptr,[](void* memory) { ::operator delete(memory); }}; // 실제 new28 확보부터 같은 주소의 Regular 구성까지 소유한다.
    std::shared_ptr<o::PlayerWorldState> playerRegularState_; // 현재 Client Player 전역의 alias owner이며 값 사본을 만들지 않는다.
    std::unique_ptr<void,void(*)(void*)> playerRegularReservation_{nullptr,[](void* memory) { ::operator delete(memory); }}; // new28부터 같은 주소의 구성까지 실제 확보 메모리를 보유한다.
    std::shared_ptr<ClientPlayerRecords> attackAlliancesOwner_; // 고정81DWORD BSS 동맹표의 실제 owner만 보유하며 Player base/span을 캐시하지 않는다.
    o::AcidFenceTypes acidTypes_;o::AcidZapState acidState_; // 장기 현재 역할 포인터 뷰이며 값 사본으로 바꾸지 않는다.
    o::FormPacketHeader acidHeader_{0x61,1,11}; //0052ee42의 실제 최초 message/protocol/length를 보존한다.
    std::unique_ptr<o::RawAcidZap> acidZap_; // 참조하는 상태/헤더보다 먼저 반납하고 모든 정기보다 오래 유지한다.
    SoundProcessState soundState_; // Session 대여/반납으로 초기화하지 않는 같은 TYPE+1f0/현재 프레임 장부다.
    std::vector<std::uint32_t> activeSounds_; // 같은 TYPE+6c 토큰이며 최초 실제 이름표 결합에서만 적재한다.
    SoundList* attackSoundNames_{}; // Client 소리 장치의 정체성만 확인하며 짧은 Session 주소는 저장하지 않는다.
    std::function<void(float,float,std::uint32_t)> attackSound_; // 실제 Client 위치 재생 장치를 선택 시 호출한다.
    std::unique_ptr<o::RawWindFlyer> windFlyer_; // 참조하는 TYPE/장부/큰 후단보다 먼저 반납하고 Host보다 오래 유지한다.
    std::unique_ptr<o::RawArcSpire> arcSpire_;std::unique_ptr<o::RawAcidFence> acidFence_; // 같은 장기 물리/상태와 실제 부모를 빌리며 Host 정리까지 생존한다.
    std::unique_ptr<void,void(*)(void*)> attackReservation_{nullptr,[](void* memory) { ::operator delete(memory); }}; // 실제 new28 확보부터 같은 주소의 구성까지 단일 소유한다.
    o::AltarSacrificeState altarState_; // 제단의 현재 두 전역은 Session 대여에서 기본값으로 재설정하지 않는다.
    o::ForcefieldRegularState forcefieldState_; // 현재 사제 역할/진단의 장기 참조를 보관한다.
    std::unique_ptr<o::RawForcefieldRegular> forcefieldRegular_; // 같은 실제 검색/프레임과 Host 정리가 끝날 때까지 유지한다.
    std::unique_ptr<void,void(*)(void*)> ritualReservation_{nullptr,[](void* memory) { ::operator delete(memory); }}; // SharedRegular의 원문 new28 확보부터 같은 주소의 구성까지 소유한다.
    std::unique_ptr<o::SquidFormDispatch> processForms_; //장기Host와같은Pool의실제ProcessForm경로이며UI/내용물가짜처리기는등록하지않는다.
    std::unique_ptr<o::RawSquidTransmission> transmission_; //같은Pool/현재TYPE/GameAux보다먼저반납하는공통실제송신기다.
    std::unique_ptr<RawProcessHostStorage> processes_; // 실제 Pool/TYPE 뒤에 선언하여 그 참조보다 먼저 최종 반납한다.
    const GameAssets* source_;bool borrowed_{};std::uint64_t generation_{}; // 최초 자산 정체성·단일 대여·호스트 관측 번호다.
};
// 실제 보관 중인 자산에서 프레임/SHP를 한 번 구성한다. 게임이나 창은 실행하지 않는다.
std::shared_ptr<RawSurfaceStorage> MakeRawSurfaceStorage(const GameAssets& assets,std::shared_ptr<o::RawAuthorityState> authority={},std::shared_ptr<o::RawGameAuxState> gameAux={});
// 저장/지형 어댑터에서 넘기는 초기 위치다. 등록 뒤 현재 값은 raw 슬롯만 읽는다.
struct SurfaceSeed { /* type: 타입 표에서 객체 종류를 찾는 번호. */ /* owner: 객체나 지역을 소유한 플레이어 번호. */ std::uint32_t type{},owner{};/* frame: 타입에서 사용할 그림 프레임 번호. */ std::int32_t frame{};/* x: X 좌표. */ /* y: Y 좌표. */ float x{},y{}; };
// 표면 객체의 현재 SID와 직렬화할 배치 정보이다.
struct SurfaceSnapshot { /* sid: 원본 풀에서 객체를 찾는 SID 번호. */ o::Sid sid{};/* object: 해당 SID나 출력 항목에 대응하는 객체 자료. */ SurfaceSeed object; };
// 해상도 변경으로 Renderer가 교체되어도 현재 장치에 전달할 수 있는 표시 콜백이다.
struct SurfaceDisplayHooks {
    // suppressed: 현재 표시나 후처리를 억제하는 전역 상태를 조회하는 콜백.
    std::function<bool()> suppressed;
    // invalidate: 변경한 영역의 재그리기를 요청하는 콜백.
    std::function<void(o::SquidDisplayRect,std::uint32_t)> invalidate;
};
// 비표면 runtime이 참조하는 실제 월드 자료다. span은 원본 배열이며 풀/해시/장부의 사본을 만들지 않는다.
// 이 참조는 월드보다 오래 살 수 없고 연결 모듈 해제 전 ClearProcesses를 호출해야 한다.
struct RawWorldCore {
    // pool: 객체 슬롯의 생성·조회·반납에 사용하는 SID 풀.
    o::SidPool& pool;
    // hash: 좌표별 객체 후보를 찾는 공간 해시.
    o::SquidHash& hash;
    // spots: 칸별 점유·통행 비트를 읽는 spot 지도.
    std::span<std::uint8_t> spots;
    // types: 타입 번호로 속성·플래그를 조회하는 타입 표.
    std::span<const o::RiftTypeRecord> types;
    // frames: 타입별 프레임 자료.
    std::span<const o::RiftTypeFrames> frames;
    // shapes: 프레임의 크기·그림 데이터를 조회하는 셰이프 자료.
    std::span<const o::SquidDisplayShape> shapes;
    // bookkeeping: 객체 종류·소유자별 등록 목록과 개수를 관리하는 장부.
    o::SquidPostPopState& bookkeeping;
    // ownerMode: 판본·서버·로딩 상태에 따른 소유권 처리 정책.
    o::SquidOwnerMode& ownerMode;
    // factory: 타입에 맞는 객체를 생성하는 처리기.
    o::SquidFactory& factory;
    // owner: 소유 플레이어 변경을 객체 필드와 장부에 반영하는 처리기.
    o::SquidOwner& owner;
    // frame: 프레임 변경을 물리 프레임·통지·갱신 요청에 반영하는 처리기.
    o::SquidFrame& frame;
    // pop: 객체를 공간 지도에 등록하는 Pop 처리기.
    o::SquidPop& pop;
    // unpop: 객체의 공간 등록을 해제하는 Unpop 처리기.
    o::SquidUnpop& unpop;
    // postPop: 객체 Pop 이후 목록·공간 후처리를 수행하는 처리기.
    o::SquidPostPop& postPop;
    // display: 객체·프레임에서 실제 화면 출력 요청을 만드는 처리기.
    o::SquidDisplay& display;
    // building: 일반 건물의 공간 등록·해제를 반영하는 처리기 또는 상태.
    o::RawBuildingSpace& building;
    // graph: 서로 연결된 표면의 Graph 소속을 관리하는 처리기.
    o::RawGraph& graph;
    // neighbors: 발자국에 인접한 표면·객체를 조회하는 검색기.
    o::RawSquidNeighbors& neighbors;
    // destroy: 객체 삭제의 전처리·공간 해제·후처리를 실행하는 처리기.
    o::RawSquidDestroy& destroy;
    // virtualDestroy: 타입별 가상 삭제 경로를 선택하는 분배기.
    o::RawSquidDestroyDispatch& virtualDestroy;
    // surfaces: 표면 객체의 공간·연결·수명 처리 자료.
    o::RawSurfaceLifecycle& surfaces;
    // bridgeEvents: 다리의 연결·붕괴 변화에 따른 이벤트 처리기.
    o::RawBridgeEvents& bridgeEvents;
    // forms: 객체에 부착된 Form의 생성·통지·수명 처리기.
    o::SquidFormDispatch& forms;
    // dependencies: 같은 풀/삭제 깊이/ProcessForm 통지를 사용하는 실제 감시 Form 쌍이다.
    o::DependFormHost& dependencies;
    // processes: 공유 커널에 연결한 객체 프로세스 호스트.
    o::SquidProcessHost& processes;
    // processState: 프로세스 실행·부착·이벤트 분배에 사용하는 상태.
    o::SquidProcessState& processState;
    // kernel: 프로세스 등록과 프레임 실행을 담당하는 커널.
    o::Kernel& kernel;
    // bridgeState: 같은 월드의 실제 표면 소유자 분배·연결이 읽는 현재 mutable 전역이다.
    o::BridgeConnectState& bridgeState;
};
// 표면의 기존 훅을 합성한 미션 runtime 경계다. 새 월드 생성 후 첫 객체 생성/Load 전에 한 번 연결한다.
struct RawWorldRuntimeHooks {
    // assets: 타입·셰이프·팔레트 자산 또는 해당 자산의 처리 경계.
    o::SquidDestroyHooks assets;
    // destroy: 객체 삭제의 전처리·공간 해제·후처리를 실행하는 처리기.
    o::SquidAssetDestroy destroy;
    // regular: 주기 동작을 수행하는 Regular 프로세스 연결.
    o::RegularHandler regular;
    // transmit: Form 데이터 작성과 송신을 연결하는 전송 경계.
    o::ProcessFormTransmission transmit;
    // walkerFall: 지정 이동 유닛의 추락 처리를 실행하는 콜백.
    std::function<bool(o::Sid)> walkerFall;
    // loadingDepth: 현재 로딩 중첩 깊이를 외부 상태에 전달하는 콜백.
    std::function<void(std::uint32_t)> loadingDepth;
    // formTransmit: 실제 DependForm 서버 Pop의 현재 raw Form/flags 전송 요청 경계다.
    o::FormPopTransmit formTransmit;
    o::BattlePacketSend squidPacket; //일반Squid writer가완성한현재패킷을같은실제방송분배기로보낸다.
    std::function<bool(std::int32_t)> squidConnected; // 원문 Player+50 bit1의 대상별 접속 관문이다.
    std::function<void(std::int32_t,std::span<const std::uint8_t>)> squidSend; // 같은 현재 대상의 연결 객체로만 패킷을 보낸다.
    o::DependFormNotice dependencyNotice; // watcher의 실제 가상+34다. 누락 시 기존 ProcessForm 통지를 사용한다.
    std::function<void(const o::BridgeLifecycleEvent&)> bridgeEffect; // 실제 세션의 다리 파편/위치 소리 소비자이며 runtime 설치 전에 필수로 공급한다.
    RawSurfaceCarrierBindings carrierRegular; // 현재 큰 Carrier 하위만 실제 World pin과 함께 공개한다.
    RawSurfaceDamageableBindings damageable; // 원문의 현재 가상98 전체 분배를 실제 World pin과 함께 공개한다.
    RawSurfaceBombBindings bombRegular; // 현재 큰 시전/검색/수신만 World 수명으로 제공하며 실제 pin은 같은 World가 연결한다.
    o::ContentFormNotice contentNotice; // 현재 Session의 파생 부모 통지이며 실제 빈 부모는 장기 분배기가 직접 처리한다.
    o::ContentPriestNotice capturedContent; // 기존 전체 포획 안내 본문을 선택된 현재 Runtime으로 전달한다.
    RawSurfaceDudeBindings dude; // 현재 기존 전체 경로 이동/진입점의 실제 Runtime이다.
    RawSurfaceResidenceBindings residence; // 기존 실제 Dude 생성/진입점/작업의 현재 Runtime 대여다.
    RawSurfaceFactoryBindings factoryRegular; // 현재 전체 업그레이드/플레어를 실제 World pin과 공개한다.
    RawSurfaceVortexBindings vortexRegular; // 신전의 큰 현재 후단만 같은 전체 Runtime 수명으로 공개한다.
    RawSurfaceAttackBindings attacks; // 큰 빔/피해/분해만 현재 전체 Runtime 수명으로 공개한다.
    RawSurfacePlayerBindings playerRegular; // 현재 Template getter/Notify만 실제 전체 Runtime과 함께 공개한다.
    RawSurfacePriestBindings priestRegular; // 큰 고유 후단만 기존 Session 전체 수명으로 공개한다.
    RawSurfaceRitualBindings ritualRegular; // 실제 큰 의식만 같은 전체 Runtime pin과 함께 공개한다.
    o::GumpFormNotice gumpNotice; // 현재 Session이 제공한 실제 UI 가상 통지이며 미연결이면 장기 실제 UI 등록표를 사용한다.
};
// 같은 SID 풀·공간 지도에서 표면 객체의 생성·등록·수명·표시를 관리하는 월드이다.
class RawSurfaceWorld {
public:
    // 프레임/타입/SHP를 소유하여 GUI 참조와 raw 조회가 같은 판본을 사용하게 한다.
    RawSurfaceWorld(o::OriginalEdition edition,std::span<const o::RiftTypeRecord> types,
        std::span<const o::RiftTypeFrames> frames,std::span<const o::SquidDisplayShape> shapes,
        o::BridgeConnectState links,std::uint32_t terrainType,o::Kernel* processKernel=nullptr,std::shared_ptr<RawSurfaceStorage> storage={},bool adoptPrepared=false,bool* sharedSavedGame=nullptr,std::shared_ptr<o::RawAuthorityState> authority={},std::shared_ptr<o::RawGameAuxState> gameAux={},std::shared_ptr<o::FortSerializationGlobals> serialization={}); // 준비 대여는 실제 물리를 사용하며 저장 게임 관문은 첫 객체 전부터 Client의 같은 bool을 빌린다.
    // 실제 Client는 같은 전역 Kernel을 빌리고 독립 월드만 자체 Kernel을 소유한다. 빌린 Kernel은 월드보다 오래 살아야 한다.
    // 빌린 경우 호출자는 모듈 반납 전에 현재 대여의 최종 정리를 마쳐야 한다. 전체 Kernel 소멸은 장기 Storage가 소유한다.
    ~RawSurfaceWorld();
    // 표면 월드는 모듈과 주소를 공유하므로 복사 생성을 금지한다.
    RawSurfaceWorld(const RawSurfaceWorld&)=delete;
    // 표면 월드는 모듈과 주소를 공유하므로 복사 대입을 금지한다.
    RawSurfaceWorld& operator=(const RawSurfaceWorld&)=delete;
    // 본섬→행 우선 noIsland→다리 순으로 일반 Pop을 실행하고 마지막에 전체 Graph를 재구성한다.
    void Load(std::span<const SurfaceSeed> seeds);
    // 같은 풀에 실제 미션 모듈을 구성할 때 사용한다. 반환 참조의 수명은 이 월드와 같다.
    RawWorldCore Core();
    const std::shared_ptr<RawSurfaceStorage>& Storage() const; // 미니맵도 Session이 아닌 동일 물리 소유자를 직접 빌린다.
    void SynchronizePeer(std::uint32_t owner); //004a7350의 실제 같은 월드/전송/공간 재등록을 참가자별로 실행한다.
    void TransmitDeletion(o::Sid sid,std::uint32_t flags); // 공통 삭제의 -1/-2/0/flags를 같은 현재 가상 writer·버퍼·방송 부모로 전달한다.
    //원본옵션의TYPE+c4 쓰기가같은월드의188TYPE를직접사용하게한다. 새사본을만들지않는다.
    std::span<o::RiftTypeRecord> MutableTypes();
    // 최초객체/Runtime등록전에원본모드의실제소유권·연결색·다리붕괴소비자를함께설정한다.
    void ConfigureInstallModes(bool fort,bool battle,bool challenge,bool editor);
    // 미리보기도 같은 실제 연결 생성기와 현재 표면 전역을 사용한다.
    o::RawBridgeConnect& BridgeConnections();
    // 같은 저장소를 사용하는 자산/Regular/Form 전송/낙하/로딩 경계를 설치한다. 미연결 콜백을 생략하지 않는다.
    void BindRuntime(RawWorldRuntimeHooks hooks);
    void BindRuntimePin(std::function<std::shared_ptr<void>()> pin); //실제외곽owner공개뒤현재World대여들에같은pin장치를연결한다.빈함수는최종C++소멸전반납이다.
    void BindContainedUnpop(const std::shared_ptr<o::RawSquidContainedUnpop>& binding); // 같은 풀의 Session 종단을 약한 참조로 빌린다. 반납/소멸 뒤에는 월드 기본 종단을 사용한다.
    // 첫 객체 생성 전에 공통 삭제의 관찰 경계를 실제 보상/현재 선택/선택해제·소리 소비자로 한 번 교체한다.
    void BindDeletion(o::SquidReward& reward,std::function<o::Sid()> selected,o::SquidDeletionHooks hooks);
    // 후설치와 같은 현재 원본 삭제 전역이다. 별도 세션 사본을 만들지 않는다.
    o::SquidDeletionState& DeletionState();
    // 현재 후설치된 실제 공통 삭제의 검사/Pre/Post를 파생 자산과 공유한다.
    o::SquidDestroyLifecycle& CommonDeletion();
    // 원본 Fort 순서대로 Create/필드 저장/Pop하는 로더의 시작과 종료다. 종료 시 Graph를 재구성한다.
    void BeginLoad();
    // 객체 로딩을 끝내고 Graph를 재구성한다.
    void FinishLoad();
    // 실제 캠페인 부모가 Graph(false)를 이미 실행한 뒤 로딩 상태만 종료한다. Graph/풀/해시를 재구성하지 않는다.
    void FinishLoadAfterGraph();
    // 로더와 실제 명령이 사용하는 같은 가상 생성·SHP 공간 등록·해제·재등록이다.
    o::Sid Create(std::uint32_t type,std::uint32_t flags=0);
    // 객체를 지정 좌표에 배치해 공간에 등록한다.
    void Pop(o::Sid sid,float x,float y,std::uint32_t flags);
    // 객체를 공간 등록에서 해제한다.
    void Unpop(o::Sid sid,std::uint32_t flags);
    // 객체의 공간 등록을 현재 상태로 다시 한다.
    void Repop(o::Sid sid,std::uint32_t flags);
    void AttachBaseAsset(o::Sid sid,o::Sid parent,std::uint32_t flags); //004ad330의 진단 복귀/좌표/내용물 UI→공통 부착을 같은 World에서 실행한다.
    // 외부 연결 모듈을 해제하기 전에 예약 객체를 먼저 정리한다. 월드 자료는 유지한다.
    void ClearProcesses();
    RawProcessHostStorage::ClearPass ClearProcessesForState(); // 실제 단일 Clear 정상 복귀의 증빙을 발급한다.
    void ReturnProcessBindingsForState(RawProcessHostStorage::ClearPass&& pass); // 같은 증빙으로 현재 처리기 대여만 끝내며 Regular 잔류는 유지한다.
    bool ProcessBindingsReturned() const; // 실제 소비된 Returned 증빙의 존재를 조회하며 공개 성공 setter는 제공하지 않는다.
    void DrainProcesses(); // 명시 전체 Kernel의 최종 소멸 전용이며 원문 Clear 한 번과 구별한다.
    void DrainCurrentProcessBindingsForShutdown(); // 현재 대여의 일반 종료만 반납하며 이전 Native 잔류와 다른 Storage는 건드리지 않는다.
    // 파생 로더의 중첩 깊이를 표면과 비표면 몸체에 동일하게 전달한다.
    void SetLoadingDepth(std::uint32_t depth);
    // 원본 고정 게임 시각을 모든 Regular에 공급한다. 정지 중에는 커널을 실행하지 않는다.
    void RunFrame(o::FrameTime time,bool paused);
    void PrepareFrame(o::FrameTime time); // 같은 시각만 공급한다. 실제 Client는 이후 전역 Kernel을 정확히 한 번 실행한다.
    void BindBridgeDecay(const std::uint32_t& editor,std::function<void(o::Sid)> carriers,std::function<void(o::Sid)> sound,std::function<void(o::FrameTime)> time={}); //현재 Editor/대피/소리/원문 현재 시각을 첫 Frame 전에 연결한다.
    void DecayBridgeCell(o::FrameTime time,o::Sid sid); //같은 현재 시각에서 실제 수명/Graph/가상 삭제/표시를 실행한다.
    void ScanBridgeDecay(o::FrameTime time,bool paused); //독립 World도 같은 현재 스캔 저장소와 정지/Editor/권한 관문을 사용한다.
    // 카메라/viewport와 현재 Renderer의 표시 전달 경로를 갱신한다.
    void SetDisplay(o::SquidDisplayView view,SurfaceDisplayHooks hooks);
    void BindMetaRefresh(std::function<void(std::span<const std::uint8_t>)> refresh); //현재 World의 실제 메타88/8c 장치를 설치하며 일반 view 교체로 반납하지 않는다.
    // 지정 위치의 실제 객체/받침을 조회한다. 없으면 SID 0이다.
    o::Sid Find(float x,float y,std::uint32_t type) const;
    // vtable +0x10의 삭제 재정의를 거쳐 연결 객체·장부·프로세스를 함께 정리한다.
    bool Destroy(o::Sid sid,std::uint32_t flags=0);
    // 저장 건물의 소유자를 받침에 반영하는 기존 초기 월드 어댑터의 경계다.
    void SetSupportOwner(float x,float y,std::uint32_t owner);
    // 사제/신전의 전용 몸체를 상위에서 선택한 뒤 나머지 자산 +74를 현재 표로 호출한다.
    void SetAssetOwner(o::Sid sid,std::uint32_t owner);
    // 표시/검사에 현재 살아 있는 자산만 제공한다. ProcessForm은 제외한다.
    std::vector<SurfaceSnapshot> Objects() const;
    // 변경 요청은 한 번만 소비한다. 원본 표시가 전체 갱신으로 억제되어도 논리 변경은 남긴다.
    bool TakeChanged();
    // 깊이/Graph/프로세스/공간의 실제 상태를 읽기 전용으로 노출한다.
    std::string Report() const;
private:
    struct Impl;
    // impl_: 공개 인터페이스 뒤의 구현 상태와 연결 객체.
    std::unique_ptr<Impl> impl_;
};
}
