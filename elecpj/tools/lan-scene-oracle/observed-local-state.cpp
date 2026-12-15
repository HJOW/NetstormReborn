// Client State·활동·시계 표본을 현재 저장소에서만 읽으며 기록기·시각·난수 호출을 추가하지 않는다.
#include "observed-local-state.h"
#include "client/ClientLocalStateGlobals.h"
#include "client/ClientConnectionActivityGlobals.h"
#include "client/ClientRandomGlobals.h"
#include <bit>
#include <cstdint>
#include <sstream>
#include <stdexcept>

namespace netstorm::observation { // 제품 상태를 쓰지 않는 독립 관측 범위다.
namespace {
// 임의 BYTE 전체를 길이와 소문자 hex로 기록해 빈 값과 NUL을 보존한다.
void Bytes(std::ostringstream& out,std::span<const std::uint8_t> bytes) {
    if(bytes.size()>1048576) throw std::range_error("상태 관측 BYTE 상한");
    constexpr char digits[]="0123456789abcdef";out << bytes.size() << '\t';
    for(const auto byte:bytes) out << digits[byte>>4] << digits[byte&15]; // 실제 전체 바이트 순서다.
}
// 현재 integer 배열을 원래 DWORD 폭으로 출력한다.
template<class Values> void Words(std::ostringstream& out,const char* name,const Values& values) {
    out << name;for(const auto value:values) out << '\t' << static_cast<std::uint32_t>(value);out << '\n'; // 순서와 부호 비트를 모두 보존한다.
}
}
// 다섯 상태·토큰 현황·장기 시간/활동 물리와 난수 보조값을 읽는다.
std::string DumpObservedLocalState(client::ClientLocalStateGlobals& local,client::ClientConnectionActivityGlobals& activity,client::ClientRandomGlobals& random) {
    std::ostringstream out;out << "netstorm_local_state\t1\n";
    const auto& blocks=local.Blocks();
    for(std::size_t i=0;i<blocks.size();++i) { // 다섯 블록의 모든36DWORD를 원문 순서대로 보존한다.
        out << "block\t" << i;for(const auto value:blocks[i]) out << '\t' << value;out << '\n';
    }
    for(std::size_t i=0;i<blocks.size();++i) { // 각 Zone token의 NULL·미등록·소유 원문을 구별한다.
        const auto token=blocks[i][32];out << "zonePacket\t" << i << '\t' << token << '\t';
        if(!token) {out << "0\t0\t\n";continue;}
        try { const auto packet=local.ZonePackets().Acquire(token);out << "2\t";Bytes(out,*packet);out << '\n'; }
        catch(const std::out_of_range&) {out << "1\t0\t\n";} // 이전 State의 이미 반환된 token도 빈 활성 패킷과 구별한다.
    }
    const std::uint32_t fields[] = {
        static_cast<std::uint32_t>(local.DebugBurst()), // 현재 DebugBurst 저장소다.
        static_cast<std::uint32_t>(local.JoinTestBattleCommand()), // 현재 JoinTestBattleCommand 저장소다.
        static_cast<std::uint32_t>(local.ViewMetaCommand()), // 현재 ViewMetaCommand 저장소다.
        static_cast<std::uint32_t>(local.InvalidTerritory()), // 현재 InvalidTerritory 저장소다.
        static_cast<std::uint32_t>(local.FirstMenuPending()), // 현재 FirstMenuPending 저장소다.
        static_cast<std::uint32_t>(local.UserUpdated()), // 현재 UserUpdated 저장소다.
        static_cast<std::uint32_t>(local.TellTips()), // 현재 TellTips 저장소다.
        static_cast<std::uint32_t>(local.TipNumber()), // 현재 TipNumber 저장소다.
        static_cast<std::uint32_t>(local.IntroAvailable()), // 현재 IntroAvailable 저장소다.
        static_cast<std::uint32_t>(local.AutoDemo()), // 현재 AutoDemo 저장소다.
        static_cast<std::uint32_t>(local.ZonePending()), // 현재 ZonePending 저장소다.
        static_cast<std::uint32_t>(local.SourceType()), // 현재 SourceType 저장소다.
        static_cast<std::uint32_t>(local.Begin()), // 현재 Begin 저장소다.
        static_cast<std::uint32_t>(local.CentralCreated()), // 현재 CentralCreated 저장소다.
        static_cast<std::uint32_t>(local.LoginProgressSerial()), // 현재 LoginProgressSerial 저장소다.
        static_cast<std::uint32_t>(local.RestoreOwner()), // 현재 RestoreOwner 저장소다.
        static_cast<std::uint32_t>(local.RestoreSubscriber()), // 현재 RestoreSubscriber 저장소다.
        static_cast<std::uint32_t>(local.NoRestartSerial()), // 현재 NoRestartSerial 저장소다.
        static_cast<std::uint32_t>(local.ScriptBreak()), // 현재 ScriptBreak 저장소다.
        static_cast<std::uint32_t>(local.AbortPending()), // 현재 AbortPending 저장소다.
        static_cast<std::uint32_t>(local.StateAuxCC()), // 현재 StateAuxCC 저장소다.
        static_cast<std::uint32_t>(local.MetadataMode()), // 현재 MetadataMode 저장소다.
        static_cast<std::uint32_t>(local.MetaConnected()), // 현재 MetaConnected 저장소다.
        static_cast<std::uint32_t>(local.ConnectionNotified()), // 현재 ConnectionNotified 저장소다.
        static_cast<std::uint32_t>(local.CachedPeerIndex()), // 현재 CachedPeerIndex 저장소다.
        static_cast<std::uint32_t>(local.CachedPeerValue()), // 현재 CachedPeerValue 저장소다.
        static_cast<std::uint32_t>(local.CachedPeerFieldA4()), // 현재 CachedPeerFieldA4 저장소다.
        static_cast<std::uint32_t>(local.CachedPeerFieldA8()), // 현재 CachedPeerFieldA8 저장소다.
        static_cast<std::uint32_t>(local.HudModeCommand()), // 현재 HudModeCommand 저장소다.
        static_cast<std::uint32_t>(local.AddIslandCommand()), // 현재 AddIslandCommand 저장소다.
        static_cast<std::uint32_t>(local.SynchronizationConnection()), // 현재 SynchronizationConnection 저장소다.
        static_cast<std::uint32_t>(local.SynchronizationReplyMode()), // 현재 SynchronizationReplyMode 저장소다.
        static_cast<std::uint32_t>(local.GameTicks()), // 현재 GameTicks 저장소다.
        static_cast<std::uint32_t>(local.CdPresent()), // 현재 CdPresent 저장소다.
        static_cast<std::uint32_t>(local.MetaRefresh()), // 현재 MetaRefresh 저장소다.
        static_cast<std::uint32_t>(local.MetaRebuild()), // 현재 MetaRebuild 저장소다.
        static_cast<std::uint32_t>(local.MetaCdPresent()), // 현재 MetaCdPresent 저장소다.
        static_cast<std::uint32_t>(local.MetaPending()), // 현재 MetaPending 저장소다.
        static_cast<std::uint32_t>(local.LocalServerToken()), // 현재 LocalServerToken 저장소다.
        static_cast<std::uint32_t>(local.BattleTerritory()), // 현재 BattleTerritory 저장소다.
        static_cast<std::uint32_t>(local.MetaFirstReset()), // 현재 MetaFirstReset 저장소다.
    };
    Words(out,"localFields",fields);
    const std::uint32_t flags[] = {static_cast<std::uint32_t>(local.SavedGame()),static_cast<std::uint32_t>(local.Simulconnect())};Words(out,"localFlags",flags);
    const double deadlines[] = {local.ActivityEnd(),local.CaptureEnd(),local.ConnectEnd(),local.LoginEnd(),local.ReconnectSaveEnd(),local.LocalServerSearchEnd(),local.LocalServerRetryEnd(),local.MonitorTime().deadline,local.ClockSamples().next,activity.HeartbeatEnd()};
    out << "deadlines";for(const auto value:deadlines) out << '\t' << std::bit_cast<std::uint64_t>(value);out << '\n'; // 각 double의 원래64비트다.
    const auto& monitor=local.MonitorTime();const auto ambient=local.AmbientSound();
    const std::uint32_t monitorValues[] = {monitor.initialized,static_cast<std::uint32_t>(monitor.monitor),static_cast<std::uint32_t>(monitor.alert),static_cast<std::uint32_t>(ambient.kind),static_cast<std::uint32_t>(ambient.forced)};Words(out,"monitorAmbient",monitorValues);
    const auto& clock=local.ClockSamples();const std::uint32_t counters[] = {clock.latencyMilliseconds,clock.sent,clock.received};Words(out,"clockCounters",counters);
    out << "clockSamples\t" << clock.samples.size();for(const auto& sample:clock.samples) {out << '\t';Bytes(out,sample);}out << '\n'; // 70개 물리32BYTE와 각 길이다.
    Words(out,"zoneWords",local.ZoneWords());Words(out,"warnings",local.PlayerNoMakeWarnings());
    out << "previousHandle\t";Bytes(out,local.PreviousHandle());out << '\n';
    out << "testBattleAddress\t";Bytes(out,local.TestBattleAddress());out << '\n';
    out << "metaZones\t";Bytes(out,local.MetaZoneRecords());out << '\n';
    Words(out,"activityFrames",activity.Frames());Words(out,"activityWall",activity.WallSeconds());
    const std::uint32_t activityFields[] = {activity.ActiveStamp(),activity.ActiveZoneWord(),activity.AutoRestart()};Words(out,"activityFields",activityFields);
    const std::uint32_t randomFields[] = {random.GameMode(),random.FortCoreSeed(),random.SubscriberIdInitialized()};Words(out,"randomFields",randomFields);
    return out.str();
}
}
