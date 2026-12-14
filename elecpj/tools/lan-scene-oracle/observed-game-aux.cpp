// 같은 Client의 실제 게임 보조 전역을 원래 비트로 읽는 검사 실행본 전용 구현이다.
#include "observed-game-aux.h"
#include "o/RawGameAuxState.h"
#include <bit>
#include <cstdint>
#include <sstream>
namespace netstorm::observation { // 게임 상태의 소유권을 가져가지 않는다.
// 정해진 순서로 각 필드만 읽고 시각·난수·게임 효과는 실행하지 않는다.
std::string DumpObservedGameAux(o::RawGameAuxState& aux) {
    std::ostringstream out; out<<"gameAux"; // 원래 폭의 unsigned 비트 문자열이다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.DudeProviderIndex()); // dudeProviderIndex: 실제 i32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.OrdinaryGeysers()); // ordinaryGeysers: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.GeyserFrameFlag()); // geyserFrameFlag: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.SavedGeyserCount()); // savedGeyserCount: 실제 u32 비트다.
    out<<'\t'<<std::bit_cast<std::uint64_t>(aux.GeyserDeadline()); // geyserDeadline: 실제 f64 비트다.
    out<<'\t'<<std::bit_cast<std::uint64_t>(aux.CleanupDeadline()); // cleanupDeadline: 실제 f64 비트다.
    out<<'\t'<<std::bit_cast<std::uint64_t>(aux.SecondaryGeyserDeadline()); // secondaryGeyserDeadline: 실제 f64 비트다.
    out<<'\t'<<std::bit_cast<std::uint64_t>(aux.SpellDeadline()); // spellDeadline: 실제 f64 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.IncomePrimed()); // incomePrimed: 실제 u32 비트다.
    out<<'\t'<<std::bit_cast<std::uint64_t>(aux.ScheduledDrawDeadline()); // scheduledDrawDeadline: 실제 f64 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.BattleFinishFrames()); // battleFinishFrames: 실제 u8 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.TotalCost()); // totalCost: 실제 i32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.ResourcePool()); // resourcePool: 실제 i32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.RefundPercent()); // refundPercent: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.AllowAnyCapture()); // allowAnyCapture: 실제 i32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.Archipelago()); // archipelago: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.TerrainEnabled()); // terrainEnabled: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.ArchipelagoMinimum()); // archipelagoMinimum: 실제 i32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.ArchipelagoMaximum()); // archipelagoMaximum: 실제 i32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.ArchipelagoPercent()); // archipelagoPercent: 실제 u32 비트다.
    out<<'\t'<<std::bit_cast<std::uint32_t>(aux.LostX()); // lostX: 실제 f32 비트다.
    out<<'\t'<<std::bit_cast<std::uint32_t>(aux.LostY()); // lostY: 실제 f32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.DefaultSp()); // defaultSp: 실제 i32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.GeyserType()); // geyserType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.SunArcherType()); // sunArcherType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.SunFlyerType()); // sunFlyerType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.SunCannonType()); // sunCannonType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.SunFenceType()); // sunFenceType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.WindFlyerType()); // windFlyerType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.GravityEffectType()); // gravityEffectType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.MeteorEffectType()); // meteorEffectType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.StateNotifyType()); // stateNotifyType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.WindArcherType()); // windArcherType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.RainFlyerType()); // rainFlyerType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.SunBalloonType()); // sunBalloonType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.WindBalloonType()); // windBalloonType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.RainBalloonType()); // rainBalloonType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.BulfType()); // bulfType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.RainWalkerType()); // rainWalkerType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.PriestForcefieldType()); // priestForcefieldType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.DamageRegularEvent()); // damageRegularEvent: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.ConstructionRegularEvent()); // constructionRegularEvent: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.DudePathType()); // dudePathType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.PathTraceLevel()); // pathTraceLevel: 실제 i32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.FieryTailProcessType()); // fieryTailProcessType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.StreakProcessType()); // streakProcessType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.RegularProcessType()); // regularProcessType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.SoundProcessType()); // soundProcessType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.ConstructionProcessType()); // constructionProcessType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.ConstructionBlocked()); // constructionBlocked: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.ConstructionDisplaceGenus()); // constructionDisplaceGenus: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.EmptyCarrierType()); // emptyCarrierType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.FreeTechnologyType()); // freeTechnologyType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.TempleProductType()); // templeProductType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.BombFlareType()); // bombFlareType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.FenceMarkerType()); // fenceMarkerType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.FenceShieldType()); // fenceShieldType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.SunAviaryProcessType()); // sunAviaryProcessType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.WindAviaryProcessType()); // windAviaryProcessType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.RainAviaryProcessType()); // rainAviaryProcessType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.EmptyGeyserType()); // emptyGeyserType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.FirstLocalGeyserQuantity()); // firstLocalGeyserQuantity: 실제 i32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.LastLocalGeyserQuantity()); // lastLocalGeyserQuantity: 실제 i32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.IslandDropBlocked()); // islandDropBlocked: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.IslandStumpType()); // islandStumpType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.QuickBuild()); // quickBuild: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.QuickVortex()); // quickVortex: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.DeveloperCombatResizeCommand()); // developerCombatResizeCommand: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.DeveloperScatterRow()); // developerScatterRow: 실제 i32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.RainCannonType()); // rainCannonType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.ThunderCannonType()); // thunderCannonType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.PuzzlePieceType()); // puzzlePieceType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.WindBlockerType()); // windBlockerType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.ProcessFormType()); // processFormType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.DependFormType()); // dependFormType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.SharedRegularProcessType()); // sharedRegularProcessType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.ProcessTypeEnd()); // processTypeEnd: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.EvilRayProcessType()); // evilRayProcessType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.ParticleSource()); // particleSource: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.FlyerProcessType()); // flyerProcessType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.GunProcessType()); // gunProcessType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.FireAnimationProcessType()); // fireAnimationProcessType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.RotateAnimationProcessType()); // rotateAnimationProcessType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.DaisProcessType()); // daisProcessType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.AltarType()); // altarType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.DaisType()); // daisType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.PriestType()); // priestType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.FakeSurfaceType()); // fakeSurfaceType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.RuneType()); // runeType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.RainBlockerType()); // rainBlockerType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.GrowingRainBlockerType()); // growingRainBlockerType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.NuggetType()); // nuggetType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.VerifySid()); // verifySid: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.PreviousVerifySid()); // previousVerifySid: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.SupportTypeWas()); // supportTypeWas: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.FirstTimerFactoryType()); // firstTimerFactoryType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.SecondTimerFactoryType()); // secondTimerFactoryType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.OutpostType()); // outpostType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.TerrainType()); // terrainType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.EdgeFarmType()); // edgeFarmType: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.WorldGeyserMargin()); // worldGeyserMargin: 실제 i32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.SubscriberMarker()); // subscriberMarker: 실제 u32 비트다.
    out<<'\t'<<static_cast<std::uint32_t>(aux.PriestQuarterHp()); // priestQuarterHp: 실제 bool 비트다.
    out<<'\n'; return out.str();
}
// 원래 배열 전체를 각 이름의 독립 TSV 행에 쓰고 중앙 좌표는 f32 원문 비트로 출력한다.
std::string DumpObservedGameAuxArrays(o::RawGameAuxState& aux) {
    std::ostringstream out;
    out<<"missionSettings";
    for (const auto value : aux.MissionSettings()) out<<'\t'<<value; // 미션 설정의 실제 순서다.
    out<<"\nworldDecorationTypes";
    for (const auto value : aux.WorldDecorationTypes()) out<<'\t'<<value; // 네 장식의 실제 순서다.
    out<<"\nmanoSpellTypes";
    for (std::size_t index=0; index<3; ++index) out<<'\t'<<aux.ManoSpellType(index); // 세 주문 TYPE를 현재 장기 저장소에서 읽는다.
    out<<"\ncentralPosition";
    for (const auto value : aux.CentralPosition()) out<<'\t'<<std::bit_cast<std::uint32_t>(value); // 숫자 변환 없이 실제 좌표 비트다.
    out<<"\ntypeUse";
    for (const auto value : aux.TypeUse()) out<<'\t'<<+value; // NUL 뒤를 생략하지 않고 256BYTE를 모두 보존한다.
    out<<'\n'; return out.str();
}
// 각 생성자와 공통 전송이 실제로 보유한 헤더·길이·상태 및 버퍼 전체를 읽는다.
std::string DumpObservedGameAuxWire(o::RawGameAuxState& aux) {
    std::ostringstream out; out<<"wireHeaderBytes";
    // 각 헤더의 현재 두 BYTE를 실제 생성자 순서로 보존한다.
    const auto appendBytes=[&](const auto& bytes) { for (const auto value : bytes) out<<'\t'<<+value; };
    appendBytes(aux.GunProcessHeader()); appendBytes(aux.FlyerProcessHeader()); appendBytes(aux.SunAviaryHeader());
    appendBytes(aux.WindAviaryHeader()); appendBytes(aux.RainAviaryHeader()); appendBytes(aux.BombTimerHeader());
    appendBytes(aux.DaisProcessHeader()); appendBytes(aux.ConstructionHeader()); appendBytes(aux.RotateAnimationHeader());
    appendBytes(aux.FireAnimationHeader()); appendBytes(aux.ConstructionRequestHeader()); appendBytes(aux.Packet0cHeader());
    const auto& path=aux.PathPacketHeader(); const auto& battle=aux.BattleStartPeerHeader();
    out<<"\nwireHeaderValues\t"<<aux.BombTimerInitialLength()<<'\t'<<aux.ConstructionRequestLength()<<'\t'<<aux.Packet0cInitialLength()
       <<'\t'<<+path.packetId<<'\t'<<+path.packetFlags<<'\t'<<path.packetLength<<'\t'<<+battle.message<<'\t'<<+battle.protocol<<'\t'<<battle.length;
    auto& tx=aux.SquidTransmission(); out<<"\ntransmissionHeaders";
    // 서로 다른 선언 길이를 반환 패킷 크기로 대체하지 않는다.
    const auto appendHeader=[&](const auto& header) { out<<'\t'<<+header.message<<'\t'<<+header.protocol<<'\t'<<header.length; };
    appendHeader(tx.forms.dependency); appendHeader(tx.forms.content); appendHeader(tx.forms.deletion);
    appendHeader(tx.update); appendHeader(tx.compressed); appendHeader(tx.sharedRegular);
    out<<"\ntransmissionState\t"<<tx.deletion.sid<<'\t'<<tx.deletion.token<<'\t'<<static_cast<std::uint32_t>(tx.compress)
       <<'\t'<<tx.clientSidAllowed<<'\t'<<tx.sameOwnerEnabled<<'\t'<<tx.lastOwner<<'\t'<<tx.compressedCount<<'\t'<<tx.compressedBytes<<'\t'<<tx.syncTarget;
    out<<"\ntransmissionBuffer";
    for (const auto value : tx.buffer) out<<'\t'<<+value; // 최종 송신 길이 뒤의 잔여 바이트도 숨기지 않는다.
    out<<'\n'; return out.str();
}
}
