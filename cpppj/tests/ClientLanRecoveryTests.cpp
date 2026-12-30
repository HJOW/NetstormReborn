// 실제 Client/Native writer로 복구 검증이 전역 반영보다 먼저 수행되는지 검사한다.
#include "SavedStateWriteFixture.h"
#include "client/ClientLanRecovery.h"
#include "client/ClientLocalStateGlobals.h"
#include "client/ClientPlayerRecords.h"
#include "client/ClientTimeSource.h"
#include "client/ClientRandomGlobals.h"
#include "client/ClientCoreDataGlobals.h" // 안내 조회의 실제 메타데이터 장부 보존을 관측한다.
#include "client/SavedStateFiles.h"
#include "client/ResetAllSettings.h"

namespace { // 창/소켓 없이 실제 검증기와 새 사용자 파일만 사용하는 경계다.
// 명시 빈 MOD 전투에도 두 참가자의 원래 광고 포트를 보존한다.
client::LanRecoveryCapsule ReaderEmpty(std::uint32_t id=77){
    const std::array<std::pair<std::uint32_t,std::uint32_t>,2> routes{{{0x610001,16799},{0x610002,16801}}};
    client::LanRecoveryCapsule cap;cap.routes=std::make_shared<const client::LanBattleRoutes>(routes);cap.frozen=client::modding::FreezeModLanSnapshot({},{});cap.battleId=id;return cap;
}
// 실제 배포 Acorn/API/수학과 공통 TCP 예제를 비실행 검증해 고정한다.
client::LanRecoveryCapsule ReaderMod(const client::modding::ClientModSources& sources){
    auto cap=ReaderEmpty();const auto root=std::filesystem::path(__FILE__).parent_path().parent_path().parent_path();
    std::ifstream file(root/"shared/modding/lan-v1/examples/tcp-probe.nsmod.json",std::ios::binary);if(!file)throw std::runtime_error("Missing reader probe");
    const std::string text{std::istreambuf_iterator<char>(file),std::istreambuf_iterator<char>()};platform::modding::ModPackageValidator validator(sources.validation);auto package=validator.Validate(text);CHECK(package.succeeded);
    cap.frozen=client::modding::FreezeModLanSnapshot({std::move(package)},sources.runtime);return cap;
}
// Native의 실제65회 쓰기를 통해 metadata와976BYTE를 함께 만든다.
void ReaderWrite(ObservationFixture& fixture,std::optional<client::LanRecoveryCapsule> cap={}){
    ObservationPut(fixture.players,180+0x50,0x49U);const auto store=std::make_shared<client::LanRecoveryStore>(fixture.user.SavedStateFile());const auto session=store->NewSession([cap]{return cap;});
    auto hooks=session->Hooks(*fixture.instance);hooks.diagnose=[]{};hooks.wallSeconds=[] {return 123456.0;};hooks.localSp=[] {return 1234.75F;};fixture.Run(hooks);CHECK(store->Read().kind!=client::LanRecoveryReadKind::Blocked);
}
// 정상 reader가 요구하는 실제 Player 할당과 실패 시 보존할 복원 전역을 준비한다.
void ReaderTarget(ObservationFixture& fixture){fixture.instance->PlayerRecords()->Initialize([](auto,auto){});fixture.instance->LocalStateGlobals()->RestoreOwner()=7;fixture.instance->LocalStateGlobals()->RestoreSubscriber()=0x98765432;}
// 잘못된 전투는 파일명 고리/Player/복원 전역을 건드리지 않아야 한다.
std::vector<std::uint8_t> ReaderState(ObservationFixture& fixture){
    const auto players=fixture.instance->PlayerRecords()->Records();std::vector<std::uint8_t> result(players.begin(),players.end());const auto local=fixture.instance->LocalStateGlobals();
    for(const auto value:{local->RestoreOwner(),local->RestoreSubscriber(),fixture.instance->StaticStrings()->FileNames().Index()})for(unsigned byte=0;byte<4;++byte)result.push_back(static_cast<std::uint8_t>(value>>(byte*8))); // 실제 판정 대상 DWORD를 값 사본에 함께 넣는다.
    return result;
}
// 예외가 나도 프로세스 전역 검사 시계를 다음 검사에 넘기지 않는다.
struct ReaderFixedTime {ReaderFixedTime(){client::EnableFixedClientTime({16});}~ReaderFixedTime(){client::DisableFixedClientTimeForTests();}};
} // namespace

