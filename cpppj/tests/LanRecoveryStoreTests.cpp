// 실제 Native writer와 한글 사용자 경로/Win32 파일 실패로 복구 파일 거래를 검사한다.
#include "SavedStateWriteFixture.h"
#include "client/LanRecoveryStore.h"
#include "client/ClientModManager.h"
#include "client/ClientRandomGlobals.h"

// Native 삭제 실패는 완료 자료를 보존하며 성공 시 잠금 close 뒤에도 Native 오류 상태를 유지한다.
TEST_CASE(LanRecoveryStore_DeleteTransactionPreservesNativeResultAndErrors){
    ObservationFixture fixture;const auto store=std::make_shared<client::LanRecoveryStore>(fixture.user.SavedStateFile());const auto session=store->NewSession();auto hooks=session->Hooks(*fixture.instance);hooks.diagnose=[]{};hooks.wallSeconds=[] {return 123456.0;};hooks.localSp=[] {return 1234.75F;};fixture.Run(hooks);
    const auto paths=client::LanRecoveryStore::MetadataPaths(fixture.user.SavedStateFile());const auto record=ObservationImage(paths[0]);unsigned called=0;
    const auto failed=client::LanRecoveryStore::DeleteCheckpoint(fixture.user.SavedStateFile(),[&]{++called;static_cast<void>(::_set_doserrno(55));errno=EACCES;::SetLastError(66);return -1;});unsigned long dos=0;static_cast<void>(::_get_doserrno(&dos));
    CHECK(failed==-1&&called==1&&errno==EACCES&&dos==55&&::GetLastError()==66);CHECK(ObservationImage(paths[0])==record&&store->Read().kind==client::LanRecoveryReadKind::Ordinary);
    const auto removed=client::LanRecoveryStore::DeleteCheckpoint(fixture.user.SavedStateFile(),[&]{++called;CHECK(std::filesystem::remove(fixture.user.SavedStateFile()));static_cast<void>(::_set_doserrno(77));errno=ERANGE;::SetLastError(88);return 0;});static_cast<void>(::_get_doserrno(&dos));
    CHECK(removed==0&&called==2&&errno==ERANGE&&dos==77&&::GetLastError()==88);for(const auto& path:paths)CHECK(!std::filesystem::exists(path)); // 자기 잠금 파일도 반납됐고 이전 완료 자료가 다시 나타나지 않는다.
}

// 저장 중인 다른 거래의 잠금은 Native 삭제 callback 자체를 호출하기 전에 차단한다.
TEST_CASE(LanRecoveryStore_DeleteTransactionCannotEnterWhileLocked){
    ObservationFixture fixture;const auto paths=client::LanRecoveryStore::MetadataPaths(fixture.user.SavedStateFile());const auto lock=::CreateFileW(paths.back().c_str(),GENERIC_READ|GENERIC_WRITE,0,nullptr,CREATE_ALWAYS,FILE_ATTRIBUTE_NORMAL|FILE_FLAG_DELETE_ON_CLOSE,nullptr);CHECK(lock!=INVALID_HANDLE_VALUE);unsigned called=0;bool rejected=false;
    try{static_cast<void>(client::LanRecoveryStore::DeleteCheckpoint(fixture.user.SavedStateFile(),[&]{++called;return 0;}));}catch(const std::exception&){rejected=true;}CHECK(rejected&&called==0);if(lock!=INVALID_HANDLE_VALUE)::CloseHandle(lock);
}

