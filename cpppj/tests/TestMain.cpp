// 단위 테스트 실행 파일의 진입점
#include <cstdio>
#include <exception>
#include <stdexcept>
#include <string>
#include <string_view>

#include "OriginalInputs.h"
#include "TestSupport.h"
#include "SurfaceLifecycleInspect.h"

// 시험들이 함께 쓰는 도우미의 네임스페이스다. 이 파일에는 InspectSoundFiles, InspectMusicFiles, InspectSoundDevice 등 함수가 있다.
namespace netstorm::test {
// 실제 원본 WAV 전수 읽기의 선택 검사다. 소리 장치와 창을 열지 않는다.
void InspectSoundFiles(const std::filesystem::path& root);
// 열린 원본 음악 파일의 헤더/처음·끝 부분 읽기/닫기를 확인한다. 장치·창은 열지 않는다.
void InspectMusicFiles(const std::filesystem::path& root);
// 사용자가 명시적으로 선택하는 실제 장치 검사다. 기본 CTest에서 실행하지 않는다.
void InspectSoundDevice(const std::filesystem::path& root);
// 클라이언트 소리 묶음의 실제 장치 반복 검사다(숨긴 창, 음소거). 기본 CTest에서 실행하지 않는다.
void InspectClientAudio(const std::filesystem::path& root);
// 실제 GameAssets/SHP를 raw 배경에 공급하고 콘솔 픽셀을 내보내는 읽기 전용 선택 검사다.
void InspectGumpBackgroundAssets(const std::filesystem::path& root,bool cd);
}

