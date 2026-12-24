// 실제 27h 전역 진입에서 비서버 자연 반환이 Session/패킷 읽기보다 앞서는지 확인한다.
#include "TestSupport.h"
#include "client/NativeLoginPacketReceivers.h"
#include "client/ClientMain.h"
#include "client/ClientGameplayGlobals.h"
#include "client/ClientConnectionGlobals.h"
#include "client/ClientPacketSources.h"
#include "client/EditorLocalTransport.h"
#include <array>
#include <bit>
#include <stdexcept>

namespace { // 창/게임 자료/OS 소켓 없이 같은 Client 전역과 연결표를 사용한다.
using namespace netstorm;
// 빈 Client는 실제 Session·표면·Login을 설치하지 않는다. 생성/소멸은 파일을 쓰지 않는다.
client::ClientOptions EmptyClientOptions() { client::ClientOptions options;options.gameDirectory=".";return options; }
struct PreludeScene { // 실제 Client Source/내부 전송을 사용하고 가짜 노드의 소유권을 생략하지 않는다.
    client::Client app{EmptyClientOptions()}; // Session/표면은 없는 장기 Client 전역이다.
    std::array<std::uint8_t,1620> players{};unsigned destroyed{},released{}; // 내부 전송이 빌리는 Player 물리와 실제 수명 효과다.
    std::shared_ptr<client::EditorLocalTransport> wire; // 고정 양끝과 listener의 실제 owner다.
    PreludeScene() { // 게임/OS 소켓 없이 현재 표에 client9와 pending-1을 만든다.
        app.GameplayGlobals()->Server()=false; // 최초 Client의 서버 기본값과 구별되는 재현 당시 메타 권한이다.
        o::PacketDispatchHooks hooks;hooks.now=[] { return 100U; };hooks.record=[](auto&,auto,auto) {};hooks.terminate=[](auto& node) { node.flags|=0x40U; };
        hooks.close=[this](auto&) { ++destroyed; };hooks.release=[this](auto&) { ++released; };
        wire=std::make_shared<client::EditorLocalTransport>(players,app.GameplayGlobals()->Server(),std::move(hooks),app.ConnectionGlobals());app.ConnectionGlobals()->PacketSources()->Publish(wire);wire->Open(6800);wire->Poll();
    }
    ~PreludeScene() { wire->CloseOwnedConnections(); } // Client/시계 반납 전에 실제 Source의 연결과 listener를 모두 닫는다.
};
}
TEST_CASE(NativeLoginPrelude_MetaWithoutSessionClosesAssignedPeerBeforePacketRead) { // 재현된 sender8과 빈/NULL 입력도 비서버 첫 분기에서 끝나야 한다.
    PreludeScene scene;scene.app.GameplayGlobals()->Server()=true;scene.wire->AssignConnection(-1,8);scene.app.GameplayGlobals()->Server()=false;const auto registry=scene.app.ConnectionGlobals();
    client::ReceiveNativeLoginRequest(scene.app,8,nullptr,{});
    CHECK(registry->Cleanup().transceivers[8]==0);CHECK(scene.destroyed==1 && scene.released==1);CHECK(!scene.app.SurfaceStorageIfInitialized());
}
TEST_CASE(NativeLoginPrelude_NonServerEmptyAndPendingConnectionsDoNotRequireLogin) { // 정상 빈 칸과 실제 음수 pending도 원래 sender를 바꾸지 않고 반납한다.
    PreludeScene scene;const auto registry=scene.app.ConnectionGlobals();CHECK(registry->Cleanup().pendingCount==1);client::ReceiveNativeLoginRequest(scene.app,8,nullptr,{});
    client::ReceiveNativeLoginRequest(scene.app,0xffffffffU,nullptr,{});
    CHECK(registry->Cleanup().pending[1]==0 && registry->Cleanup().pendingCount==0);CHECK(scene.destroyed==1 && scene.released==1);CHECK(!scene.app.SurfaceStorageIfInitialized());
}
TEST_CASE(NativeLoginPrelude_ServerStillRequiresActualCurrentRuntime) { // 수정이 서버 로그인을 무시하는 빈 성공으로 바뀌어서는 안 된다.
    client::Client app(EmptyClientOptions());app.GameplayGlobals()->Server()=true;bool rejected{};
    try { client::ReceiveNativeLoginRequest(app,8,nullptr,{}); }catch (const std::logic_error&) { rejected=true; }
    CHECK(rejected);CHECK(app.GameplayGlobals()->Server());
}