namespace { // 모든 파일은 이 실행에서 새로 만든 fixture 루트에만 둔다.
// Store가 공급한 실제 observer/guard에 기존 Native 진단/시각 fixture만 추가한다.
o::SavedStateWriteHooks RecoveryHooks(ObservationFixture& fixture,const std::shared_ptr<client::LanRecoverySession>& session,client::SavedStateWriteIoHooks io={}){auto hooks=session->Hooks(*fixture.instance,std::move(io));hooks.diagnose=[] {};hooks.wallSeconds=[] {return 123456.0;};hooks.localSp=[] {return 1234.75F;};return hooks;}
// 기본 두 참가자의 불변 포트와 명시 빈 MOD를 가진 실제 전투다.
client::LanRecoveryCapsule EmptyRecovery(std::uint32_t battle=77){
    const std::array<std::pair<std::uint32_t,std::uint32_t>,2> routes{{{0x610001,16799},{0x610002,16801}}};client::LanRecoveryCapsule result;result.routes=std::make_shared<const client::LanBattleRoutes>(routes);result.frozen=client::modding::FreezeModLanSnapshot({},{});result.battleId=battle;return result;
}
// 실제 EXE 배포 위치 로더/Acorn을 사용하고 사용자 설치 목록은 읽지 않는다.
struct RecoveryMod {
    client::modding::ClientModSources sources=client::modding::LoadClientModSources(); // 현재 신뢰 배포 원문이다.
    std::shared_ptr<client::LanRecoveryCapsule> capsule=std::make_shared<client::LanRecoveryCapsule>(EmptyRecovery()); // callback은 같은 고정 전투 사본만 읽는다.
    RecoveryMod(){const auto root=std::filesystem::path(__FILE__).parent_path().parent_path().parent_path();std::ifstream file(root/"shared/modding/lan-v1/examples/tcp-probe.nsmod.json",std::ios::binary);if(!file)throw std::runtime_error("Missing recovery probe");const std::string text{std::istreambuf_iterator<char>(file),std::istreambuf_iterator<char>()};platform::modding::ModPackageValidator validator(sources.validation);auto package=validator.Validate(text);CHECK(package.succeeded);capsule->frozen=client::modding::FreezeModLanSnapshot({std::move(package)},sources.runtime);capsule->seed=0;} // seed0도 정상 최초 값이다.
};
// 손상 입력은 이미 이 검사에서 만든 명시 일반 파일만 덮는다.
void RecoveryWrite(const std::filesystem::path& path,std::span<const std::uint8_t> bytes){std::ofstream file(path,std::ios::binary|std::ios::trunc);if(!file)throw std::runtime_error("Cannot write recovery fixture");file.write(reinterpret_cast<const char*>(bytes.data()),static_cast<std::streamsize>(bytes.size()));if(!file)throw std::runtime_error("Partial recovery fixture write");}
// 실제 공유 위반은 생존하는 Win32 핸들로 만든다.
struct RecoveryReadLock {
    HANDLE value=INVALID_HANDLE_VALUE; // ReplaceFile에 필요한 DELETE 공유를 허용하지 않는다.
    ~RecoveryReadLock(){if(value!=INVALID_HANDLE_VALUE)::CloseHandle(value);} // 이 검사만 만든 핸들을 한 번 반납한다.
};
} // namespace

// 일반 저장도 이전 MOD 자료를 채택하지 않도록 명시 완료/976B digest를 남긴다.
TEST_CASE(LanRecoveryStore_ActualOrdinaryNativeAndEmptyLanCheckpoint){
    ObservationFixture fixture;const auto store=std::make_shared<client::LanRecoveryStore>(fixture.user.SavedStateFile());auto ordinary=store->NewSession();fixture.Run(RecoveryHooks(fixture,ordinary));const auto first=store->Read();CHECK(first.kind==client::LanRecoveryReadKind::Ordinary&&first.nativeImage==ObservationImage(fixture.user.SavedStateFile())&&first.nativeImage.size()==976&&first.capsule.empty());CHECK(ObservationImage(client::LanRecoveryStore::MetadataPaths(fixture.user.SavedStateFile())[0]).size()==104);
    const auto cap=EmptyRecovery();auto lan=store->NewSession([cap]{return cap;});const auto rng=fixture.instance->RandomGlobals()->Game().State();fixture.Run(RecoveryHooks(fixture,lan));const auto second=store->Read();CHECK(second.kind==client::LanRecoveryReadKind::LanEmpty&&second.nativeImage==first.nativeImage&&fixture.instance->RandomGlobals()->Game().State()==rng);const auto restored=client::DecodeLanRecoveryCapsule(second.capsule);CHECK(restored.battleId==77&&restored.routes->Find(0x610002)==16801&&restored.frozen->packages.empty());
    auto next=store->NewSession();fixture.Run(RecoveryHooks(fixture,next));CHECK(store->Read().kind==client::LanRecoveryReadKind::Ordinary); // 같은 Native bytes라도 명시 일반 저장으로 전환한다.
}