// 등록된 테스트를 모두 실행한다. 실패한 검사가 하나라도 있으면 1 을 돌려준다.
int main(int argc,char** argv) {
    // 실제 컴파일된 등록 이름만 읽는다. 사례 본문/원본/창/장치를 실행하지 않아 stderr 혼입 없는 목록을 제공한다.
    if (argc==2 && std::string_view(argv[1])=="--list") { for (const auto& testCase:netstorm::test::Registry()) std::printf("%s\n",testCase.name);return 0; } //등록 순서를 유지하고 임의 소스 이름으로 성공을 만들지 않는다.
    // 특정 복원 모듈만 빠르게 재검사할 때 --filter <이름 일부>를 지정한다. 기본 CTest는 전체를 실행한다.
    const bool filtered=argc==3 && std::string_view(argv[1])=="--filter";
    const bool resumed=argc==3 && std::string_view(argv[1])=="--after"; // 지정한 정확한 사례 다음부터 추적하여 후반 종료 원인을 진단한다. 전체 CTest 완료를 대신하지 않는다.
    const bool trace=(argc==2 && std::string_view(argv[1])=="--trace") || resumed; // 비정상 종료 직전 실제 실행 사례를 즉시 기록하는 선택 모드다.
    // 선택 검사는 원본 파일을 읽을 때만 실행한다. 일반 CTest에는 원본 자산이 필요 없다.
    if (argc!=1 && !filtered && !trace) {
        try {
            if (argc==3 && std::string_view(argv[1])=="--inspect-sound-files") {
                netstorm::test::InspectSoundFiles(argv[2]);return 0;
            }
            if (argc==3 && std::string_view(argv[1])=="--inspect-music-files") {
                netstorm::test::InspectMusicFiles(argv[2]);return 0;
            }
            if (argc==3 && std::string_view(argv[1])=="--inspect-client-audio") {
                netstorm::test::InspectClientAudio(argv[2]);return 0;
            }
            if (argc==3 && std::string_view(argv[1])=="--inspect-sound-device") {
                netstorm::test::InspectSoundDevice(argv[2]);return 0;
            }
            if ((argc==3 || argc==4) && std::string_view(argv[1])=="--inspect-gump-background-assets" &&
                (argc==3 || std::string_view(argv[3])=="--cd")) {
                netstorm::test::InspectGumpBackgroundAssets(argv[2],argc==4);return 0;
            }
            if ((argc!=3 && argc!=4) || std::string_view(argv[1])!="--inspect-surface-graph" ||
                (argc==4 && std::string_view(argv[3])!="--cd")) throw std::runtime_error("--filter <name> | --trace | --after <exact-name> | --inspect-sound-files <game-dir> | --inspect-music-files <game-dir> | --inspect-sound-device <game-dir> | --inspect-client-audio <game-dir> | --inspect-gump-background-assets <game-dir> [--cd] | --inspect-surface-graph <game-dir> [--cd]");
            netstorm::test::InspectSurfaceLifecycle(argv[2],argc==4 ? netstorm::o::OriginalEdition::Cd1072 : netstorm::o::OriginalEdition::Patch1078);
        } catch (const std::exception& error) { netstorm::test::ReportFailure(__FILE__,__LINE__,error.what()); }
        return netstorm::test::FailureCount()==0 ? 0 : 1;
    }
    const auto& cases = netstorm::test::Registry();
    std::size_t executed=0;
    std::size_t skipped=0; // 저장소에 담지 않는 원본 자료가 없어 건너뛴 사례 수다. 통과로 세지 않고 따로 알린다(2026-12-27 D15).
    bool reached=!resumed; // 후반 진단은 경계 사례 자체를 재실행하지 않고 다음 실제 등록 사례부터 실행한다.
    // 등록 순서대로 실행한다. 한 테스트가 실패해도 나머지를 계속 실행한다.
    for (const auto& testCase : cases) {
        if (!reached) { if (std::string_view(testCase.name)==argv[2]) reached=true;continue; } // 전체/부분 이름 검사의 기존 등록 순서는 유지한다.
        if (filtered && std::string_view(testCase.name).find(argv[2])==std::string_view::npos) continue;
        if (trace) { std::printf("[RUN ] %s\n",testCase.name);std::fflush(stdout); } // 프로세스가 비정상 종료돼도 시작한 실제 사례가 출력 파일에 남는다.
        ++executed;
        const int failuresBefore = netstorm::test::FailureCount();
        std::string skipReason; // 비어 있지 않으면 이 사례를 건너뛰었다.
        // 파서 예외도 실패로 기록하여 뒤 테스트를 계속 확인한다.
        try { testCase.function(); }
        catch (const netstorm::test::SkipTest& skip) { skipReason=skip.reason; }
        catch (const std::exception& error) {
            netstorm::test::ReportFailure(__FILE__, __LINE__, error.what());
        }
        const bool passed = netstorm::test::FailureCount() == failuresBefore;
        if (passed && !skipReason.empty()) { ++skipped;std::printf("[SKIP] %s (%s)\n",testCase.name,skipReason.c_str()); }
        else std::printf("[%s] %s\n", passed ? " OK " : "FAIL", testCase.name);
        std::fflush(stdout); // 완료된 사례와 다음 시작 사이의 경계를 파일에 보존한다. 표준 오류의 실패 위치가 그 사례의 결과 줄 바로 앞에 놓여 tools/ci_cpp_test_failures.py가 짝을 짓는다(2027-01-02 CM-CI-3).
    }
    if (filtered && executed==0) netstorm::test::ReportFailure(__FILE__,__LINE__,"필터와 일치하는 검사가 없습니다");
    if (resumed && executed==0) netstorm::test::ReportFailure(__FILE__,__LINE__,"지정한 경계 뒤에 실행할 검사가 없습니다"); // 없는 경계와 마지막 사례를 정상 성공으로 세지 않는다.
    if (skipped!=0) std::printf("%d skipped (원본 자료 없음)\n",static_cast<int>(skipped)); // 마지막 줄의 형식은 기존 도구가 읽으므로 그대로 둔다.
    std::printf("%d test(s), %d failed check(s)\n",
                static_cast<int>(executed), netstorm::test::FailureCount());
    return netstorm::test::FailureCount() == 0 ? 0 : 1;
}