// 빈 MOD는 신뢰 자산 없이 복구하고 반복 진단/오류 조회는 파일이나 RNG를 바꾸지 않는다.
TEST_CASE(ClientLanRecovery_EmptyVerifiedBeforeNativeAndDiagnosticsArePure){
    ObservationFixture fixture;const auto cap=ReaderEmpty();ReaderWrite(fixture,cap);ReaderTarget(fixture);unsigned loaded=0;client::ClientLanRecovery broker(*fixture.instance,[&]()->client::modding::ClientModSources{++loaded;throw std::runtime_error("Unexpected trusted load");});
    const auto native=ObservationImage(fixture.user.SavedStateFile()),record=ObservationImage(client::LanRecoveryStore::MetadataPaths(fixture.user.SavedStateFile())[0]);const auto random=fixture.instance->RandomGlobals()->Game().State();
    CHECK(broker.ReadSaved({},77,cap.routes)==123456&&!broker.Rejected()&&broker.Prepared()&&loaded==0);CHECK(fixture.instance->LocalStateGlobals()->RestoreOwner()==2&&fixture.instance->LocalStateGlobals()->RestoreSubscriber()==0x610002);
    if(broker.Prepared())CHECK(broker.Prepared()->routes->Find(0x610002)==16801&&broker.Prepared()->frozen->packages.empty());
    const auto state=ReaderState(fixture);const auto diagnostic=broker.Diagnostics().Dump();for(unsigned i=0;i<4;++i){CHECK(broker.Diagnostics().Dump()==diagnostic&&!broker.TakeFailure());} // 보고의 반복은 reader를 다시 호출하지 않는다.
    CHECK(ReaderState(fixture)==state&&fixture.instance->RandomGlobals()->Game().State()==random&&ObservationImage(fixture.user.SavedStateFile())==native&&ObservationImage(client::LanRecoveryStore::MetadataPaths(fixture.user.SavedStateFile())[0])==record&&loaded==0);
}

// 안내용 broker도 같은 검증을 거치되 Legacy/일반/빈 LAN의 게임 상태를 반영하지 않는다.
TEST_CASE(ClientLanRecovery_InspectPreservesFortUntilExplicitReconnect){
    for(unsigned kind=0;kind<3;++kind){ // 세 저장 분류에서 안내 이후 실제 적용을 연속 검증한다.
        ObservationFixture fixture;ReaderWrite(fixture,kind==2 ? std::optional{ReaderEmpty()}:std::nullopt);ReaderTarget(fixture);
        if(kind==0)client::LanRecoveryStore::RemoveMetadata(fixture.user.SavedStateFile());
        auto& broker=fixture.instance->LanRecovery();auto before=ReaderState(fixture);before.resize(before.size()-4); // I/O 파일명 고리 외 게임 출력은 모두 비교한다.
        const auto metadata=fixture.instance->CoreDataGlobals()->Records();const std::vector<std::uint8_t> oldMetadata(metadata.begin(),metadata.end());const auto native=ObservationImage(fixture.user.SavedStateFile());
        CHECK(broker.InspectSaved()==123456 && !broker.Rejected());auto inspected=ReaderState(fixture);inspected.resize(inspected.size()-4);
        CHECK(inspected==before && std::equal(oldMetadata.begin(),oldMetadata.end(),metadata.begin()) && ObservationImage(fixture.user.SavedStateFile())==native);
        CHECK(broker.ReadSaved()==123456 && fixture.instance->LocalStateGlobals()->RestoreOwner()==2 && fixture.instance->LocalStateGlobals()->RestoreSubscriber()==0x610002);
    }
}