// 실제 활성 원문/seed0/오류 목록을 같은 Native checkpoint에 결합하고 설치를 되살리지 않는다.
TEST_CASE(LanRecoveryStore_ModCheckpointAndMonotoneFaultRefresh){
    ObservationFixture fixture;RecoveryMod mod;const auto store=std::make_shared<client::LanRecoveryStore>(fixture.user.SavedStateFile());const auto session=store->NewSession([cap=mod.capsule]{return *cap;});fixture.Run(RecoveryHooks(fixture,session));const auto initial=store->Read();CHECK(initial.kind==client::LanRecoveryReadKind::LanMods);const auto native=initial.nativeImage;
    mod.capsule->faultedIds.insert("lan.tcp-probe");CHECK(session->Refresh());const auto refreshed=store->Read();const auto restored=client::DecodeLanRecoveryCapsule(refreshed.capsule,mod.sources.validation,mod.sources.runtime);CHECK(refreshed.nativeImage==native&&restored.seed==0&&restored.faultedIds.contains("lan.tcp-probe")&&restored.frozen->packages.size()==1&&restored.frozen->config.sha256==mod.capsule->frozen->config.sha256);
    mod.capsule->faultedIds.clear();CHECK(!session->Refresh()&&!store->LastFailure().empty());CHECK(store->Read().capsule==refreshed.capsule); // 오류 중지를 늦은 callback으로 해제하지 않는다.
}

// 모든 callback은 guard 시점 사본을 쓰며 같은 Session의 전투 변경은 다음 쓰기 전에 막는다.
TEST_CASE(LanRecoveryStore_CapturesBeforeNativeAndRejectsMisboundNextContext){
    ObservationFixture fixture;auto cap=std::make_shared<client::LanRecoveryCapsule>(EmptyRecovery());const auto store=std::make_shared<client::LanRecoveryStore>(fixture.user.SavedStateFile());const auto session=store->NewSession([cap]{return *cap;});client::SavedStateWriteIoHooks io;io.close=[cap](auto file){const auto result=std::fclose(file);cap->battleId=88;return result;};fixture.Run(RecoveryHooks(fixture,session,std::move(io)));const auto old=store->Read();CHECK(client::DecodeLanRecoveryCapsule(old.capsule).battleId==77);const auto record=ObservationImage(client::LanRecoveryStore::MetadataPaths(fixture.user.SavedStateFile())[0]);fixture.Run(RecoveryHooks(fixture,session));CHECK(ObservationImage(client::LanRecoveryStore::MetadataPaths(fixture.user.SavedStateFile())[0])==record&&store->Read().capsule==old.capsule&&!store->LastFailure().empty());
}

// 같은 Store의 새 Native Session 뒤에 도착한 옛 writer는 공급자/디스크를 다시 호출하지 않는다.
TEST_CASE(LanRecoveryStore_NewSessionRetiresLateNativeWriter){
    ObservationFixture fixture;const auto store=std::make_shared<client::LanRecoveryStore>(fixture.user.SavedStateFile());std::size_t captures=0;const auto old=store->NewSession([&]{++captures;return EmptyRecovery(77);});const auto oldHooks=RecoveryHooks(fixture,old);fixture.Run(oldHooks);const auto current=store->NewSession([]{return EmptyRecovery(88);});fixture.Run(RecoveryHooks(fixture,current));const auto record=ObservationImage(client::LanRecoveryStore::MetadataPaths(fixture.user.SavedStateFile())[0]);fixture.Run(oldHooks);CHECK(captures==1&&ObservationImage(client::LanRecoveryStore::MetadataPaths(fixture.user.SavedStateFile())[0])==record&&client::DecodeLanRecoveryCapsule(store->Read().capsule).battleId==88&&store->LastFailure().empty());
}

// 실제975B 부분 Native 쓰기는 완료 관측을 못 받아 pending 상태를 남긴다.
TEST_CASE(LanRecoveryStore_PartialNativeRemainsBlocked){
    ObservationFixture fixture;const auto store=std::make_shared<client::LanRecoveryStore>(fixture.user.SavedStateFile());const auto session=store->NewSession();std::size_t calls=0;client::SavedStateWriteIoHooks io;io.write=[&](auto file,auto bytes,auto size,auto count){if(++calls==3){std::fwrite(bytes.data(),size-1,count,file);return std::size_t(0);}return std::fwrite(bytes.data(),size,count,file);};fixture.Run(RecoveryHooks(fixture,session,std::move(io)));CHECK(ObservationImage(fixture.user.SavedStateFile()).size()==975&&store->Read().kind==client::LanRecoveryReadKind::Blocked&&!store->LastFailure().empty());
}

