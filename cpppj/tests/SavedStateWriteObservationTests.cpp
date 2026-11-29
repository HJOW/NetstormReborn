// 실제 Client/VFS/CRT와 원문976BYTE writer를 통과해 선택 관찰의 성공/실패 경계를 검사한다.
#define NOMINMAX // Win32 선언이 표준 비교/한도 이름을 덮지 않게 한다.
#include "TestSupport.h"
#include "client/SavedStateFileWrite.h"
#include "client/ClientMain.h"
#include "client/ClientFortGlobals.h"
#include "client/ClientStaticStrings.h"
#include "platform/UserDataRoot.h"
#include <array>
#include <atomic>
#include <cerrno>
#include <chrono>
#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <fstream>
#include <iterator>
#include <memory>
#include <stdexcept>
#include <string>
#include <vector>
#include <windows.h>

namespace { // 이 검사에서 새로 만든 경로만 쓰며 실제 게임 창/기존 자료를 열지 않는다.
using namespace netstorm; // 실제 Client/원문 writer를 같은 검사에서 연결한다.
std::atomic<std::uint64_t> nextObservationWork{}; // 같은 시각의 검사도 독립 디렉터리를 사용한다.
// 기존 검사 폴더를 재사용하거나 삭제하지 않는 한글 사용자 루트다.
std::filesystem::path ObservationWork() {
    const auto stamp=std::chrono::steady_clock::now().time_since_epoch().count();
    return std::filesystem::path(__FILE__).parent_path().parent_path()/"build/test-data"/("saved-state-observation-"+std::to_string(stamp)+'-'+std::to_string(++nextObservationWork))/L"한글 사용자";
}
// 원문 little endian 정수 필드만 정해진 Player 물리에 쓴다.
void ObservationPut(std::span<std::uint8_t> bytes,std::size_t offset,std::uint32_t value) {
    for (unsigned index=0;index<4;++index) bytes[offset+index]=static_cast<std::uint8_t>(value>>(index*8U)); // 같은4BYTE 외의 입력을 바꾸지 않는다.
}
// 실제 파일 결과를 그대로 읽고 성공 판정을 위한 길이/내용을 합성하지 않는다.
std::vector<std::uint8_t> ObservationImage(const std::filesystem::path& path) {
    std::ifstream file(path,std::ios::binary);CHECK(file.good());
    return {std::istreambuf_iterator<char>(file),std::istreambuf_iterator<char>()};
}
// 원문 부분 쓰기 예외와 관찰 예외가 서로 대체되지 않는지 구별한다.
struct ObservationNativeStop {};
// 관찰자가 일으킨 실패이며 Native 파일 경로에는 전파되면 안 된다.
struct ObservationObserverStop {};
// 창 없이 실제 Client와 현재 원문 globals/FILE 장치를 연결한다.
struct ObservationFixture {
    platform::UserDataRoot user{ObservationWork()}; // 이 검사만 소유한 명시 사용자 경로다.
    std::unique_ptr<client::Client> instance; // 반환 hooks보다 오래 살아 있는 실제 VFS/경로 소유자다.
    std::array<std::uint8_t,9*180> players{}; // writer가 매 레코드에서 다시 읽는 실제9행 물리다.
    std::array<std::uint8_t,64> handle{}; // 현재 사용자 이름과 NUL이다.
    std::array<std::uint8_t,64> previous{}; // 원문 저장 과정의 현재 출력 이름이다.
    std::uint32_t restoreOwner=0,restoreSubscriber=0; // 원문 부분 전역 갱신을 검사할 출력이다.
    bool missionPost=false,known=true; // 파일 전에 반환하는 원문 두 관문이다.
    double loginEnd=0; // 마지막 저장 DWORD의 현재 로그인 상태다.
    ObservationFixture() {
        std::filesystem::create_directories(user.Saves());client::ClientOptions options;options.gameDirectory=user.Root()/"install";options.noAudio=true;options.userData=user;instance=std::make_unique<client::Client>(std::move(options));
        const std::string fort="ObservationFort",name="Observer";
        std::memcpy(instance->FortGlobals()->CurrentBytes().data(),fort.c_str(),fort.size()+1);std::memcpy(handle.data(),name.c_str(),name.size()+1);
        for (std::uint32_t owner=1;owner<=8;++owner) { // 원문이 조회할8행을 서로 다른 입력으로 채운다.
            auto row=std::span(players).subspan(owner*180,180);const auto playerName="Player"+std::to_string(owner);const std::string address="tcp,127.0.0.1:16899,cn";
            ObservationPut(row,0x2c,0x610000U+owner);std::memcpy(row.data()+12,playerName.c_str(),playerName.size()+1);std::memcpy(row.data()+0x30,address.c_str(),address.size()+1);
            ObservationPut(row,0x50,owner<=2 ? (owner==1 ? 9U:1U):0U);ObservationPut(row,0x58,owner*17U);
            for (std::size_t index=0;index<10;++index) row[0x6c+index]=static_cast<std::uint8_t>(owner+index); // Core10BYTE도 전부 다른 실제 입력이다.
        }
    } // Client 생성만 하고 Run/GUI/게임 루프는 시작하지 않는다.
    // 현재 값 getter와 실제 출력 참조를 원문 body에 직접 제공한다.
    o::SavedStateWriteGlobals Globals() {
        return {[this] { return missionPost; },[this] { return known; },[] { return false; },[] { return 2U; },[] { return 0xabcdef01U; },
            [this] { return std::span<const std::uint8_t>(handle); },[this] { return std::span<const std::uint8_t>(players); },restoreOwner,restoreSubscriber,previous,
            {[] { return 0x11223344U; },[] { return 7U; },[] { return 99U; }},loginEnd};
    }
    // 실제 파일 factory에 SP/시각의 명시 고정 입력만 추가한다.
    o::SavedStateWriteHooks Hooks(client::SavedStateWriteObserver observer={},client::SavedStateWriteIoHooks io={},client::SavedStateWriteGuard guard={}) {
        auto hooks=client::MakeSavedStateFileWriteHooks(*instance,std::move(observer),std::move(io),std::move(guard));hooks.diagnose=[] {};hooks.wallSeconds=[] { return 123456.0; };hooks.localSp=[] { return 1234.75F; };return hooks;
    }
    // 실제 Session과 같은 helper 안에서 원문 writer를 호출한다.
    void Run(const o::SavedStateWriteHooks& hooks) { client::ObserveSavedStateWrite(hooks,[&] { o::WriteSavedState(Globals(),hooks); }); }
};
}