// 빈 MOD 사이의 ID/포트 변경과 빈 전투에서 활성 전투로의 오복구를 Native 반영 전에 막는다.
TEST_CASE(ClientLanRecovery_EmptyCurrentBattleRejectsOtherCheckpoint){
    // 모드 구성, 경로 ID, 저장 번호가 다른 세 경우에 빈 전투의 checkpoint 복구가 거부되는지 확인한다.
    const auto sources=client::modding::LoadClientModSources();for(unsigned kind=0;kind<3;++kind){
        ObservationFixture fixture;auto cap=kind==2?ReaderMod(sources):ReaderEmpty();ReaderWrite(fixture,cap);ReaderTarget(fixture);const auto before=ReaderState(fixture);client::ClientLanRecovery broker(*fixture.instance,[&]{return sources;});
        auto routes=cap.routes;if(kind==1){const std::array<std::pair<std::uint32_t,std::uint32_t>,2> changed{{{0x610001,16799},{0x610002,16803}}};routes=std::make_shared<const client::LanBattleRoutes>(changed);}
        CHECK(broker.ReadSaved({},kind==0?88:77,routes)==0&&broker.Rejected()&&!broker.Prepared()&&ReaderState(fixture)==before);CHECK(broker.TakeFailure()&&!broker.TakeFailure());
    }
}

// 복구는 저장된 정규 원문/seed를 사용하며 같은 실행에서 추가된 로컬 오류를 해제하지 않는다.
TEST_CASE(ClientLanRecovery_ModSnapshotFaultMergeAndCurrentContextCheck){
    ObservationFixture fixture;const auto sources=client::modding::LoadClientModSources();const auto cap=ReaderMod(sources);ReaderWrite(fixture,cap);ReaderTarget(fixture);unsigned loaded=0;client::ClientLanRecovery broker(*fixture.instance,[&]{++loaded;return sources;});
    auto current=std::make_shared<client::modding::ModLanBattle>(cap.frozen,77,false,0);const auto& package=cap.frozen->packages.front();current->MarkFault("lan.tcp-probe",package.normalized);
    CHECK(broker.ReadSaved(current,77,cap.routes)==123456&&!broker.Rejected()&&loaded==1&&broker.Prepared());if(broker.Prepared())CHECK(broker.Prepared()->seed==0&&broker.Prepared()->faultedIds.contains("lan.tcp-probe")&&broker.Prepared()->frozen->config.sha256==cap.frozen->config.sha256);
    const auto before=ReaderState(fixture);auto wrong=std::make_shared<client::modding::ModLanBattle>(cap.frozen,77,false,1);CHECK(broker.ReadSaved(wrong,77,cap.routes)==0&&broker.Rejected()&&ReaderState(fixture)==before&&!broker.Prepared());
}

// 강제 꺼짐과 고정 시각은 신뢰 자산/guest 검증/Native 출력보다 먼저 활성 복구를 차단한다.
TEST_CASE(ClientLanRecovery_ForcedOffAndFixedTimeRejectBeforeTrustedLoad){
    // 강제 꺼짐과 고정 시각 두 경우에 신뢰 자산을 읽기 전에 복구가 거부되는지 확인한다.
    const auto sources=client::modding::LoadClientModSources();for(unsigned kind=0;kind<2;++kind){
        ObservationFixture fixture;ReaderWrite(fixture,ReaderMod(sources));if(!kind){fixture.instance.reset();client::ClientOptions options;options.gameDirectory=fixture.user.Root()/"install";options.noAudio=true;options.userData=fixture.user;options.forceModsOff=true;fixture.instance=std::make_unique<client::Client>(std::move(options));}
        ReaderTarget(fixture);const auto before=ReaderState(fixture);unsigned loaded=0;client::ClientLanRecovery broker(*fixture.instance,[&]{++loaded;return sources;});std::unique_ptr<ReaderFixedTime> fixed;if(kind)fixed=std::make_unique<ReaderFixedTime>();
        CHECK(broker.ReadSaved()==0&&broker.Rejected()&&loaded==0&&ReaderState(fixture)==before&&!broker.Prepared());
    }
}

