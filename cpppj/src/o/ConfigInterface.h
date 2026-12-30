// 원본 Configinterface.cpp: 언어 용어표·전역 설정·장기 global/fort 설정과 접근 함수.
// 전역 변수 대신 객체 하나로 묶는다. 근거·검증 범위: docs/exe/cpp-config-reconstruction.md
#pragma once
#include "o/Config.h"
#include "o/FileSpecQuery.h"
#include <cstdint>
#include <functional>
#include <memory>
#include <optional>
#include <span>
#include <string>
#include <string_view>
#include <vector>

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 ConfigFileLoadHooks, ConfigInterface, StartupOptions 형식이 있다.
namespace netstorm::o {
class RawFileName; // 실제 Client/VFS의 같은 이름 반환 고리를 선택적으로 공유한다.
// 원본 CRT atol(MSVC): 앞 공백·부호·숫자만 읽고 넘침은 검사하지 않는다(32비트로 감긴다).
std::int32_t ConfigParseLong(std::string_view text);
// 원본 FUN_004411e0 ↔ CD 004a9560: `;`로 나눈 목록의 index번째 항목. 범위를 벗어나면 빈 문자열.
std::string ConfigListItem(std::string_view list, int index);
// SaveText가 정한 평문을 Windows-1252로 되돌려 XOR한다. 서명·BOM을 추가하지 않는다.
std::vector<std::uint8_t> EncodeConfigFile(std::string_view text);

struct ConfigFileLoadHooks { // 실제Native Config만파일존재/40380을명시하며공유Fort reader와분리한다.
    std::function<std::uint32_t(std::string_view)> probe; //40410의@파일사전조회이며40380안쪽존재조회와별개다.
    std::function<void(Config&,std::string_view)> load; //실제40380의할당/해독/Append복귀후free를수행한다.
};

// 언어·프로그램 설정 조회를 공통 저장소에 연결하는 인터페이스이다.
class ConfigInterface {
public:
    // 게임 경로 표기(`d\options.cfg`, `\D\config.english`)의 파일을 읽는다. 없으면 빈 값.
    using FileReader = std::function<std::optional<std::vector<std::uint8_t>>(std::string_view)>;
    // 원본 저장의 파일 쓰기 경계. 경로와 완성된 바이트를 호출자가 디스크에 쓴다.
    using FileWriter = std::function<void(std::string_view, std::span<const std::uint8_t>)>;

    // 시작 순서(원본 FUN_00441790 ↔ CD 004a8b10의 설정 부분)에 필요한 값.
    struct StartupOptions {
        std::string commandLine;      // 실행 인자(원본 param_2). `키=값;키=값` 꼴.
        // majorVersion: 주 버전.
        int majorVersion{};           // MAJOR_VERSION
        // minorVersion: 부 버전.
        int minorVersion{};           // MINOR_VERSION
        std::string dataPrefix{"d\\"}; // 설정 파일이 있는 폴더(원본은 setup.cfg를 찾은 위치로 정한다).
        std::string identity;         // 환경 변수 IDENTITY 또는 USER. 비어 있으면 그 파일은 건너뛴다.
        std::string installDir;       // InstallDir에 쓸 값(원본은 데이터 폴더의 상위 폴더).
        std::string cdDir;            // CDDir에 쓸 값(원본은 CD를 찾지 못하면 InstallDir과 같다).
        std::function<std::string(std::string_view)> resolveCdDirectory; // 클론 CD 호환: 설정을 모두 읽은 뒤 현재 CDDir을 검증하여 보조 자료 경로를 확정한다. 미지정 시 원문 시작 규칙을 유지한다.
    };

    // 원본 CRT 순서대로 language→configuration→global→fort를 같은 Registry에 등록한다(004fc8c0~004fc920).
    explicit ConfigInterface(FileReader reader,std::shared_ptr<RawFileName> fileNames={},FileSpecQueryHooks fileSpecHooks={},ConfigFileLoadHooks fileLoad={}); // 실제 Client는 같은 고리를 보유하고 독립 값형 호출은 기존 계약을 유지한다.

    // 원본 FUN_00440e00 ↔ CD 004a9120: `[ARGS]`, 인자(첫 `@` 인자 전까지는 글, 그 뒤는 파일), `[END]`.
    void Load(std::span<const std::string> arguments);
    // 원본 FUN_00441790의 설정 부분: 버전 → 사용자별 → user → options → dev → guild → setup 순으로 읽고
    // InstallDir·CDDir을 쓴다.
    void Startup(const StartupOptions& options);

