// 원본: 00440e00(시작 읽기) ↔ CD 004a9120, 00441790(시작 순서) ↔ CD 004a8b10, 00440f30(저장) ↔ CD 004a9270,
//       00441090/004410f0/004411e0/00441270/00441300/00441470/004414d0/00441520/00441660/00441db0(접근 함수).
// 범위: 설정 읽기 순서·접근 함수·저장할 내용 만들기. 설정 파일 위치 탐색(6개 후보 경로)·작업 폴더 변경·
//       CD 찾기·`*.tarc` 등록·로그 출력은 옮기지 않았다(호출자가 경로와 파일 읽기를 준다).
// 검증: 조회·치환은 Config.cpp의 x86 기대값, 저장·XOR 쓰기는 options-x86.tsv의 두 판본 기대값과 대조한다.
//       시작 순서·접근 함수는 정적 대조와 단위 검사다.
#include "o/ConfigInterface.h"
#include "o/BaseFile.h"
#include "o/OriginalText.h"
#include "o/RawFileName.h"
#include <stdexcept>

// 원본 게임의 규칙과 상태를 옮긴 코드의 네임스페이스다. 이 파일에는 ConfigInterface 형식의 함수 본문이 있다.
namespace netstorm::o {
// 이 파일 안에서만 쓰는 도우미다: ConfigFileNamePart, AppendLocalArgument.
namespace {
// 시작 읽기가 버퍼 앞뒤에 두는 섹션 이름(원본 문자열 00506be4, 00506bc4).
constexpr std::string_view kArgumentsSection = "ARGS";
constexpr std::string_view kEndSection = "END";
// `local.1`~`local.3`을 담는 임시 설정 객체의 이름(원본 "local").
constexpr std::string_view kLocalObjectName = "local";

// 원본 FUN_00459b20(경로, 1): 마지막 `\` 또는 `:` 뒤의 파일 이름. `/`도 받는 것은 새 확장이다.
std::string_view ConfigFileNamePart(std::string_view path) {
    const auto separator = path.find_last_of("\\:/");
    return separator == std::string_view::npos ? path : path.substr(separator + 1);
}
// 임시 `local` 객체에 `번호="값"` 줄을 넣는다(원본 서식 "1=\"%s\"" 등).
void AppendLocalArgument(Config& local, int number, const std::optional<std::string_view>& argument) {
    if (argument) local.Append(std::to_string(number) + "=\"" + std::string(*argument) + "\"");
}
}

// CRT의 "C" 로케일 isspace 뒤에 부호와 숫자를 읽는다. 곱셈·덧셈은 부호 없는 32비트로 감아 계산한다.
std::int32_t ConfigParseLong(std::string_view text) {
    std::size_t pos = 0;
    // 앞의 공백류(공백, \t, \n, \v, \f, \r)를 건너뛴다.
    while (pos < text.size() && (text[pos] == ' ' || (text[pos] >= '\t' && text[pos] <= '\r'))) ++pos;
    bool negative = false;
    if (pos < text.size() && (text[pos] == '-' || text[pos] == '+')) negative = text[pos++] == '-';
    std::uint32_t total = 0;
    // 숫자가 아닌 글자에서 멈춘다.
    for (; pos < text.size() && text[pos] >= '0' && text[pos] <= '9'; ++pos)
        total = total * 10u + static_cast<std::uint32_t>(text[pos] - '0');
    return static_cast<std::int32_t>(negative ? 0u - total : total);
}
// 원본은 복사본에서 `;`를 NUL로 바꿔 가며 index번째 조각의 시작을 찾는다.
std::string ConfigListItem(std::string_view list, int index) {
    std::size_t start = 0;
    // 앞 조각을 index개 건너뛴다.
    for (; index > 0; --index) {
        const auto separator = list.find(';', start);
        if (separator == std::string_view::npos) return {};
        start = separator + 1;
    }
    if (index < 0) return {};
    const auto end = list.find(';', start);
    return std::string(list.substr(start, end == std::string_view::npos ? std::string_view::npos : end - start));
}
// 원본 저장은 파일 전체에 키 "mydoghasfleas"를 XOR 한다(0041a620).
std::vector<std::uint8_t> EncodeConfigFile(std::string_view text) {
    auto bytes = EncodeOriginalText(text);
    ApplyXor(bytes);
    return bytes;
}

// 005280ac~005280b8의 CRT 순서와 같다. 멤버는 fort→global→configuration→language 역순으로 반납한다.
ConfigInterface::ConfigInterface(FileReader reader,std::shared_ptr<RawFileName> fileNames,FileSpecQueryHooks fileSpecHooks,ConfigFileLoadHooks fileLoad)
    : reader_(std::move(reader)),fileLoad_(std::move(fileLoad)), fileNames_(std::move(fileNames)),fileSpecHooks_(std::move(fileSpecHooks)),language_(registry_), configuration_(registry_),
      global_(registry_, "global"), fort_(registry_, "fort") {
    // `{@미션.키}`: 원본 00440760은 missionSpec 경로의 미션 스크립트를 임시 객체에 읽는다.
    registry_.loadMission = [this](Config& temporary, std::string_view mission) {
        LoadFile(temporary, PathSpec("missionSpec", mission));
    };
}
// 파일이 없으면 아무것도 더하지 않는다.
void ConfigInterface::LoadFile(Config& config, std::string_view path) {
    // 5차: 사용자 홈에 저장된 같은 설정 파일이 있으면 설치 폴더 대신 그 바이트를 같은 해독 경로(LoadBytes)로 읽는다.
    // 사용자 파일이 없을 때만 아래의 기존 읽기(설치 폴더의 옛 설정 포함)로 이어져 자연스럽게 이관된다.
    if (userFileOverride_) if (const auto userBytes = userFileOverride_(path)) { config.LoadBytes(*userBytes);return; }
    if (fileLoad_.load) { fileLoad_.load(config,path);return; }
    if (!reader_) return;
    if (const auto bytes = reader_(path)) config.LoadBytes(*bytes);
}
// 5차: 사용자 홈 설정 우선 읽기 장치를 교체한다. 설정 읽기 동안에만 호출되므로 동기화는 필요 없다.
void ConfigInterface::SetUserFileOverride(UserFileOverride userFile) { userFileOverride_ = std::move(userFile); }
// @토큰의바깥존재조회는40410의효과이며안쪽40380도자체Probe를수행한다.
void ConfigInterface::AppendConfigArguments(Config& config,std::string_view text) {
    if (!fileLoad_.load) { config.AppendArguments(text,reader_);return; }
    config.AppendArguments(text,{},[this,&config](auto path) { if (!fileLoad_.probe) throw std::logic_error("Config 인자의 실제Probe 장치 미연결");if (fileLoad_.probe(path)) fileLoad_.load(config,path); });
}
// 원본 00440e00. 첫 글자가 `@`인 인자가 나오기 전까지는 인자를 글로 넣고, 그 뒤로는 모두 파일로 읽는다.
void ConfigInterface::Load(std::span<const std::string> arguments) {
    configuration_.Clear();
    configuration_.environmentEnabled = true;
    configuration_.AppendSection(kArgumentsSection);
    bool inlineMode = true;
    // 인자를 받은 순서대로 처리한다.
    for (const auto& argument : arguments) {
        std::string_view path = std::string_view(argument).substr(0,argument.find('\0')); // 원문 C인자의 첫NUL 뒤 물리는 읽지 않는다.
        if (!path.empty() && path.front() == '@') path.remove_prefix(1);
        else if (inlineMode) {
            AppendConfigArguments(configuration_,path);
            continue;
        }
        inlineMode = false;
        if (path.empty()) continue;
        // 파일마다 `[파일이름]` 섹션 줄을 먼저 넣는다. 파일이 없어도 섹션 줄은 남는다.
        if (fileNames_) {
            const FileSpecQuery spec(path,fileSpecHooks_);configuration_.AppendSection(fileNames_->Name(spec.Text()));LoadFile(configuration_,path); //440e00은 이름 한 칸 뒤 파일을 읽고 마지막에 같은 Find 핸들을 반납한다.
        } else { configuration_.AppendSection(ConfigFileNamePart(path));LoadFile(configuration_,path); } // 기존 독립 값형 호출자의 경로 계약이다.
    }
    configuration_.AppendSection(kEndSection);
}
// 원본 00441790이 00440e00에 넘기는 인자 순서 그대로다. demo.cfg는 경로만 만들고 읽지 않는다(원본 그대로).
void ConfigInterface::Startup(const StartupOptions& options) {
    const auto major = std::to_string(options.majorVersion), minor = std::to_string(options.minorVersion);
    std::vector<std::string> arguments{options.commandLine,"MAJOR_VERSION=" + major + ";MINOR_VERSION=" + minor + ";version=\"v" + major + "." + minor + "\";","@"};
    if (fileNames_) {
        const auto makeName=[&](std::string_view file) { //441acd~441bda의각459c60반환을원문지역배열처럼즉시소유복사한다.
            const std::array<FileNamePart,2> parts{{{-2,options.dataPrefix},{-3,file}}};return std::string(fileNames_->Format(parts));
        };
        std::string identityName;const auto identity=std::string_view(options.identity).substr(0,options.identity.find('\0'));
        if (!identity.empty()) { const std::array<FileNamePart,3> parts{{{-2,options.dataPrefix},{-3,identity},{-4,"cfg"}}};identityName=fileNames_->Format(parts); } // 이미선택된IDENTITY/USER가비어있으면이한칸을예약하지않는다.
        const auto optionsName=makeName("options.cfg"),userName=makeName("user.cfg"),devName=makeName("dev.cfg"),setupName=makeName("setup.cfg"); // 원문작성순서는읽기순서와다르다.
        const auto demoName=makeName("demo.cfg");static_cast<void>(demoName); // 원문은지역배열로복사하지만Load인자에넣지않아도같은한칸을소비한다.
        const auto guildName=makeName("guild.cfg");arguments.insert(arguments.end(),{identityName,userName,optionsName,devName,guildName,setupName});
    } else {
        arguments.insert(arguments.end(),{options.identity.empty() ? std::string() : options.dataPrefix+options.identity+".cfg",options.dataPrefix+"user.cfg",options.dataPrefix+"options.cfg",options.dataPrefix+"dev.cfg",options.dataPrefix+"guild.cfg",options.dataPrefix+"setup.cfg"}); // 기존독립값형API의읽기장치이름계약은유지한다.
    }
    Load(arguments);
    Set("InstallDir", options.installDir);
    const auto cdDirectory=options.resolveCdDirectory ? options.resolveCdDirectory(configuration_.Get("CDDir").value_or(std::string{})):options.cdDir; // 설정의 치환된 CDDir을 덮어쓰기 전에 선택 장치에 전달한다.
    Set("CDDir", cdDirectory.empty() ? options.installDir : cdDirectory);
}
// 값이 없으면 빈 문자열을 읽어 0이 된다.
std::int32_t ConfigInterface::GetInt(std::string_view key) {
    return ConfigParseLong(configuration_.Get(key).value_or(std::string()));
}
// 임시 객체는 이 함수가 끝날 때 목록에서 빠진다. 인자가 하나도 없으면 임시 객체의 버퍼는 없다.
std::string ConfigInterface::PathSpec(std::string_view key, std::optional<std::string_view> argument1,
    std::optional<std::string_view> argument2, std::optional<std::string_view> argument3) {
    Config local(registry_, kLocalObjectName);
    AppendLocalArgument(local, 1, argument1);
    AppendLocalArgument(local, 2, argument2);
    AppendLocalArgument(local, 3, argument3);
    return configuration_.Get(key).value_or(std::string());
}
// 원본은 "찾았고 지금 값과 다르다"일 때만 1을 돌려준다.
bool ConfigInterface::ReadInt(std::string_view key, std::int32_t& value) {
    const auto text = configuration_.Get(key);
    if (!text) return false;
    const auto parsed = ConfigParseLong(*text);
    if (parsed == value) return false;
    value = parsed;
    return true;
}
// 문자열 비교는 대소문자를 구분한다(원본의 바이트 비교).
bool ConfigInterface::ReadString(std::string_view key, std::string& value) {
    const auto text = configuration_.Get(key);
    if (!text || *text == value) return false;
    value = *text;
    return true;
}
// 미초기화 scratch도 strcmp처럼 첫 불일치까지만 읽고 앞선 부분 복사를 되돌리지 않는다.
bool ConfigInterface::ReadStringBytes(std::string_view key,std::span<std::uint8_t> value) {
    const auto text=configuration_.Get(key);if (!text) return false;const auto bytes=EncodeOriginalText(*text); //현재 UTF-8 설정값을 기존 원문 BYTE 경계로 옮긴다.
    for (std::size_t index=0;;++index) { //같은 BYTE가 NUL이면 동일하며 끝까지 미리 strlen하지 않는다.
        const auto incoming=index<bytes.size() ? bytes[index]:std::uint8_t{};if (index>=value.size()) throw std::out_of_range("Config 문자열 비교의 실제 목적 물리 부족");if (value[index]!=incoming) break;if (!incoming) return false;
    }
    for (std::size_t index=0;;++index) { //첫 불일치 뒤 원문 strcpy의 BYTE 읽기/쓰기/NUL 종료 순서다.
        const auto incoming=index<bytes.size() ? bytes[index]:std::uint8_t{};if (index>=value.size()) throw std::out_of_range("Config 문자열 복사의 실제 목적 물리 부족");value[index]=incoming;if (!incoming) return true;
    }
}
// 원본 00441470의 지역 변수 초기값은 0이다.
bool ConfigInterface::IntEquals(std::string_view key, std::int32_t expected) {
    std::int32_t value = 0;
    return ReadInt(key, value) && value == expected;
}
// 값을 쓴 뒤 알림을 부른다.
bool ConfigInterface::Set(std::string_view key, std::string_view value) {
    const bool existed = configuration_.Set(key, value);
    if (onChanged) onChanged();
    return existed;
}
// 원본 서식 "%d".
bool ConfigInterface::SetInt(std::string_view key, std::int32_t value) { return Set(key, std::to_string(value)); }
// 경로 지정값과 같은 임시 객체를 쓰되 키 하나가 아니라 글 전체를 치환한다.
std::string ConfigInterface::SubstituteLocal(std::string_view source, std::optional<std::string_view> argument1,
    std::optional<std::string_view> argument2, std::optional<std::string_view> argument3) {
    Config local(registry_, kLocalObjectName);
    AppendLocalArgument(local, 1, argument1);
    AppendLocalArgument(local, 2, argument2);
    AppendLocalArgument(local, 3, argument3);
    return configuration_.Substitute(source);
}
// 언어를 바꿀 때마다 다시 읽는다. 파일이 없으면 용어표는 빈 채로 남는다.
void ConfigInterface::LoadLanguage(std::string_view language) {
    language_.Clear();
    LoadFile(language_, PathSpec("LanguageSpec", language));
}
// 원본은 `[파일이름]` 본문이 서명으로 시작하지 않으면 서명을 먼저 쓰고, 이어서 `[END]` 본문을 쓴다.
std::string ConfigInterface::SaveText(std::string_view fileName) {
    std::string result;
    if (const auto body = configuration_.Section(ConfigFileNamePart(fileName))) {
        if (!body->starts_with(kConfigSignature)) result += kConfigSignature;
        result += *body;
    }
    if (const auto end = configuration_.Section(kEndSection)) result += *end;
    configuration_.changed = false;
    return result;
}
// 파일 이름 섹션과 END 섹션을 원본처럼 이어 쓴다. 파일 접근 자체는 공용 계층 밖에서 제공한다.
void ConfigInterface::SaveFile(std::string_view fileName, const FileWriter& writer) {
    const bool changed = configuration_.changed;
    try {
        const auto bytes = EncodeConfigFile(SaveText(fileName));
        configuration_.changed = changed;
        writer(fileName, bytes);
        configuration_.changed = false;
    } catch (...) {
        configuration_.changed = changed;
        throw;
    }
}
// 전역 설정을 돌려준다.
Config& ConfigInterface::Configuration() { return configuration_; }
// 언어 용어표를 돌려준다.
Config& ConfigInterface::Language() { return language_; }
// 설정 객체 목록을 돌려준다.
ConfigRegistry& ConfigInterface::Registry() { return registry_; }
// 파일 읽기 함수를 돌려준다.
const ConfigInterface::FileReader& ConfigInterface::Reader() const { return reader_; }
}