// 정상 원문 body의65회/976BYTE와 실제 파일을 대조하고 관찰 없는 경로의 바이트도 유지한다.
TEST_CASE(SavedStateWriteObservation_ActualNative976AndNoObserverBytes) {
    ObservationFixture fixture;std::vector<client::SavedStateWriteObservation> reports;
    auto hooks=fixture.Hooks([&](const auto& report) { reports.push_back(report); });fixture.Run(hooks);
    CHECK(reports.size()==2);if(reports.size()!=2)return;const auto& begin=reports[0];const auto& end=reports[1];
    CHECK(!begin.finished && !begin.opened && begin.path==fixture.user.SavedStateFile() && begin.attempt==1);
    CHECK(end.finished && end.normalReturn && end.success && end.opened && end.closed && end.allWritesComplete && !end.streamError && end.closeResult==0);
    CHECK(end.captureHealthy && end.observerHealthy && end.requestedBytes==976 && end.image.size()==976 && end.writeCalls==65 && end.errorChecks==66);
    const auto image=ObservationImage(fixture.user.SavedStateFile());CHECK(image==end.image && image[0]==0x4e && image[1]==0 && image[2]==0x0a && image[260]==2);
    CHECK(fixture.restoreOwner==2 && fixture.restoreSubscriber==0xabcdef01U && std::string(reinterpret_cast<const char*>(fixture.previous.data()))=="Observer");
    std::size_t extraErrors{};client::SavedStateWriteIoHooks io;io.error=[&](auto file) { ++extraErrors;return std::ferror(file); };
    auto unobserved=fixture.Hooks({},std::move(io));CHECK(!unobserved.observationBegin && !unobserved.observationEnd);fixture.Run(unobserved);
    CHECK(!extraErrors && ObservationImage(fixture.user.SavedStateFile())==image);
}

