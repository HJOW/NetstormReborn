// 실제 C++ 복구 저장소의 읽기와 Native writer 결과를 임시 교차 검사에 제공한다.
#include "client/ClientMain.h"
#include "client/ClientFortGlobals.h"
#include "client/ClientGameplayGlobals.h" // 실제 저장 자료가 복원한 세 꼬리 전역을 관측한다.
#include "client/SavedStateFileWrite.h"
#include "platform/UserDataRoot.h"
#include <algorithm>
#include <array>
#include <cstring>
#include "client/LanRecoveryStore.h"
#include "client/ClientModManager.h"
#include "client/ClientLanRecovery.h"
#include "client/ClientLocalStateGlobals.h"
#include "client/ClientCoreDataGlobals.h"
#include "client/ClientPlayerRecords.h"
#include "client/ClientStaticStrings.h"
#include "client/ClientTimeSource.h"
#include "client/ModLanBattle.h"
#include "platform/ModPackage.h"
#include "platform/ModRuntime.h"
#include <fstream>
#include <iterator>
#include <iostream>
#include <string_view>


// 명시된 임시 출력 안에 실제 Client·Native 저장 writer를 조립하며 창은 열지 않는다.
struct SavedFixture {
    netstorm::platform::UserDataRoot user; // 이 검사만 사용하는 임시 사용자 경로다.
    std::unique_ptr<netstorm::client::Client> instance; // 실제 Native 저장 writer가 빌리는 Client다.
    std::array<std::uint8_t,9*180> players{}; // 원본 writer가 읽는 Player 아홉 행이다.
    std::array<std::uint8_t,64> handle{}, previous{}; // 현재 이름과 원본 이전 이름 버퍼다.
    std::uint32_t restoreOwner=0,restoreSubscriber=0; // writer가 기록하는 복원 owner와 구독자다.
    double loginEnd=0; // 원본 마지막 저장 DWORD를 결정하는 로그인 시각이다.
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

// 같은 저장소의 고정 신뢰 파일로 검증과 실행 자료를 만든다. 사용자 MOD는 실행하지 않는다.
netstorm::client::modding::ClientModSources TrustedSources() {
    const std::filesystem::path root=NETSTORM_REPOSITORY_ROOT;
    netstorm::platform::modding::ModValidationSources validation{ReadText(root/"cpppj/assets/modding/v0/mod-api.js"),ReadText(root/"cpppj/assets/modding/v0/mod-package.js"),ReadText(root/"cpppj/third_party/acorn/acorn.mjs")};
    netstorm::platform::modding::ModRuntimeSources runtime{validation.api,ReadText(root/"cpppj/assets/modding/v0/mod-math.js")};
    return {std::move(validation),std::move(runtime)};
}

// 값 사본을 한 줄의 소문자 hex로 내보내며 빈 값은 구별 가능한 대시다.
void PrintHex(const std::vector<std::uint8_t>& bytes) {
    constexpr char digits[]="0123456789abcdef"; // 각 BYTE를 표현할 소문자 16진수 표다.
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
        if (mode.starts_with(L"client-")) {
            netstorm::platform::UserDataRoot user(path);
            netstorm::client::ClientOptions options; options.gameDirectory=path/L"install"; options.noAudio=true; options.userData=user; options.forceModsOff=(mode==L"client-mod-forced");
            netstorm::client::Client client(std::move(options));
            client.PlayerRecords()->Initialize([](auto,auto){});
            client.LocalStateGlobals()->RestoreOwner()=7; client.LocalStateGlobals()->RestoreSubscriber()=0x98765432U;
            const auto beforeSpan=client.PlayerRecords()->Records(); const std::vector<std::uint8_t> before(beforeSpan.begin(),beforeSpan.end());
            const auto beforeCoreSpan=client.CoreDataGlobals()->Records(); const std::vector<std::uint8_t> beforeCore(beforeCoreSpan.begin(),beforeCoreSpan.end());
            const auto beforeIndex=client.StaticStrings()->FileNames().Index();
            const auto sources=TrustedSources(); unsigned loads=0;
            netstorm::client::ClientLanRecovery recovery(client,[&] {++loads; return sources;});
            auto routes=std::make_shared<const netstorm::client::LanBattleRoutes>(std::vector<std::pair<std::uint32_t,std::uint32_t>>{{0x610001,16799},{0x610002,mode==L"client-empty-routes" ? 16802U : 16801U}});
            auto battle=mode==L"client-empty-battle" ? 88U : 77U; // 합성 사례는 기존 입력을 유지하고 실제 장면은 저장된 선언을 사용한다.
            const bool captured=mode==L"client-captured" || mode==L"client-captured-wrong"; // 실제 세 창 fixture의 정상/잘못된 전투 ID 검사다.
            if(captured) {
                const auto record=std::make_shared<netstorm::client::LanRecoveryStore>(user.SavedStateFile())->Read(); // 실제 전체 파일·digest를 기존 저장소로 먼저 검증한다.
                if(record.kind!=netstorm::client::LanRecoveryReadKind::LanEmpty) throw std::runtime_error("실제 C++ 빈 MOD LAN 자료가 필요함");
                const auto capsule=netstorm::client::DecodeLanRecoveryCapsule(record.capsule,sources.validation,sources.runtime); // 기록된 실제 세 경로/전투 ID이며 실행 성공값을 주입하지 않는다.
                routes=capsule.routes; battle=mode==L"client-captured-wrong" ? (capsule.battleId==1 ? 2U:1U):capsule.battleId;
            }
            std::shared_ptr<netstorm::client::modding::ModLanBattle> current;
            if (mode.starts_with(L"client-mod-") && mode!=L"client-mod-noexpected" && mode!=L"client-mod-forced") {
                const auto store=std::make_shared<netstorm::client::LanRecoveryStore>(user.SavedStateFile());
                const auto record=store->Read(); const auto capsule=netstorm::client::DecodeLanRecoveryCapsule(record.capsule,sources.validation,sources.runtime);
                const auto frozen=mode==L"client-mod-config" ? netstorm::client::modding::FreezeModLanSnapshot({},{}) : capsule.frozen;
                current=std::make_shared<netstorm::client::modding::ModLanBattle>(frozen,mode==L"client-mod-battle" ? 88U : 77U,false,mode==L"client-mod-seed" ? capsule.seed+1U : capsule.seed);
            }
            if (mode==L"client-mod-fixed") netstorm::client::EnableFixedClientTime({16}); // 제품 고정 시각 정책의 실제 거절을 선택한다.
            const auto value=recovery.ReadSaved(current,battle,routes);
            if (mode==L"client-mod-fixed") netstorm::client::DisableFixedClientTimeForTests();
            const auto after=client.PlayerRecords()->Records(), afterCore=client.CoreDataGlobals()->Records(); const bool unchanged=std::equal(before.begin(),before.end(),after.begin(),after.end()) && std::equal(beforeCore.begin(),beforeCore.end(),afterCore.begin(),afterCore.end()) && client.LocalStateGlobals()->RestoreOwner()==7 && client.LocalStateGlobals()->RestoreSubscriber()==0x98765432U && client.StaticStrings()->FileNames().Index()==beforeIndex;
            const bool rejected=recovery.Rejected(), prepared=recovery.Prepared().has_value(), first=recovery.TakeFailure().has_value(), second=recovery.TakeFailure().has_value();
            std::cout << value << ' ' << rejected << ' ' << prepared << ' ' << client.LocalStateGlobals()->RestoreOwner() << ' ' << client.LocalStateGlobals()->RestoreSubscriber() << ' ' << unchanged << ' ' << (loads>0) << ' ' << first << ' ' << second << ' ' << client.StaticStrings()->FileNames().Index();
            if (prepared) { // 검증해 실제로 게시한 전투 사본만 값으로 출력한다.
                const auto& saved=*recovery.Prepared();
                std::cout << ' ' << saved.battleId << ' ' << saved.seed << ' ' << saved.frozen->packages.size() << ' ' << saved.faultedIds.size() << ' ' << saved.frozen->config.sha256 << ' ' << saved.routes->Find(0x610001).value_or(0) << ' ' << saved.routes->Find(0x610002).value_or(0) << ' ';
                if (saved.faultedIds.empty()) std::cout << '-'; else { bool firstId=true; for (const auto& id:saved.faultedIds) { if (!firstId) std::cout << ','; std::cout << id; firstId=false; } } // 정렬된 실제 오류 ID를 비교한다.
            } else std::cout << " 0 0 0 0 - 0 0 -";
            std::cout << ' '; PrintHex(std::vector<std::uint8_t>(after.begin(),after.end())); std::cout << ' '; PrintHex(std::vector<std::uint8_t>(afterCore.begin(),afterCore.end()));
            if(captured) {
                std::cout << ' ' << client.GameplayGlobals()->GameAux()->SpellCount() << ' ' << client.LocalStateGlobals()->SourceType() << ' ' << client.LocalStateGlobals()->GameTicks(); // 세 직접 read 대상 DWORD의 원시 값을 출력한다.
                std::cout << ' ' << (prepared ? recovery.Prepared()->routes->Find(0x610003).value_or(0):0) << ' ' << (client.FortGlobals()->Pending().empty() ? "-":std::string(client.FortGlobals()->Pending())); // 세 번째 광고 경로와 실제 pending 이름도 비교한다.
                const auto previous=client.LocalStateGlobals()->PreviousHandle();const auto end=std::find(previous.begin(),previous.end(),0); // 이전 handle은 원문 문자열의 NUL 앞 의미 있는 접두다.
                std::cout << ' ';PrintHex(std::vector<std::uint8_t>(previous.begin(),end));
            }
            std::cout << "\n"; return 0;
        }
        if (mode==L"write-empty" || mode==L"write-mod" || mode==L"write-mod-zero" || mode==L"write-ordinary") {
            if (!std::filesystem::is_directory(path) || !std::filesystem::is_empty(path)) return 3; // 기존 파일이 있는 경로는 생성 전에 거절한다.
            SavedFixture fixture(path/L"cpp-profile");
            const auto store=std::make_shared<netstorm::client::LanRecoveryStore>(fixture.user.SavedStateFile());
            netstorm::client::LanRecoveryCapture capture;
            if (mode==L"write-empty" || mode==L"write-mod" || mode==L"write-mod-zero") {
                netstorm::client::LanRecoveryCapsule value;
                value.routes=std::make_shared<const netstorm::client::LanBattleRoutes>(std::vector<std::pair<std::uint32_t,std::uint32_t>>{{0x610001,16799},{0x610002,16801}});
                value.frozen=netstorm::client::modding::FreezeModLanSnapshot({},{}); value.battleId=77;
                if (mode==L"write-mod" || mode==L"write-mod-zero") {
                    const std::filesystem::path root=NETSTORM_REPOSITORY_ROOT;
                    const netstorm::platform::modding::ModValidationSources validation{ReadText(root/"cpppj/assets/modding/v0/mod-api.js"),ReadText(root/"cpppj/assets/modding/v0/mod-package.js"),ReadText(root/"cpppj/third_party/acorn/acorn.mjs")};
                    const netstorm::platform::modding::ModRuntimeSources runtime{validation.api,ReadText(root/"cpppj/assets/modding/v0/mod-math.js")};
                    netstorm::platform::modding::ModPackageValidator validator(validation);
                    auto package=validator.Validate(ReadText(root/"shared/modding/lan-v1/examples/tcp-probe.nsmod.json"));
                    if (!package.succeeded) throw std::runtime_error("검사 MOD의 실제 정적 검증 실패");
                    value.frozen=netstorm::client::modding::FreezeModLanSnapshot({std::move(package)},runtime); value.seed=mode==L"write-mod-zero" ? 0U : 5U; value.faultedIds.insert("lan.tcp-probe");
                }
                capture=[value] { return value; };
            }
            const auto session=store->NewSession(capture); auto hooks=session->Hooks(*fixture.instance);
            hooks.diagnose=[]{}; hooks.wallSeconds=[] {return 123456.0;}; hooks.localSp=[] {return 1234.75F;}; fixture.Run(hooks);
            const auto result=store->Read();
            const auto expected=mode==L"write-empty" ? netstorm::client::LanRecoveryReadKind::LanEmpty : (mode==L"write-mod" || mode==L"write-mod-zero") ? netstorm::client::LanRecoveryReadKind::LanMods : netstorm::client::LanRecoveryReadKind::Ordinary;
            if (result.kind!=expected) return 4;
            std::filesystem::copy_file(fixture.user.SavedStateFile(),path/L"!state.dat");
            std::filesystem::copy_file(netstorm::client::LanRecoveryStore::MetadataPaths(fixture.user.SavedStateFile())[0],path/L"!state.dat.lan");
            std::cout << static_cast<int>(result.kind) << "\n"; return 0;
        }
        return 2;
    } catch (const std::exception& error) { std::cerr << error.what() << "\n"; return 1; }
}
