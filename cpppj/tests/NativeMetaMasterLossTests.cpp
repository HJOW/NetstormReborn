// 메타 링의 master 삭제와 다음 참가자 갱신 사이를 실제 상태 본체로 검사한다.
#include "TestSupport.h"
#include "client/ClientChallengeGlobals.h"
#include "client/NativeMetaConnectedState.h"
#include <algorithm>
#include <array>
#include <string>
#include <vector>

namespace { // 창과 소켓 없이 현재 CS 기록과 선택된 장치 효과만 구성한다.
using namespace netstorm;
// 원문 비정렬 DWORD의 네 바이트만 검사 입력으로 쓴다.
void PutMasterField(std::span<std::uint8_t> bytes,std::size_t at,std::uint32_t value) {
    for (std::size_t byte=0;byte<4;++byte) bytes[at+byte]=static_cast<std::uint8_t>(value>>(8*byte)); // 인접 필드는 보존한다.
}
struct MasterLossScene { // 같은 상태·CS·캐시를 여러33 호출 사이에 유지한다.
    client::ClientChallengeGlobals challenge; // 실제21328BYTE 소유자다.
    std::array<o::LocalMissionStateBlock,5> blocks{}; // 원문 다섯 상태 블록이다.
    o::PlayerWorldState player; // 현재 참가자 번호와 알려짐 값이다.
    std::uint32_t zone{1},metadata{1},connected{1},notified{1}; // 서로 다른 현재 전역이다.
    std::array<std::uint32_t,4> cache{1,0,7,1}; // 이전 master1·전투7·자기좌석1이다.
    std::uint32_t port{19120}; // 실제 connect 장치에 전달할 게임 포트다.
    client::NativeMetaConnectedHooks hooks; // 상태가 선택한 효과를 관측한다.
    std::vector<std::uint32_t> closed; // 닫은 기존 연결 번호의 순서다.
    std::size_t connects{},pendingCloses{},masterNotices{},logins{}; // 연결/반납/자기master/로그인의 호출 수다.
    bool rootOpen{true}; // 서버 연결 상실의 선행 분기를 선택한다.
    std::string progress; // 연결 상실 때 실제 안내 문구다.
    MasterLossScene() { // 생성은 월드/서버를 만들지 않고 실제 CS 입력만 준비한다.
        CHECK(challenge.Prepare({}));blocks[3][0]=33;player.playerKnown=1;player.battleOwner=2;
        PutMasterField(challenge.Participant(2),0xa4,7);PutMasterField(challenge.Participant(2),0xa8,1);PutMasterField(challenge.Participant(2),0x64,1);
        PutMasterField(challenge.Battle(7),0x38,1);PutMasterField(challenge.Battle(7),0x3c,2);
        const std::string address="tcp,127.0.0.1,cn";auto target=challenge.Participant(1).subspan(0x1a0);std::copy(address.begin(),address.end(),target.begin());target[address.size()]=0;
        hooks.open=[this](auto id) { return id==11 ? rootOpen:true; };
        hooks.status=[](auto id) { CHECK(id==9);return 1; };
        hooks.closePending=[this] { ++pendingCloses; };hooks.closeConnection=[this](auto id) { closed.push_back(id); };
        hooks.connect=[this](auto id,auto text,auto value) { CHECK(id==9 && value==port && text.starts_with("tcp,127.0.0.1,cn"));++connects; };
        hooks.notifyMaster=[this] { ++masterNotices; };hooks.sendLogin=[this] { ++logins; };
        hooks.translate=[](auto text) { return std::string(text); };hooks.progress=[this](auto text) { progress=text; };
    }
    void Run() { // 현재 기록을 그대로33에 전달하며 공통 상태 확정은 흉내 내지 않는다.
        const auto result=client::InstallNativeMetaConnectedState(33,{{blocks[0],blocks[1],blocks[2],blocks[3],blocks[4]},challenge,player,zone,metadata,connected,notified,{cache[0],cache[1],cache[2],cache[3]},port},hooks);
        CHECK(result==o::LocalMissionParentResult::Commit);
    }
};
}

TEST_CASE(NativeMetaMasterLoss_WaitsWithoutInvalidParticipantRead) { // master 삭제 뒤 아직 자기 전투가 남은 경계를 검사한다.
    MasterLossScene scene;CHECK(client::FindMetaBattleMaster(scene.challenge,2)==-1);scene.Run();
    CHECK(scene.connects==0 && scene.logins==0 && scene.masterNotices==0 && scene.notified==0);
    CHECK(scene.cache[0]==0xffffffffU && scene.cache[1]==0xffffffffU && scene.cache[2]==7 && scene.cache[3]==1);
    CHECK(scene.closed.size()==9 && scene.closed.front()==1 && scene.closed.back()==9 && scene.pendingCloses==1 && scene.blocks[4][0]==33);
    scene.Run();CHECK(scene.closed.size()==9 && scene.connects==0); // 같은 미확정 master를 매번 다시 접속하지 않는다.
}
TEST_CASE(NativeMetaMasterLoss_ReplacementMasterResumesNormalLogin) { // master 갱신을 기다린 뒤 실제 연결·자기master 전환을 보존한다.
    MasterLossScene scene;scene.Run();PutMasterField(scene.challenge.Participant(1),0x64,5);scene.Run();
    CHECK(scene.connects==1 && scene.logins==1 && scene.notified==1 && scene.cache[0]==1);
    PutMasterField(scene.challenge.Participant(1),0x64,1);scene.Run();CHECK(scene.connects==1 && scene.notified==0);
    PutMasterField(scene.challenge.Participant(2),0x64,5);scene.Run();CHECK(scene.connects==1 && scene.masterNotices==1 && scene.cache[0]==2);
}
TEST_CASE(NativeMetaMasterLoss_ClosedServerReturnsBeforeParticipantRead) { // 서버 상실은 잘못된 자기 번호를 읽기 전에 기존3 복귀를 예약한다.
    MasterLossScene scene;scene.rootOpen=false;scene.player.battleOwner=0xffffffffU;scene.Run();
    CHECK(scene.blocks[4][0]==3 && scene.connects==0 && scene.closed.empty() && scene.progress=="Challenge Server connection lost.");
}