// 실제 부분 fwrite 뒤에도 원문은 끝까지 쓰지만 별도 보고는 성공으로 게시하지 않는다.
TEST_CASE(SavedStateWriteObservation_ActualShortWriteDoesNotChangeNativeReturn) {
    ObservationFixture fixture;std::vector<client::SavedStateWriteObservation> reports;std::size_t writes{};client::SavedStateWriteIoHooks io;
    io.write=[&](auto file,auto bytes,auto size,auto count)->std::size_t {
        if (++writes==2) { CHECK(std::fwrite(bytes.data(),1,size-1,file)==size-1);return 0; }
        return std::fwrite(bytes.data(),size,count,file);
    }; // 실제 두 번째 필드만1BYTE 부족하게 쓰고 Native 재시도를 추가하지 않는다.
    auto hooks=fixture.Hooks([&](const auto& report) { reports.push_back(report); },std::move(io));fixture.Run(hooks);
    CHECK(reports.size()==2);if(reports.size()!=2)return;const auto& end=reports.back();
    CHECK(end.normalReturn && end.opened && end.closed && !end.allWritesComplete && !end.streamError && !end.success && end.closeResult==0);
    CHECK(writes==65 && end.writeCalls==65 && end.requestedBytes==976 && end.image.size()==976 && ObservationImage(fixture.user.SavedStateFile()).size()==975);
}

// 실제 읽기 전용 FILE에 원문 fwrite를 실행해 CRT ferror가 관찰되는지 확인한다.
TEST_CASE(SavedStateWriteObservation_ActualCrtFerrorIsNotSuccess) {
    ObservationFixture fixture;std::vector<client::SavedStateWriteObservation> reports;client::SavedStateWriteIoHooks io;
    io.open=[](const auto& path,auto)->FILE* { auto file=::_wfopen(path.c_str(),L"w+b");if(file)std::fclose(file);return ::_wfopen(path.c_str(),L"rb"); }; // 검사 전용으로 같은 파일을 읽기 전용 재개방한다.
    auto hooks=fixture.Hooks([&](const auto& report) { reports.push_back(report); },std::move(io));fixture.Run(hooks);
    CHECK(reports.size()==2);if(reports.size()!=2)return;const auto& end=reports.back();
    CHECK(end.normalReturn && end.closed && end.streamError && !end.allWritesComplete && !end.success && end.errorChecks==66);
    CHECK(ObservationImage(fixture.user.SavedStateFile()).empty());
}

// fwrite 전체 성공과 별개인 오류 플래그/fclose EOF도 명시 CRT 주입 경계에서 거절한다.
TEST_CASE(SavedStateWriteObservation_StreamFlagAndCloseFailureAreIndependent) {
    for (int kind=0;kind<2;++kind) { // 각 실패는 새 실제 파일/Client에서 독립 실행한다.
        ObservationFixture fixture;std::vector<client::SavedStateWriteObservation> reports;std::size_t closes{};client::SavedStateWriteIoHooks io;
        if (!kind) io.error=[](auto file) { return std::ferror(file) ? std::ferror(file):1; };
        io.close=[&](auto file) { ++closes;const auto result=std::fclose(file);return kind ? EOF:result; }; // 파일은 실제 한 번 닫고 선택 사례에서만 반환 실패를 주입한다.
        auto hooks=fixture.Hooks([&](const auto& report) { reports.push_back(report); },std::move(io));fixture.Run(hooks);
        CHECK(reports.size()==2);if(reports.size()!=2)continue;const auto& end=reports.back();
        CHECK(end.normalReturn && end.allWritesComplete && end.closed && closes==1 && !end.success && end.requestedBytes==976 && ObservationImage(fixture.user.SavedStateFile())==end.image);
        CHECK(kind ? (!end.streamError && end.closeResult==EOF):(end.streamError && end.closeResult==0));
    }
}

// 실제 원문 예외 정리의 close와 부분 전역 효과를 유지하며 observer 예외가 이를 가리지 않는다.
TEST_CASE(SavedStateWriteObservation_PartialNativeExceptionAndObserverException) {
    ObservationFixture fixture;std::vector<client::SavedStateWriteObservation> reports;std::size_t writes{},closes{};client::SavedStateWriteIoHooks io;
    io.close=[&](auto file) { ++closes;return std::fclose(file); };
    auto hooks=fixture.Hooks([&](const auto& report) { reports.push_back(report);if(report.finished)throw ObservationObserverStop{}; },std::move(io));
    const auto write=hooks.write;hooks.write=[&](auto bytes,auto offset) { write(bytes,offset);if(++writes==3)throw ObservationNativeStop{}; }; // owner DWORD까지 실제 기록한 뒤 원문 중단을 일으킨다.
    bool nativeCaught=false;try { fixture.Run(hooks); }catch(const ObservationNativeStop&) { nativeCaught=true; }
    CHECK(nativeCaught && reports.size()==2 && closes==1 && fixture.restoreOwner==2 && fixture.restoreSubscriber==0);
    if(reports.size()!=2)return;const auto& end=reports.back();CHECK(end.finished && !end.normalReturn && !end.success && end.opened && end.closed && end.closeResult==0 && end.requestedBytes==264 && end.image==ObservationImage(fixture.user.SavedStateFile()));
}