// 실제 metadata 공유 위반은 guard를 거절하여 이미 있는 Native976B를 덮지 않는다.
TEST_CASE(LanRecoveryStore_PreflightReplaceFailurePreservesNative){
    ObservationFixture fixture;const auto store=std::make_shared<client::LanRecoveryStore>(fixture.user.SavedStateFile());const auto session=store->NewSession();fixture.Run(RecoveryHooks(fixture,session));const auto native=ObservationImage(fixture.user.SavedStateFile());RecoveryReadLock held;const auto record=client::LanRecoveryStore::MetadataPaths(fixture.user.SavedStateFile())[0];held.value=::CreateFileW(record.c_str(),GENERIC_READ,FILE_SHARE_READ,nullptr,OPEN_EXISTING,0,nullptr);CHECK(held.value!=INVALID_HANDLE_VALUE);std::size_t opened=0;client::SavedStateWriteIoHooks io;io.open=[&](const auto& path,auto)->FILE*{++opened;return ::_wfopen(path.c_str(),L"wb");};fixture.Run(RecoveryHooks(fixture,session,std::move(io)));CHECK(opened==0&&ObservationImage(fixture.user.SavedStateFile())==native&&!store->LastFailure().empty());CHECK(store->Read().kind==client::LanRecoveryReadKind::Blocked); // .next marker가 이전 기록의 잘못된 채택을 막는다.
}

// Native close 뒤의 실제 교체 실패도 완료처럼 보이지 않으며 다음 저장에서 정상 회복한다.
TEST_CASE(LanRecoveryStore_CompletionFailureKeepsArtifactsAndNextSaveRecovers){
    ObservationFixture fixture;const auto store=std::make_shared<client::LanRecoveryStore>(fixture.user.SavedStateFile());const auto session=store->NewSession([]{return EmptyRecovery();});RecoveryReadLock held;client::SavedStateWriteIoHooks io;io.close=[&](auto file){const auto result=std::fclose(file);const auto record=client::LanRecoveryStore::MetadataPaths(fixture.user.SavedStateFile())[0];held.value=::CreateFileW(record.c_str(),GENERIC_READ,FILE_SHARE_READ,nullptr,OPEN_EXISTING,0,nullptr);CHECK(held.value!=INVALID_HANDLE_VALUE);return result;};fixture.Run(RecoveryHooks(fixture,session,std::move(io)));CHECK(ObservationImage(fixture.user.SavedStateFile()).size()==976&&store->Read().kind==client::LanRecoveryReadKind::Blocked);::CloseHandle(held.value);held.value=INVALID_HANDLE_VALUE;fixture.Run(RecoveryHooks(fixture,session));CHECK(store->Read().kind==client::LanRecoveryReadKind::LanEmpty&&store->LastFailure().empty());
}

// Native 도중 반납해도 잠금을 종료까지 유지하고 옛 완료는 새 체크포인트로 게시하지 않는다.
TEST_CASE(LanRecoveryStore_RetiredDuringNativeDoesNotComplete){
    ObservationFixture fixture;const auto store=std::make_shared<client::LanRecoveryStore>(fixture.user.SavedStateFile());const auto session=store->NewSession();client::SavedStateWriteIoHooks io;io.write=[session](auto file,auto bytes,auto size,auto count){session->Retire();return std::fwrite(bytes.data(),size,count,file);};fixture.Run(RecoveryHooks(fixture,session,std::move(io)));CHECK(store->Read().kind==client::LanRecoveryReadKind::Blocked&&ObservationImage(fixture.user.SavedStateFile()).size()==976);const auto next=store->NewSession();fixture.Run(RecoveryHooks(fixture,next));CHECK(store->Read().kind==client::LanRecoveryReadKind::Ordinary);
}

