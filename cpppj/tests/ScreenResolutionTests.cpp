// 원본 세 행과1280 폭의 네 화면비 및FSR 전용 출력 정책을 검사한다.
#include "TestSupport.h"
#include "client/ScreenResolutions.h"
#include "client/ClientMain.h"
#include "client/ClientOptionsFile.h"
#include "client/ScriptCommand.h"
#include <stdexcept>
using namespace netstorm::client;
// 일반 화면은 최대1280 폭이며FSR 없이도 선택할 수 있다.
TEST_CASE(ScreenResolutions_Native1280AndFourAspects) {
    CHECK(kScreenResolutionChoices.size()==7 && kOriginalScreenResolutions.size()==3 && kCompatibilityScreenResolutions.size()==4);
    CHECK(kOriginalScreenResolutions[0][0]==640 && kOriginalScreenResolutions[1][0]==800 && kOriginalScreenResolutions[2][0]==1024);
    for (const auto& size:kScreenResolutionChoices) { // 모든 일반 크기는 실제 논리 크기와 같아야 한다.
        CHECK(size[0]<=1280 && size[1]<=1024 && IsSupportedScreenResolution(size[0],size[1]));
        CHECK(LogicalScreenSize(size[0],size[1])==size);
    }
    CHECK(IsSupportedScreenResolution(1280,720) && IsSupportedScreenResolution(1280,800) && IsSupportedScreenResolution(1280,960) && IsSupportedScreenResolution(1280,1024));
    CHECK(!IsSupportedScreenResolution(1366,768,true) && !IsSupportedScreenResolution(1600,900,true) && !IsSupportedScreenResolution(1280,1080,true));
}
// 세 출력 폭과 네 화면비는FSR 장치가 있어야 하며 같은1280 폭/화면비로 렌더링한다.
TEST_CASE(ScreenResolutions_FsrPreservesAllFourAspectsAt1280) {
    CHECK(kFsrScreenResolutionChoices.size()==12);
    for (const auto& size:kFsrScreenResolutionChoices) { // 실제 소스와 출력의 비율을 정수 교차곱으로 검사한다.
        CHECK(IsFsrScreenResolution(size[0],size[1]) && !IsSupportedScreenResolution(size[0],size[1]) && IsSupportedScreenResolution(size[0],size[1],true));
        const auto logical=LogicalScreenSize(size[0],size[1]);
        CHECK(logical[0]==1280 && IsSupportedScreenResolution(logical[0],logical[1]));
        CHECK(logical[0]*size[1]==logical[1]*size[0]);
        CHECK(NormalizeScreenResolution(size[0],size[1],false)==logical);
        CHECK(NormalizeScreenResolution(size[0],size[1],true)==size);
    }
    CHECK(!IsSupportedScreenResolution(3840,2560,true) && !IsSupportedScreenResolution(1920,1081,true));
}
// 오래된 설정·장치 미지원·손상된 값 모두 크기 할당 전에 제한한다.
TEST_CASE(ScreenResolutions_StartupMigrationDoesNotAllocateOldLargeSurfaces) {
    CHECK(NormalizeScreenResolution(1366,768,false)==(std::array<std::uint32_t,2>{1280,720}));
    CHECK(NormalizeScreenResolution(1600,900,true)==(std::array<std::uint32_t,2>{1280,720}));
    CHECK(NormalizeScreenResolution(1920,1200,false)==(std::array<std::uint32_t,2>{1280,800}));
    CHECK(NormalizeScreenResolution(0,0,true)==(std::array<std::uint32_t,2>{1024,768}));
    CHECK(NormalizeScreenResolution(-1,-1,true)==(std::array<std::uint32_t,2>{1024,768}));
}