// 시작 observer 실패는 Native 저장을 막지 않지만 정상976BYTE도 성공 보고하지 않는다.
TEST_CASE(SavedStateWriteObservation_BeginFailureAndErrorStateAreIsolated) {
    ObservationFixture fixture;std::vector<client::SavedStateWriteObservation> reports;
    auto hooks=fixture.Hooks([&](const auto& report) { reports.push_back(report);errno=EACCES;::_set_doserrno(777);::SetLastError(888);if(!report.finished)throw ObservationObserverStop{}; });
    hooks.diagnose=[] { CHECK(errno==EDOM);unsigned long dos{};::_get_doserrno(&dos);CHECK(dos==123 && ::GetLastError()==456); }; // 관찰 뒤 실제 첫 Native 장치에서 진입 오류 보존을 확인한다.
    errno=EDOM;::_set_doserrno(123);::SetLastError(456);fixture.Run(hooks);
    CHECK(reports.size()==2);if(reports.size()!=2)return;const auto& end=reports.back();
    CHECK(end.normalReturn && end.opened && end.closed && end.allWritesComplete && !end.streamError && !end.observerHealthy && !end.success);
    CHECK(end.image==ObservationImage(fixture.user.SavedStateFile()) && end.image.size()==976);
}

// 두 원문 조기 반환도 시작/완료를 통지하되 파일/경로 고리를 열거나 소비하지 않는다.
TEST_CASE(SavedStateWriteObservation_EarlyReturnAttemptsDoNotOpenOrConsumeRing) {
    for (int kind=0;kind<2;++kind) { // post와 미known 관문을 각각 실제 body에서 선택한다.
        ObservationFixture fixture;std::vector<client::SavedStateWriteObservation> reports;fixture.missionPost=!kind;fixture.known=!kind;
        const auto index=fixture.instance->StaticStrings()->FileNames().Index();auto hooks=fixture.Hooks([&](const auto& report) { reports.push_back(report); });fixture.Run(hooks);fixture.Run(hooks);
        CHECK(reports.size()==4 && !std::filesystem::exists(fixture.user.SavedStateFile()) && fixture.instance->StaticStrings()->FileNames().Index()==index);
        if(reports.size()!=4)continue;
        for (std::size_t at=0;at<reports.size();++at) { // 같은 장치의 각 시작/완료와 증가한 시도 번호를 확인한다.
            const auto& report=reports[at];CHECK(report.attempt==at/2+1 && report.finished==(at%2!=0) && !report.opened && !report.closed && !report.success && report.image.empty() && report.requestedBytes==0);
            if(report.finished)CHECK(report.normalReturn);
        }
    }
}

// 시작 observer의 실제 같은 writer 재진입은 Native 두 저장을 보존하되 외부 성공으로 내부 image를 재사용하지 않는다.
TEST_CASE(SavedStateWriteObservation_ReentrantBeginCannotPublishInnerImageAsOuterSuccess) {
    ObservationFixture fixture;std::vector<client::SavedStateWriteObservation> reports;bool nested=false;std::size_t closes{};
    client::SavedStateWriteIoHooks io;io.close=[&](auto file) { ++closes;return std::fclose(file); };
    o::SavedStateWriteHooks hooks;
    hooks=fixture.Hooks([&](const auto& report) {
        reports.push_back(report);
        if (!report.finished && !nested) { nested=true;fixture.Run(hooks); }
    },std::move(io)); // 같은 실제 helper/원문 본문/파일을 시작 callback에서 한 번 재호출한다.
    fixture.Run(hooks);
    CHECK(nested && closes==2 && reports.size()==2);if(reports.size()!=2)return;
    const auto& end=reports.back();CHECK(end.normalReturn && end.opened && end.closed && !end.captureHealthy && !end.observerHealthy && !end.success);
    CHECK(end.writeCalls==130 && end.requestedBytes==1952 && end.image.size()==1952 && ObservationImage(fixture.user.SavedStateFile()).size()==976);
    reports.clear();fixture.Run(hooks); // 다음 독립 시도는 지난 중첩 상태를 재사용하지 않고 다시 정상 관찰한다.
    CHECK(reports.size()==2 && reports.front().attempt==2 && reports.back().success && reports.back().writeCalls==65 && reports.back().image==ObservationImage(fixture.user.SavedStateFile()));
}

