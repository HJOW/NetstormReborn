// 창과 네트워크 없이 실제 Client 상태 owner의 초기·명시 입력을 관측한다.
#include "observed-local-state.h"
#include "client/ClientLocalStateGlobals.h"
#include "client/ClientConnectionActivityGlobals.h"
#include "client/ClientRandomGlobals.h"
#include <bit>
#include <cstdint>
#include <fcntl.h>
#include <io.h>
#include <iostream>
#include <vector>

// 세 실제 owner의 최초 상태와 구분 가능한 명시 변경을 차례로 출력한다.
int main() {
    _setmode(_fileno(stdout),_O_BINARY); // Windows 출력의 LF 변환을 막는다.
    netstorm::client::ClientLocalStateGlobals local;netstorm::client::ClientConnectionActivityGlobals activity;netstorm::client::ClientRandomGlobals random;
    std::cout << netstorm::observation::DumpObservedLocalState(local,activity,random);
    auto& blocks=local.Blocks();
    for(std::size_t i=0;i<blocks.size();++i) for(std::size_t j=0;j<blocks[i].size();++j) blocks[i][j]=0xa5000000U+static_cast<std::uint32_t>(i*36+j); // 다섯 원래 블록의 모든 칸에 구분 가능한 입력을 쓴다.
    auto& packets=local.ZonePackets();const auto first=packets.Adopt({0,9,255,10}),empty=packets.Adopt(std::vector<std::uint8_t>{}),stale=packets.Adopt({7});packets.Release(stale);
    blocks[0][32]=first;blocks[1][32]=first;blocks[2][32]=empty;blocks[3][32]=stale;blocks[4][32]=0; // 동일/빈 소유/해제/NULL을 구분한다.
    local.DebugBurst()=0x87000000U; // 현재 DWORD에 고유 입력을 설정한다.
    local.JoinTestBattleCommand()=0x87000001U; // 현재 DWORD에 고유 입력을 설정한다.
    local.ViewMetaCommand()=0x87000002U; // 현재 DWORD에 고유 입력을 설정한다.
    local.InvalidTerritory()=std::bit_cast<std::int32_t>(0x87000003U); // signed 원시 비트를 설정한다.
    local.FirstMenuPending()=0x87000004U; // 현재 DWORD에 고유 입력을 설정한다.
    local.UserUpdated()=0x87000005U; // 현재 DWORD에 고유 입력을 설정한다.
    local.TellTips()=0x87000006U; // 현재 DWORD에 고유 입력을 설정한다.
    local.TipNumber()=0x87000007U; // 현재 DWORD에 고유 입력을 설정한다.
    local.IntroAvailable()=0x87000008U; // 현재 DWORD에 고유 입력을 설정한다.
    local.AutoDemo()=0x87000009U; // 현재 DWORD에 고유 입력을 설정한다.
    local.ZonePending()=0x8700000aU; // 현재 DWORD에 고유 입력을 설정한다.
    local.SourceType()=0x8700000bU; // 현재 DWORD에 고유 입력을 설정한다.
    local.Begin()=0x8700000cU; // 현재 DWORD에 고유 입력을 설정한다.
    local.CentralCreated()=0x8700000dU; // 현재 DWORD에 고유 입력을 설정한다.
    local.LoginProgressSerial()=0x8700000eU; // 현재 DWORD에 고유 입력을 설정한다.
    local.RestoreOwner()=0x8700000fU; // 현재 DWORD에 고유 입력을 설정한다.
    local.RestoreSubscriber()=0x87000010U; // 현재 DWORD에 고유 입력을 설정한다.
    local.NoRestartSerial()=0x87000011U; // 현재 DWORD에 고유 입력을 설정한다.
    local.ScriptBreak()=0x87000012U; // 현재 DWORD에 고유 입력을 설정한다.
    local.AbortPending()=0x87000013U; // 현재 DWORD에 고유 입력을 설정한다.
    local.StateAuxCC()=0x87000014U; // 현재 DWORD에 고유 입력을 설정한다.
    local.MetadataMode()=0x87000015U; // 현재 DWORD에 고유 입력을 설정한다.
    local.MetaConnected()=0x87000016U; // 현재 DWORD에 고유 입력을 설정한다.
    local.ConnectionNotified()=0x87000017U; // 현재 DWORD에 고유 입력을 설정한다.
    local.CachedPeerIndex()=0x87000018U; // 현재 DWORD에 고유 입력을 설정한다.
    local.CachedPeerValue()=0x87000019U; // 현재 DWORD에 고유 입력을 설정한다.
    local.CachedPeerFieldA4()=0x8700001aU; // 현재 DWORD에 고유 입력을 설정한다.
    local.CachedPeerFieldA8()=0x8700001bU; // 현재 DWORD에 고유 입력을 설정한다.
    local.HudModeCommand()=0x8700001cU; // 현재 DWORD에 고유 입력을 설정한다.
    local.AddIslandCommand()=0x8700001dU; // 현재 DWORD에 고유 입력을 설정한다.
    local.ClockSynchronization().connection=0x8700001eU; // 현재 DWORD에 고유 입력을 설정한다.
    local.ClockSynchronization().replyMode=0x8700001fU; // 현재 DWORD에 고유 입력을 설정한다.
    local.GameTicks()=0x87000020U; // 현재 DWORD에 고유 입력을 설정한다.
    local.CdPresent()=0x87000021U; // 현재 DWORD에 고유 입력을 설정한다.
    local.MetaRefresh()=0x87000022U; // 현재 DWORD에 고유 입력을 설정한다.
    local.MetaRebuild()=0x87000023U; // 현재 DWORD에 고유 입력을 설정한다.
    local.MetaCdPresent()=0x87000024U; // 현재 DWORD에 고유 입력을 설정한다.
    local.MetaPending()=0x87000025U; // 현재 DWORD에 고유 입력을 설정한다.
    local.LocalServerToken()=0x87000026U; // 현재 DWORD에 고유 입력을 설정한다.
    local.BattleTerritory()=0x87000027U; // 현재 DWORD에 고유 입력을 설정한다.
    local.MetaZones().firstReset=0x87000028U; // 현재 DWORD에 고유 입력을 설정한다.
    local.SavedGame()=true;local.Simulconnect()=true;
    local.ActivityEnd()=1.25;local.CaptureEnd()=-2.5;local.ConnectEnd()=3.75;local.LoginEnd()=-4.125;local.ReconnectSaveEnd()=5.5;local.LocalServerSearchEnd()=6.25;local.LocalServerRetryEnd()=-7.75;
    auto& monitor=local.MonitorTime();monitor.initialized=0x87654321U;monitor.deadline=-0.0;monitor.monitor=-12;monitor.alert=34;
    auto ambient=local.AmbientSound();ambient.kind=-56;ambient.forced=78;
    auto& clock=local.ClockSamples();clock.latencyMilliseconds=0x80000001U;clock.sent=0x80000002U;clock.received=0x80000003U;clock.next=12.25;
    for(std::size_t i=0;i<clock.samples.size();++i) for(std::size_t j=0;j<clock.samples[i].size();++j) clock.samples[i][j]=static_cast<std::uint8_t>(i*13+j*7); // 70개 표본의 전체 물리를 채운다.
    local.ZoneWords()={0x12345678U,0xabcdef01U};for(std::size_t i=0;i<local.PlayerNoMakeWarnings().size();++i) local.PlayerNoMakeWarnings()[i]=0xf0000000U+static_cast<std::uint32_t>(i); // 경고 표의 첫/끝까지 채운다.
    for(std::size_t i=0;i<local.PreviousHandle().size();++i) local.PreviousHandle()[i]=static_cast<std::uint8_t>(i*3); // 이름 버퍼 전체와 NUL을 보존한다.
    for(std::size_t i=0;i<local.TestBattleAddress().size();++i) local.TestBattleAddress()[i]=static_cast<std::uint8_t>(i*5); // 별도 주소 버퍼다.
    auto meta=local.MetaZones();for(std::size_t i=0;i<meta.records.size();++i) meta.records[i]=static_cast<std::uint8_t>(i*11); // 메타 물리를 그대로 채운다.
    for(std::size_t i=0;i<activity.Frames().size();++i) {activity.Frames()[i]=0x90000000U+static_cast<std::uint32_t>(i);activity.WallSeconds()[i]=0xa0000000U+static_cast<std::uint32_t>(i);} // 활동 표의 두 별도 물리다.
    activity.ActiveStamp()=0xb0000001U;activity.ActiveZoneWord()=0xb0000002U;activity.AutoRestart()=0xb0000003U;activity.HeartbeatEnd()=-0.0;
    random.GameMode()=0xc0000001U;random.FortCoreSeed()=0xc0000002U;random.SubscriberIdInitialized()=0xc0000003U;
    std::cout << netstorm::observation::DumpObservedLocalState(local,activity,random);
}