// 반납/삭제 뒤 옛 Native callback은 metadata 파일을 다시 생성하지 않는다.
TEST_CASE(LanRecoveryStore_DisposeAndMetadataCleanupRejectLateCallbacks){
    ObservationFixture fixture;const auto store=std::make_shared<client::LanRecoveryStore>(fixture.user.SavedStateFile());const auto session=store->NewSession();const auto hooks=RecoveryHooks(fixture,session);fixture.Run(hooks);const auto native=ObservationImage(fixture.user.SavedStateFile());store->Dispose();client::LanRecoveryStore::RemoveMetadata(fixture.user.SavedStateFile());fixture.Run(hooks);CHECK(ObservationImage(fixture.user.SavedStateFile())==native&&!session->Refresh());for(const auto& path:client::LanRecoveryStore::MetadataPaths(fixture.user.SavedStateFile()))CHECK(!std::filesystem::exists(path)); // 명시 네 파일만 확인한다.
}

// 순수 생성/부재 읽기/등록/반납만으로 새 사용자 디렉터리를 만들지 않는다.
TEST_CASE(LanRecoveryStore_AbsentRegistrationAndDisposalHaveNoDiskEffects){
    const auto root=ObservationWork();const auto native=root/L"Saves"/L"!state.dat";const auto store=std::make_shared<client::LanRecoveryStore>(native);CHECK(store->Read().kind==client::LanRecoveryReadKind::Absent&&!std::filesystem::exists(root));const auto session=store->NewSession();session->Retire();store->Dispose();CHECK(!std::filesystem::exists(root));
}

// 기존 metadata가 전혀 없는 경우만 Legacy이며 손상/유실된 main+잔여물은 복구를 차단한다.
TEST_CASE(LanRecoveryStore_LegacyAndMissingMainArtifactsAreDistinct){
    ObservationFixture fixture;fixture.Run(fixture.Hooks());const auto store=std::make_shared<client::LanRecoveryStore>(fixture.user.SavedStateFile());CHECK(store->Read().kind==client::LanRecoveryReadKind::Legacy&&store->Read().capsule.empty());const auto session=store->NewSession();fixture.Run(RecoveryHooks(fixture,session));const auto paths=client::LanRecoveryStore::MetadataPaths(fixture.user.SavedStateFile());std::filesystem::copy_file(paths[0],paths[2]);std::filesystem::remove(paths[0]);CHECK(store->Read().kind==client::LanRecoveryReadKind::Blocked);client::LanRecoveryStore::RemoveMetadata(fixture.user.SavedStateFile());CHECK(store->Read().kind==client::LanRecoveryReadKind::Legacy);
}

// Native/digest와 기록 본문 변경은 일반/빈 MOD 복구로 대체하지 않는다.
TEST_CASE(LanRecoveryStore_CorruptedNativeAndRecordFailClosed){
    ObservationFixture fixture;const auto store=std::make_shared<client::LanRecoveryStore>(fixture.user.SavedStateFile());const auto session=store->NewSession();fixture.Run(RecoveryHooks(fixture,session));auto native=ObservationImage(fixture.user.SavedStateFile());native[264]^=1;RecoveryWrite(fixture.user.SavedStateFile(),native);CHECK(store->Read().kind==client::LanRecoveryReadKind::Blocked);fixture.Run(RecoveryHooks(fixture,session));const auto path=client::LanRecoveryStore::MetadataPaths(fixture.user.SavedStateFile())[0];auto record=ObservationImage(path);record[16]^=1;RecoveryWrite(path,record);CHECK(store->Read().kind==client::LanRecoveryReadKind::Blocked);
}

// 공급자 재진입/예외도 Native 파일 열기 전에 거절하고 mutex를 교착시키지 않는다.
TEST_CASE(LanRecoveryStore_CaptureCanRetireWithoutDeadlockingOrWriting){
    ObservationFixture fixture;const auto store=std::make_shared<client::LanRecoveryStore>(fixture.user.SavedStateFile());std::shared_ptr<client::LanRecoverySession> session;session=store->NewSession([&]()->std::optional<client::LanRecoveryCapsule>{session->Retire();return EmptyRecovery();});fixture.Run(RecoveryHooks(fixture,session));CHECK(!std::filesystem::exists(fixture.user.SavedStateFile()));for(const auto& path:client::LanRecoveryStore::MetadataPaths(fixture.user.SavedStateFile()))CHECK(!std::filesystem::exists(path)); // provider는 메모리 단계에서만 실행됐다.
}