namespace { // 실제 Client의 설정 알림·저장 경계를 게임 창 없이 빌린다.
// 보호 자산 경로는 읽기 전용이며 Run을 부르지 않아 게임·화면·음향·디스크 저장을 시작하지 않는다.
ClientOptions ResolutionClientOptions() {
    ClientOptions options; // 실제 Client가 소유할 경로와 비활성 음향 설정이다.
    options.gameDirectory=std::filesystem::path(__FILE__).parent_path().parent_path().parent_path()/"originals";
    options.noAudio=true;return options;
}
// 실제 SetSize2와 같은 두 Config 명령을 순서대로 적용하고 저장된 해상도·FSR과 다른 옵션 보존을 확인한다.
void SelectResolution(Client& client,const std::array<std::uint32_t,2>& size,bool fsr) {
    auto& config=client.Configuration(); // 게임 메뉴가 쓰는 동일 Config와 변경 알림을 사용한다.
    ApplyScriptConfig("SCREENW="+std::to_string(size[0]),config);ApplyScriptConfig("SCREENH="+std::to_string(size[1]),config);
    CHECK(config.GetInt("SCREENW")==static_cast<std::int32_t>(size[0]) && config.GetInt("SCREENH")==static_cast<std::int32_t>(size[1]));
    CHECK(config.GetInt("fsr1")==static_cast<std::int32_t>(fsr) && config.GetInt("antiAliasing")==1 && config.GetInt("DoneTutorial1")==1);
    std::vector<std::uint8_t> saved; // 실제 옵션 인코더를 거친 바이트만 메모리로 받고 디스크에는 쓰지 않는다.
    SaveClientOptions(config,[&](auto,auto bytes) { saved.assign(bytes.begin(),bytes.end()); });
    const auto text=netstorm::o::ConfigText::FromBytes(saved); // 다음 실행이 읽을 저장값을 같은 제품 디코더로 검사한다.
    CHECK(text.GetRaw("fsr1")==std::optional<std::string>(fsr ? "1":"0"));
}
}
// 모든 고해상도와 기본 해상도 왕복에서 FSR이 자동 전환되고 저장된다. NETSTORM_NO_GPU=1 실행에서는 고해상도 요청도 화면 생성 전에 거부한다.
TEST_CASE(ScreenResolutions_ClientSelectionAutomaticallySynchronizesAndSavesFsr) {
    Client client(ResolutionClientOptions());auto& config=client.Configuration(); // 화면 없는 실제 장기 Client의 설정이다.
    config.Configuration().AppendSection("options.cfg");config.Configuration().Append("; saved options");config.Configuration().AppendSection("END"); // 실제 시작 로더처럼 저장 서명을 붙일 파일 섹션과 변경값 섹션을 마련한다.
    config.SetInt("antiAliasing",1);config.SetInt("DoneTutorial1",1);config.SetInt("fsr1",0);
    const bool available=client.PostProcessAvailable(); // 실제 장치 또는 명시된 NETSTORM_NO_GPU 지원 판정을 사용한다.
    for (const auto& high:kFsrScreenResolutionChoices) { // 모든 출력 폭·화면비에서 각각 낮은 해상도로 돌아간다.
        for (const auto& low:kScreenResolutionChoices) { // 1280의 네 화면비와 원본 세 해상도 경계를 모두 지난다.
            SelectResolution(client,high,available);SelectResolution(client,low,false);
        }
        if (!available) { // 미지원이면 공개 해상도 변경 API도 아직 없는 화면에 접근하기 전에 거부해야 한다.
            bool rejected=false;try { client.ChangeResolution(static_cast<int>(high[0]),static_cast<int>(high[1])); }catch (const std::invalid_argument&) { rejected=true; }
            CHECK(rejected);
        }
    }
}
// 저장 파일 적재처럼 변경 알림을 통과하지 않은 옛 수동 값도 화면 적용 전에 바로잡는다.
TEST_CASE(ScreenResolutions_ClientPresentationRepairsLegacyFsrBeforeScreenCreation) {
    Client client(ResolutionClientOptions());auto& config=client.Configuration(); // Run 없이 설정 읽기와 실제 표시 옵션 적용만 호출한다.
    config.Configuration().AppendSection("END");
    for (const auto& size:kScreenResolutionChoices) { // 저해상도에 남은 옛 fsr1=1을 모두 해제한다.
        config.Configuration().Set("SCREENW",std::to_string(size[0]));config.Configuration().Set("SCREENH",std::to_string(size[1]));config.Configuration().Set("fsr1","1");
        client.ApplyPresentationOptions();CHECK(config.GetInt("fsr1")==0);
    }
    for (const auto& size:kFsrScreenResolutionChoices) { // 고해상도의 옛 fsr1=0은 실제 지원 여부에 따라 복구한다.
        config.Configuration().Set("SCREENW",std::to_string(size[0]));config.Configuration().Set("SCREENH",std::to_string(size[1]));config.Configuration().Set("fsr1","0");
        client.ApplyPresentationOptions();CHECK(config.GetInt("fsr1")==static_cast<std::int32_t>(client.PostProcessAvailable()));
    }
}