    // 원본 FUN_00441090 ↔ CD 004a9400: 치환한 값을 정수로. 없으면 0.
    std::int32_t GetInt(std::string_view key);
    // 원본 FUN_004410f0 ↔ CD 004a9460: `local.1`~`local.3`에 인자를 넣고 키를 조회한다(경로 지정값).
    std::string PathSpec(std::string_view key, std::optional<std::string_view> argument1 = std::nullopt,
        std::optional<std::string_view> argument2 = std::nullopt, std::optional<std::string_view> argument3 = std::nullopt);
    // 원본 FUN_00441270: 키가 있고 값이 지금 값과 다르면 바꾸고 참. 설정으로 기본값을 덮어쓸 때 쓴다.
    bool ReadInt(std::string_view key, std::int32_t& value);
    // 원본 FUN_00441300 ↔ CD 004a96e0: 문자열판. 키가 있고 값이 다르면 바꾸고 참.
    bool ReadString(std::string_view key, std::string& value);
    bool ReadStringBytes(std::string_view key,std::span<std::uint8_t> value); //00441300의 실제 C문자열 목적 버퍼다. 키 부재면 목적을 읽지 않고 첫 다른 BYTE 뒤만 NUL까지 복사한다.
    // 원본 FUN_00441470 ↔ CD 004a98d0: 0에서 시작해 ReadInt가 값을 바꿨고 그 값이 expected면 참.
    // 그래서 expected가 0이면 항상 거짓이다(원본 그대로).
    bool IntEquals(std::string_view key, std::int32_t expected);
    // 원본 FUN_004414d0 ↔ CD 004a9930: 값을 쓰고 변경 알림을 부른다. 이전에 있었으면 참.
    bool Set(std::string_view key, std::string_view value);
    // 원본 FUN_00441520 ↔ CD 004a9980: 정수를 "%d"로 써서 Set.
    bool SetInt(std::string_view key, std::int32_t value);
    // 원본 FUN_00441660/00441740 ↔ CD 004a9ae0/004a9bd0: `local.1`~`local.3`을 넣고 글 전체를 치환한다.
    std::string SubstituteLocal(std::string_view source, std::optional<std::string_view> argument1 = std::nullopt,
        std::optional<std::string_view> argument2 = std::nullopt, std::optional<std::string_view> argument3 = std::nullopt);
    // 원본 FUN_00441db0 ↔ CD 004a93d0: 용어표를 비우고 `LanguageSpec` 경로의 파일을 읽는다.
    void LoadLanguage(std::string_view language);
    // 원본 FUN_00440f30 ↔ CD 004a9270: `[파일이름]` 섹션과 `[END]` 섹션을 이어 저장할 평문을 만든다.
    // 파일 본문이 있고 서명이 없으면 붙인다. 변경 표시를 끈다. 파일 쓰기는 SaveFile에서 한다.
    std::string SaveText(std::string_view fileName);
    // 원본 00440f30: 저장 바이트를 쓰고 변경 표시를 끈다. 쓰기 실패 시 이전 변경 표시를 보존한다.
    void SaveFile(std::string_view fileName, const FileWriter& writer);

    // 원본 DAT_00558dd0: 값을 쓸 때마다 부르는 알림.
    std::function<void()> onChanged;
    // 전역 설정(theConfiguration).
    Config& Configuration();
    // 언어 용어표.
    Config& Language();
    // 설정 객체 목록.
    ConfigRegistry& Registry();
    // 파일 읽기 함수. 미션 스크립트처럼 다른 설정 객체에 파일을 읽어 넣을 때 쓴다.
    const FileReader& Reader() const;
    void LoadFile(Config& config,std::string_view path); //40380명시입구다.Native장치가없으면기존reader를사용하며Fort/Editor의Reader()는바꾸지않는다.
    // 5차: 설치 폴더 대신 사용자 홈(Saved Games\Netstorm)에 저장된 설정 파일(options.cfg)을 먼저 읽게 하는 호환 장치다.
    // 경로(원문 FileSpec 결과 문자열)를 받아 사용자 파일의 원본 바이트를 돌려주며, 없으면 빈 값이어서 기존 설치 파일 읽기로 이어진다(기존 설치 설정 이관).
    using UserFileOverride = std::function<std::optional<std::vector<std::uint8_t>>(std::string_view)>;
    // 사용자 파일 우선 읽기 장치를 설치한다. 빈 함수를 주면 해제하며 설치하지 않으면 기존 동작(설치 폴더만 읽기)이다.
    void SetUserFileOverride(UserFileOverride userFile);
    void AppendConfigArguments(Config& config,std::string_view text); //40410의@외부Probe뒤같은40380을호출한다.기본값형FileReader에는기존한번읽기를유지한다.
private:

    // registry_: 설정 객체나 등록 대상을 조회하는 등록부.
    ConfigRegistry registry_;
    // reader_: 설정·파일 내용을 읽는 공급자.
    FileReader reader_;
    ConfigFileLoadHooks fileLoad_; //실제Config파일전용장치이며Reader()의snapshot/namespace를대체하지않는다.
    UserFileOverride userFileOverride_; // 5차의 사용자 홈 설정 우선 읽기 장치이며 미설치면 기존 읽기 경로를 그대로 쓴다.
    std::shared_ptr<RawFileName> fileNames_; // 원문 Load의 파일명 getter가 실제 VFS와 같은10칸을 사용한다.
    FileSpecQueryHooks fileSpecHooks_; // 실제 Windows 또는 명시 검색 장치를 현재 파일 읽기 동안 유지한다.
    // language_: 원본 설정 객체(0x18바이트): +0 버퍼, +8 환경 변수 허용, +0xc "이름.", +0x10 이름 길이, +0x14 변경 표시 (Config).
    Config language_;
    // configuration_: 현재 언어와 실행 설정을 조회하는 인터페이스.
    Config configuration_;
    // global_: 004fc900이 만든00558e40의 장기 "global." 객체이며 전역 루트와 다른 버퍼를 소유한다.
    Config global_;
    // fort_: 004fc920이 만든00558e58의 장기 "fort." 객체이며 Session 교체보다 오래 살아 현재 Fort 설정을 보존한다.
    Config fort_;
};
}