// guard 거절은 기존 실제 파일을 절삭하지 않고 복원 전역을 작성하기 전에 취소한다.
TEST_CASE(SavedStateWriteGuard_DenialPreservesExistingNativeFileAndGlobals){
    ObservationFixture fixture;fixture.Run(fixture.Hooks());const auto original=ObservationImage(fixture.user.SavedStateFile());fixture.restoreOwner=99;fixture.restoreSubscriber=88;fixture.previous.fill(0x55);const auto previous=fixture.previous;
    std::vector<client::SavedStateWriteObservation> reports;std::size_t guards=0,opens=0;client::SavedStateWriteIoHooks io;io.open=[&](const auto& path,auto)->FILE*{++opens;return ::_wfopen(path.c_str(),L"wb");}; // 호출 여부만으로 실제 열기 전 취소를 구별한다.
    auto hooks=fixture.Hooks([&](const auto& value){reports.push_back(value);},std::move(io),[&](const auto& path){++guards;CHECK(path==fixture.user.SavedStateFile());errno=ERANGE;::SetLastError(123);return false;});fixture.Run(hooks);
    CHECK(guards==1&&opens==0&&fixture.restoreOwner==99&&fixture.restoreSubscriber==88&&fixture.previous==previous&&ObservationImage(fixture.user.SavedStateFile())==original);CHECK(reports.size()==2);
    if(reports.size()==2)CHECK(reports.back().finished&&!reports.back().normalReturn&&!reports.back().opened&&!reports.back().closed&&!reports.back().success&&reports.back().requestedBytes==0);
}

// 관측자가 없어도 guard는 적용되며 다음 허용 시도는 기존 Native976B를 정상 작성한다.
TEST_CASE(SavedStateWriteGuard_NoObserverDenialThenPermitKeepsOriginalIo){
    ObservationFixture fixture;std::size_t guards=0,errors=0;client::SavedStateWriteIoHooks io;io.error=[&](auto file){++errors;return std::ferror(file);};
    auto hooks=fixture.Hooks({},std::move(io),[&](const auto&){return ++guards>1;});fixture.Run(hooks);CHECK(!std::filesystem::exists(fixture.user.SavedStateFile())&&fixture.restoreOwner==0&&errors==0);
    fixture.Run(hooks);CHECK(guards==2&&errors==0&&fixture.restoreOwner==2&&ObservationImage(fixture.user.SavedStateFile()).size()==976);
}

// 일반 guard 예외를 전용 거절로 삼키지 않고 원래 타입/부분 관측과 TLS를 보존한다.
TEST_CASE(SavedStateWriteGuard_OtherExceptionsAreNotCancellation){
    ObservationFixture fixture;std::vector<client::SavedStateWriteObservation> reports;int guardError=0;DWORD guardLastError=0;auto hooks=fixture.Hooks([&](const auto& value){reports.push_back(value);},{},[&](const auto&)->bool{guardError=errno;guardLastError=::GetLastError();errno=ERANGE;::SetLastError(123);throw ObservationNativeStop{};}); // Native 경로 처리 뒤 정책 진입 시점의 오류를 기준으로 삼는다.
    errno=EDOM;::SetLastError(777);bool caught=false;try{fixture.Run(hooks);}catch(const ObservationNativeStop&){caught=true;}
    CHECK(caught&&errno==guardError&&::GetLastError()==guardLastError&&fixture.restoreOwner==0&&!std::filesystem::exists(fixture.user.SavedStateFile())&&reports.size()==2);if(reports.size()==2)CHECK(!reports.back().normalReturn&&!reports.back().opened&&!reports.back().success);
}

// post/미known의 원문 조기 반환은 명시 정책도 호출하지 않아 이전 저장 세대를 건드리지 않는다.
TEST_CASE(SavedStateWriteGuard_NativeEarlyReturnsDoNotInvokePolicy){
    ObservationFixture fixture;std::size_t calls=0;auto hooks=fixture.Hooks({}, {},[&](const auto&){++calls;return false;});fixture.missionPost=true;fixture.Run(hooks);fixture.missionPost=false;fixture.known=false;fixture.Run(hooks);CHECK(calls==0&&!std::filesystem::exists(fixture.user.SavedStateFile()));
}