// 손상 기록은 기존 Native 파일이 정상이더라도 검증 실패로 남고 원래 reader로 우회하지 않는다.
TEST_CASE(ClientLanRecovery_CorruptRecordBlocksNativeAndNoMetadataCannotRecoverCurrentBattle){
    ObservationFixture fixture;const auto cap=ReaderEmpty();ReaderWrite(fixture,cap);ReaderTarget(fixture);client::ClientLanRecovery broker(*fixture.instance);const auto before=ReaderState(fixture);const auto path=client::LanRecoveryStore::MetadataPaths(fixture.user.SavedStateFile())[0];
    {std::ofstream corrupt(path,std::ios::binary|std::ios::trunc);corrupt<<"pending-or-corrupt";}
    CHECK(broker.InspectSaved()==0&&broker.Rejected()&&ReaderState(fixture)==before); // 조회도 실패한 검증을 Legacy 성공으로 바꾸지 않는다.
    CHECK(broker.ReadSaved()==0&&broker.Rejected()&&ReaderState(fixture)==before);client::LanRecoveryStore::RemoveMetadata(fixture.user.SavedStateFile());
    CHECK(broker.ReadSaved({},77,cap.routes)==0&&broker.Rejected()&&ReaderState(fixture)==before);CHECK(broker.ReadSaved()==123456&&!broker.Rejected()&&!broker.Prepared()); // 명시 전투 문맥 없는 옛 Native 저장은 기존 동작을 유지한다.
}

// 종료 뒤 늦은 writer와 새 Session 요청은 기존 저장본을 덮지 않는다.
TEST_CASE(ClientLanRecovery_DisposeRetiresNativeLeaseAndLocalizesFailure){
    ObservationFixture fixture;auto& broker=fixture.instance->LanRecovery();auto lease=broker.NewSession();auto hooks=lease->Hooks(*fixture.instance);hooks.diagnose=[]{};hooks.wallSeconds=[] {return 123456.0;};hooks.localSp=[] {return 1234.75F;};fixture.Run(hooks);const auto native=ObservationImage(fixture.user.SavedStateFile());
    fixture.instance->DisposeLanRecovery();fixture.Run(hooks);bool rejected=false;try{static_cast<void>(broker.NewSession());}catch(const std::logic_error&){rejected=true;}CHECK(rejected&&ObservationImage(fixture.user.SavedStateFile())==native&&broker.ReadSaved()==0&&broker.Rejected());
    CHECK(client::LanRecoveryFailureBody(7).starts_with("저장된")&&client::LanRecoveryFailureBody(5).starts_with("保存された")&&client::LanRecoveryFailureBody(0).starts_with("This battle"));
}

// 실제 Native 삭제는 metadata 거래와 함께 동작하고 닫힌 lease는 파일을 되살리지 않는다.
TEST_CASE(ClientLanRecovery_DeleteAndResetRemoveMetadataWithoutResurrection){
    // 저장 파일 삭제와 전체 초기화 두 경우에 복구 메타데이터가 지워지고 되살아나지 않는지 확인한다.
    for(unsigned reset=0;reset<2;++reset){ObservationFixture fixture;auto& broker=fixture.instance->LanRecovery();auto lease=broker.NewSession();lease->SetCapture([]{return ReaderEmpty();});auto hooks=lease->Hooks(*fixture.instance);hooks.diagnose=[]{};hooks.wallSeconds=[] {return 123456.0;};hooks.localSp=[] {return 1234.75F;};fixture.Run(hooks);lease->Retire();
        if(reset){fixture.instance->DisposeLanRecovery();client::ResetAllUserSettings(fixture.user);}else CHECK(client::DeleteSavedStateFile(fixture.instance->GameDirectory(),fixture.instance->StaticStrings()->FileNames(),fixture.instance->UserSavedStateFile())==0);
        fixture.Run(hooks);CHECK(!std::filesystem::exists(fixture.user.SavedStateFile()));for(const auto& path:client::LanRecoveryStore::MetadataPaths(fixture.user.SavedStateFile()))CHECK(!std::filesystem::exists(path)); // 닫힌 이전 World는 Native/메타데이터 어느 쪽도 재생성하지 않는다.
    }
}