// 별도 Hooks의 거절 완료는 진행 중인 원래 factory의 잠금을 반납하지 않는다.
TEST_CASE(LanRecoveryStore_RejectedOtherFactoryCannotReleaseNativeTransaction){
    ObservationFixture fixture;const auto store=std::make_shared<client::LanRecoveryStore>(fixture.user.SavedStateFile());const auto session=store->NewSession();const auto nested=RecoveryHooks(fixture,session);bool entered=false;client::SavedStateWriteIoHooks io;
    io.write=[&](auto file,auto bytes,auto size,auto count){if(!entered){entered=true;fixture.Run(nested);const auto path=client::LanRecoveryStore::MetadataPaths(fixture.user.SavedStateFile())[3];const auto probe=::CreateFileW(path.c_str(),GENERIC_READ|GENERIC_WRITE|DELETE,0,nullptr,OPEN_ALWAYS,FILE_ATTRIBUTE_TEMPORARY|FILE_FLAG_DELETE_ON_CLOSE,nullptr);CHECK(probe==INVALID_HANDLE_VALUE);if(probe!=INVALID_HANDLE_VALUE)::CloseHandle(probe);}return std::fwrite(bytes.data(),size,count,file);}; // 잠금이 사라지면 실제 새 핸들이 열려 회귀가 실패한다.
    fixture.Run(RecoveryHooks(fixture,session,std::move(io)));CHECK(entered&&store->Read().kind==client::LanRecoveryReadKind::Ordinary&&store->LastFailure().empty());
}

// Store의 마지막 owner가 Native 중 소멸해도 완료 callback이 자기 잠금을 닫는다.
TEST_CASE(LanRecoveryStore_ExpiredOwnerCompletionReleasesOwnLock){
    ObservationFixture fixture;auto store=std::make_shared<client::LanRecoveryStore>(fixture.user.SavedStateFile());const auto session=store->NewSession();client::SavedStateWriteIoHooks io;io.write=[&](auto file,auto bytes,auto size,auto count){store.reset();return std::fwrite(bytes.data(),size,count,file);};const auto hooks=RecoveryHooks(fixture,session,std::move(io));fixture.Run(hooks);CHECK(!store&&ObservationImage(fixture.user.SavedStateFile()).size()==976);
    const auto next=std::make_shared<client::LanRecoveryStore>(fixture.user.SavedStateFile());const auto read=next->Read();CHECK(read.kind==client::LanRecoveryReadKind::Blocked&&read.error.find("pending")!=std::string::npos);client::LanRecoveryStore::RemoveMetadata(fixture.user.SavedStateFile());for(const auto& path:client::LanRecoveryStore::MetadataPaths(fixture.user.SavedStateFile()))CHECK(!std::filesystem::exists(path)); // 옛 Hooks/Session이 살아 있어도 잠금은 이미 반납됐다.
}

// metadata 삭제는 원 거래 잠금보다 먼저 pending을 지우지 않는다.
TEST_CASE(LanRecoveryStore_RemoveMetadataCannotDeleteActivePending){
    ObservationFixture fixture;const auto store=std::make_shared<client::LanRecoveryStore>(fixture.user.SavedStateFile());const auto session=store->NewSession();bool attempted=false,blocked=false;client::SavedStateWriteIoHooks io;
    io.write=[&](auto file,auto bytes,auto size,auto count){if(!attempted){attempted=true;try{client::LanRecoveryStore::RemoveMetadata(fixture.user.SavedStateFile());}catch(const std::exception&){blocked=true;}CHECK(std::filesystem::exists(client::LanRecoveryStore::MetadataPaths(fixture.user.SavedStateFile())[0]));}return std::fwrite(bytes.data(),size,count,file);}; // Native가 쓰는 동안 실제 동시 삭제를 시도한다.
    fixture.Run(RecoveryHooks(fixture,session,std::move(io)));CHECK(attempted&&blocked&&store->Read().kind==client::LanRecoveryReadKind::Ordinary&&store->LastFailure().empty());
}
