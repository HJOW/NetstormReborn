// 실제 C++ 복구 저장소의 읽기와 Native writer 결과를 임시 교차 검사에 제공한다.
#include "client/ClientMain.h"
#include "client/ClientFortGlobals.h"
#include "client/SavedStateFileWrite.h"
#include "platform/UserDataRoot.h"
#include <array>
#include <cstring>
#include "client/LanRecoveryStore.h"
#include "client/ClientModManager.h"
#include "platform/ModPackage.h"
#include "platform/ModRuntime.h"
#include <fstream>
#include <iterator>
#include <iostream>
#include <string_view>


// 명시된 임시 출력 안에 실제 Client·Native 저장 writer를 조립하며 창은 열지 않는다.
struct SavedFixture {
    netstorm::platform::UserDataRoot user;
    std::unique_ptr<netstorm::client::Client> instance;
    std::array<std::uint8_t,9*180> players{};
    std::array<std::uint8_t,64> handle{}, previous{};
    std::uint32_t restoreOwner=0,restoreSubscriber=0;
    double loginEnd=0;
    explicit SavedFixture(const std::filesystem::path& root):user(root) {
        std::filesystem::create_directories(user.Saves());
        netstorm::client::ClientOptions options; options.gameDirectory=root/L"install"; options.noAudio=true; options.userData=user;
        instance=std::make_unique<netstorm::client::Client>(std::move(options));
        const std::string fort="ObservationFort",name="Observer";
        std::memcpy(instance->FortGlobals()->CurrentBytes().data(),fort.c_str(),fort.size()+1); std::memcpy(handle.data(),name.c_str(),name.size()+1);
        for (std::uint32_t owner=1;owner<=8;++owner) { // 실제 8개 Player 레코드의 이름과 ID를 채운다.
            auto row=std::span(players).subspan(owner*180,180); const auto playerName="Player"+std::to_string(owner); const std::string address="tcp,127.0.0.1:16899,cn";
            const auto put=[&](std::size_t at,std::uint32_t value) { for (unsigned index=0;index<4;++index) row[at+index]=static_cast<std::uint8_t>(value>>(index*8)); }; // 원본 DWORD의 낮은 바이트부터 기록한다.
            put(0x2c,0x610000U+owner); std::memcpy(row.data()+12,playerName.c_str(),playerName.size()+1); std::memcpy(row.data()+0x30,address.c_str(),address.size()+1);
            put(0x50,owner<=2 ? (owner==1 ? 9U:1U):0U); put(0x58,owner*17U);
            for (std::size_t index=0;index<10;++index) row[0x6c+index]=static_cast<std::uint8_t>(owner+index); // 현재 Player의 기술 원문이다.
        }
    }
    // 실제 writer가 읽을 원본 전역을 현재 저장소에 직접 연결한다.
    netstorm::o::SavedStateWriteGlobals Globals() {
        return {[] {return false;},[] {return true;},[] {return false;},[] {return 2U;},[] {return 0xabcdef01U;},
            [this] {return std::span<const std::uint8_t>(handle);},[this] {return std::span<const std::uint8_t>(players);},restoreOwner,restoreSubscriber,previous,
            {[] {return 0x11223344U;},[] {return 7U;},[] {return 99U;}},loginEnd};
    }
    // Native 실제 파일 관찰과 원문 976바이트 writer를 같은 Session에서 실행한다.
    void Run(const netstorm::o::SavedStateWriteHooks& hooks) { netstorm::client::ObserveSavedStateWrite(hooks,[&] {netstorm::o::WriteSavedState(Globals(),hooks);}); }
};

// 저장소의 명시 신뢰 자산과 검사 패키지만 바이트 그대로 읽는다.
std::string ReadText(const std::filesystem::path& path) {
    std::ifstream input(path,std::ios::binary);
    if (!input) throw std::runtime_error("교차 검사 신뢰 파일을 열 수 없습니다.");
    return {std::istreambuf_iterator<char>(input),std::istreambuf_iterator<char>()};
}

// 값 사본을 한 줄의 소문자 hex로 내보내며 빈 값은 구별 가능한 대시다.
void PrintHex(const std::vector<std::uint8_t>& bytes) {
    constexpr char digits[]="0123456789abcdef";
    if (bytes.empty()) { std::cout << '-'; return; }
    for (auto value:bytes) std::cout << digits[value >> 4] << digits[value & 15];
}

// 읽기는 입력 파일을 바꾸지 않는다. 쓰기는 테스트가 만든 빈 출력 디렉터리만 사용한다.
int wmain(int argc, wchar_t** argv) {
    try {
        if (argc != 3) return 2;
        const std::wstring_view mode(argv[1]);
        const auto path=std::filesystem::absolute(argv[2]);
        if (mode==L"read") {
            const auto store=std::make_shared<netstorm::client::LanRecoveryStore>(path);
            const auto result=store->Read();
            std::cout << static_cast<int>(result.kind) << ' '; PrintHex(result.nativeImage); std::cout << ' '; PrintHex(result.capsule); std::cout << "\n";
            return 0;
        }
        if (mode==L"write-empty" || mode==L"write-mod" || mode==L"write-ordinary") {
            if (!std::filesystem::is_directory(path) || !std::filesystem::is_empty(path)) return 3; // 기존 파일이 있는 경로는 생성 전에 거절한다.
            SavedFixture fixture(path/L"cpp-profile");
            const auto store=std::make_shared<netstorm::client::LanRecoveryStore>(fixture.user.SavedStateFile());
            netstorm::client::LanRecoveryCapture capture;
            if (mode==L"write-empty" || mode==L"write-mod") {
                netstorm::client::LanRecoveryCapsule value;
                value.routes=std::make_shared<const netstorm::client::LanBattleRoutes>(std::vector<std::pair<std::uint32_t,std::uint32_t>>{{0x610001,16799},{0x610002,16801}});
                value.frozen=netstorm::client::modding::FreezeModLanSnapshot({},{}); value.battleId=77;
                if (mode==L"write-mod") {
                    const std::filesystem::path root=NETSTORM_REPOSITORY_ROOT;
                    const netstorm::platform::modding::ModValidationSources validation{ReadText(root/"cpppj/assets/modding/v0/mod-api.js"),ReadText(root/"cpppj/assets/modding/v0/mod-package.js"),ReadText(root/"cpppj/third_party/acorn/acorn.mjs")};
                    const netstorm::platform::modding::ModRuntimeSources runtime{validation.api,ReadText(root/"cpppj/assets/modding/v0/mod-math.js")};
                    netstorm::platform::modding::ModPackageValidator validator(validation);
                    auto package=validator.Validate(ReadText(root/"shared/modding/lan-v1/examples/tcp-probe.nsmod.json"));
                    if (!package.succeeded) throw std::runtime_error("검사 MOD의 실제 정적 검증 실패");
                    value.frozen=netstorm::client::modding::FreezeModLanSnapshot({std::move(package)},runtime); value.seed=5; value.faultedIds.insert("lan.tcp-probe");
                }
                capture=[value] { return value; };
            }
            const auto session=store->NewSession(capture); auto hooks=session->Hooks(*fixture.instance);
            hooks.diagnose=[]{}; hooks.wallSeconds=[] {return 123456.0;}; hooks.localSp=[] {return 1234.75F;}; fixture.Run(hooks);
            const auto result=store->Read();
            const auto expected=mode==L"write-empty" ? netstorm::client::LanRecoveryReadKind::LanEmpty : mode==L"write-mod" ? netstorm::client::LanRecoveryReadKind::LanMods : netstorm::client::LanRecoveryReadKind::Ordinary;
            if (result.kind!=expected) return 4;
            std::filesystem::copy_file(fixture.user.SavedStateFile(),path/L"!state.dat");
            std::filesystem::copy_file(netstorm::client::LanRecoveryStore::MetadataPaths(fixture.user.SavedStateFile())[0],path/L"!state.dat.lan");
            std::cout << static_cast<int>(result.kind) << "\n"; return 0;
        }
        return 2;
    } catch (const std::exception& error) { std::cerr << error.what() << "\n"; return 1; }
}
