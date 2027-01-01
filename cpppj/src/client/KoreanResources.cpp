// 한국어 번역표와 일반/굵은 외부 글꼴 파일 탐색 구현이다.
#include "client/KoreanResources.h"
#include "client/KoreanFontSettings.h" // 런타임·배포가 같은 JSON에서 생성한 글꼴 파일명 상수를 사용한다.
#include "o/BaseFile.h"
#include "o/OriginalText.h"
#include <array>
#include <algorithm>
#include <fstream>
#include <iterator>

namespace netstorm::client { // 클론 데이터 파일 탐색이다.
// 시작 폴더 목록을 만든다. 각 시작점에서 위로 올라가며 이미 포함한 폴더는 건너뛰어 가까운 순서를 유지한다.
std::vector<std::filesystem::path> CloneDataRoots(const std::filesystem::path& gameDirectory, const std::filesystem::path& executableDirectory, int maxLevels) {
    std::vector<std::filesystem::path> roots;
    for (const auto& start : {executableDirectory, gameDirectory}) { // 실행 파일 위치를 게임 폴더보다 먼저 본다(배포판은 exe 옆에 데이터를 둔다).
        auto current = start;
        for (int level = 0; level <= maxLevels && !current.empty(); ++level) { // 위로 한 단계씩 올라간다.
            if (std::find(roots.begin(), roots.end(), current) == roots.end()) roots.push_back(current);
            const auto parent = current.parent_path();
            if (parent == current) break; // 루트에 도달하면 멈춘다.
            current = parent;
        }
    }
    return roots;
}
// 일반/굵은 글꼴을 정확한 파일명으로 고른다. 다른 글꼴의 구버전이나 이름순으로 대체하지 않는다.
std::filesystem::path FindKoreanFontFile(const std::vector<std::filesystem::path>& roots, bool bold) {
    for (const auto& root : roots) { // 가까운 폴더의 fonts를 먼저 본다.
        std::error_code error;
        const auto file = root / "fonts" / (bold ? kKoreanFontBoldFile : kKoreanFontRegularFile);
        if (std::filesystem::is_regular_file(file, error)) return file;
    }
    return {};
}
// 일본어 Noto Sans JP는 기존의 이름순 마지막(NotoSansJP*.ttf) 탐색 규칙을 유지한다.
std::filesystem::path FindJapaneseFontFile(const std::vector<std::filesystem::path>& roots) {
    for (const auto& root : roots) { // 가까운 폴더의 fonts를 먼저 본다.
        std::error_code error;const auto directory = root / "fonts";
        if (!std::filesystem::is_directory(directory, error)) continue;
        std::filesystem::path newest;
        // 디렉터리의 NotoSansJP 글꼴 파일 중 이름이 가장 뒤인 것을 고른다.
        for (const auto& entry : std::filesystem::directory_iterator(directory, error)) {
            const auto name = entry.path().filename().string();
            if (name.starts_with("NotoSansJP") && entry.path().extension() == ".ttf" && entry.path() > newest) newest = entry.path();
        }
        if (!newest.empty()) return newest;
    }
    return {};
}
// 11차 일본어: 언어 이름별 번역표(lang/<이름>/xlat.<이름> 등)를 읽는다. 한국어 함수와 같은 규칙이며 BOM을 제거한다.
std::optional<std::string> ReadLanguageTranslationFile(const std::vector<std::filesystem::path>& roots, std::string_view languageName) {
    const std::string file = "xlat." + std::string(languageName), name(languageName);
    const std::filesystem::path relatives[] = {std::filesystem::path("lang") / name / file, std::filesystem::path("lang") / file, std::filesystem::path("assets") / "lang" / name / file};
    // 루트와 상대 경로 후보를 차례로 돌며 언어 번역표 파일을 찾아 읽는다.
    for (const auto& root : roots) for (const auto& relative : relatives) {
        std::error_code error;const auto path = root / relative;
        if (!std::filesystem::is_regular_file(path, error)) continue;
        std::ifstream stream(path, std::ios::binary);if (!stream) continue;
        std::string text((std::istreambuf_iterator<char>(stream)), std::istreambuf_iterator<char>());
        if (text.starts_with("\xEF\xBB\xBF")) text.erase(0, 3);
        return text;
    }
    return std::nullopt;
}
// 번역표는 UTF-8 텍스트이며 BOM이 있으면 제거해 첫 줄의 구분 문자가 줄 첫 글자가 되게 한다.
std::optional<std::string> ReadKoreanTranslationFile(const std::vector<std::filesystem::path>& roots) {
    const std::filesystem::path relatives[] = {std::filesystem::path("lang") / "korean" / "xlat.korean", std::filesystem::path("lang") / "xlat.korean", std::filesystem::path("assets") / "lang" / "korean" / "xlat.korean"};
    for (const auto& root : roots) for (const auto& relative : relatives) { // 가까운 폴더, 같은 폴더 안에서는 배포 위치 우선이다.
        std::error_code error;
        const auto path = root / relative;
        if (!std::filesystem::is_regular_file(path, error)) continue;
        std::ifstream stream(path, std::ios::binary);
        if (!stream) continue;
        std::string text((std::istreambuf_iterator<char>(stream)), std::istreambuf_iterator<char>());
        if (text.starts_with("\xEF\xBB\xBF")) text.erase(0, 3); // UTF-8 BOM 제거다.
        return text;
    }
    return std::nullopt;
}
}

namespace netstorm::client { // 언어번들은원문자료/사용자맵과다른읽기전용namespace다.
namespace { // 고정공식본문목록과논리이름검사만공유한다.
constexpr std::array<std::string_view,43> kBuiltinKoreanNames{{
    "tell.korean",
    "help.korean",
    "config.korean",
    "offical1.korean",
    "offical2.korean",
    "offical2sep.korean",
    "offical3.korean",
    "offical4.korean",
    "offical5.korean",
    "offical5sep.korean",
    "offical6.korean",
    "tutorial1.korean",
    "tutorial2.korean",
    "tutorial3.korean",
    "tutorial4.korean",
    "tutorial5.korean",
    "tutorial6.korean",
    "bc1menu76.korean",
    "bc2bridging76.korean",
    "bc3acid_bar76.korean",
    "bc4bow_rush76.korean",
    "bc5walkers76.korean",
    "bc6mows76.korean",
    "bc7sun_bars76.korean",
    "bc8fury76.korean",
    "bc9ssun_bars76.korean",
    "thewarbegins.korean",
    "masterofwhirligigs.korean",
    "savetheisland.korean",
    "fragilefortune.korean",
    "thunderingpower.korean",
    "dissolvedalliance.korean",
    "thenoose.korean",
    "rainvsrain.korean",
    "runforit.korean",
    "guardmyback.korean",
    "surrounded.korean",
    "breakingthrough.korean",
    "totherescue.korean",
    "vicious.korean",
    "enemyterritory.korean",
    "finalconfrontation.korean",
    "demostormrages.korean",
}}; // 원문대본의공통11/공식32고유파일만허용한다. xlat은기존별도표로읽는다.
// 드라이브/UNC/상위이동/다른디렉터리를거부하고한국어·일본어의공식basename만검사한다.
std::optional<std::string> KoreanLeaf(std::string_view input,bool wildcard) {
    auto text=std::string(input.substr(0,input.find('\0')));std::replace(text.begin(),text.end(),'\\','/');text=o::AsciiLower(text);
    if (text.empty() || text.starts_with("//") || text.find(':')!=text.npos) return {};
    if (text.front()=='/') text.erase(0,1);if (!text.starts_with("d/")) return {};text.erase(0,2);
    if (text.empty() || text.find('/')!=text.npos || text=="." || text=="..") return {};
    const auto dot=text.find_last_of('.'); // 공식 언어 확장자만 바꾸고 사용자 맵 이름은 기존 허용목록으로 검사한다.
    if (dot==text.npos) return {};
    const auto language=text.substr(dot+1); // 본문과 설정이 공유하는 원문 언어 이름이다.
    if (language!="korean" && language!="japanese" && language!="german" && language!="french" && language!="spanish") return {};
    if (!wildcard && text.find_first_of("*?")!=text.npos) return {};
    const auto canonical=text.substr(0,dot)+".korean"; // 같은43개허용목록을공유하되실제요청의확장자는보존한다.
    if (!wildcard && std::find(kBuiltinKoreanNames.begin(),kBuiltinKoreanNames.end(),canonical)==kBuiltinKoreanNames.end()) return {};
    return text;
}
// 아카이브FileFinder와같은ASCII와일드카드만비교하며경로는이미고정된한디렉터리다.
bool KoreanMatches(std::string_view name,std::string_view mask) {
    std::size_t n{},m{},star=std::string_view::npos,retry{}; // 마지막별표에서늘릴소비위치만기억한다.
    while (n<name.size()) { if (m<mask.size() && (mask[m]=='?' || mask[m]==name[n])) { ++m;++n; }else if (m<mask.size() && mask[m]=='*') { star=m++;retry=n; }else if (star!=std::string_view::npos) { m=star+1;n=++retry; }else return false; } // 원문목록순서를정렬하지않는다.
    // 이름을 다 맞춘 뒤 남은 별표를 건너뛰어 패턴이 끝났는지 확인한다.
    while (m<mask.size() && mask[m]=='*') ++m;return m==mask.size();
}
// 열거된논리이름의확장자만제외한마지막요소로중복을판정한다.
std::string KoreanStem(std::string_view path) {
    const auto separator=path.find_last_of("\\/");auto name=o::AsciiLower(path.substr(separator==path.npos ? 0:separator+1));const auto dot=name.find_last_of('.');if (dot!=name.npos) name.resize(dot);return name;
}
}
// 공식 대본 목록에서 메뉴와 도움말을 뺀 나머지가 미션이다.
bool IsOfficialMissionName(std::string_view name) {
    const auto lower=o::AsciiLower(name.substr(0,name.find('\0')));if (lower.starts_with("keepisland")) return true;for (const auto menu:{"offical","tell","help","config"}) if (lower.starts_with(menu)) return false; // 메뉴 대본은 미션 이름이 아니다.
    return std::find(kBuiltinKoreanNames.begin(),kBuiltinKoreanNames.end(),lower+".korean")!=kBuiltinKoreanNames.end();
}
// Twisted Tide 자료 이름이면 공식 번들에서 실제 파일 경로를 찾아 돌려준다.
std::optional<std::filesystem::path> FindKeepIslandFile(const o::BaseFileSystem& files,const std::vector<std::filesystem::path>& roots,std::string_view name) {
    auto text=o::AsciiLower(name.substr(0,name.find('\0')));std::replace(text.begin(),text.end(),'\\','/');if (text.starts_with('/')) text.erase(0,1);if (!text.starts_with("d/keepisland")) return {};text.erase(0,2);
    std::filesystem::path relative; // 저장소에서의 자리다.
    if (text=="keepislandstages.json") relative="stages.json";
    else if (text=="keepislandendless.json") relative="endless.json"; // 무한 모드의 자료다. (2027-01-01 CP1612)
    else {
        const auto dot=text.find('.');const auto stem=text.substr(0,dot),language=dot==text.npos ? std::string() : text.substr(dot+1); // 목록 대본 하나와 스테이지 일곱 개만 받는다.
        const bool known=stem=="keepisland" || (stem.size()==11 && stem.back()>='1' && stem.back()<='7');if (!known) return {};
        for (const auto* item:{"english","korean","japanese","german","french","spanish"}) if (language==item) relative=std::filesystem::path(language)/((stem=="keepisland" ? std::string("KeepIsland") : "KeepIsland"+stem.substr(10))+"."+language); // 파일 이름의 대소문자는 저장소와 같게 만든다.
        if (relative.empty()) return {};
    }
    if (files.ProbeExact(name)) return {}; // 배포판의 게임 데이터가 먼저다.
    for (const auto& root:roots) { const auto candidate=root/"assets"/"keep-your-island"/relative;std::error_code error;if (std::filesystem::is_regular_file(candidate,error)) return std::filesystem::absolute(candidate).lexically_normal(); } // 가까운 폴더부터 찾는다.
    return {};
}
// 요청한 언어의 공식 번들 파일 경로를 돌려주며 해당이 없으면 비어 있다.
std::optional<std::filesystem::path> FindBuiltinKoreanFile(const o::BaseFileSystem& files,const std::vector<std::filesystem::path>& roots,std::string_view name) {
    if (auto island=FindKeepIslandFile(files,roots,name)) return island; // 21차 캠페인의 자료는 언어별 본문 43개와 따로 찾는다.
    const auto leaf=KoreanLeaf(name,false);if (!leaf) return {};
    const auto language=leaf->substr(leaf->find_last_of('.')+1); // 실제 요청 언어로 번들 namespace를 고른다.
    const bool european=language=="german" || language=="french" || language=="spanish"; // 원본 유럽어 아카이브의 시험 자료보다 검증 번들이 우선한다.
    if (!european && files.ProbeExact(name)) return {}; // 기존 한국어/일본어 정확 파일의 우선순위는 보존한다.
    for (const auto& root:roots) for (const auto& prefix:{std::filesystem::path("lang")/language/"d",std::filesystem::path("assets")/"lang"/language/"d"}) { // 가까운배포번들다음개발저장소를읽기만한다.
        const auto candidate=root/prefix/(*leaf);std::error_code error;if (std::filesystem::is_regular_file(candidate,error)) return std::filesystem::absolute(candidate).lexically_normal();
    }
    return {};
}
// 공식 번역 파일이 있으면 그것을, 없으면 원본 파일 시스템에서 바이트를 읽는다.
std::optional<std::vector<std::uint8_t>> ReadLocalizedGameFile(const o::BaseFileSystem& files,const std::vector<std::filesystem::path>& roots,std::string_view name) {
    if (const auto path=FindBuiltinKoreanFile(files,roots,name)) return o::ReadFileBytes(*path);return files.TryRead(name); // BOM/AI/SP설정은바꾸지않으며부재영어대체도기존VFS가소유한다.
}
// 패턴에 맞는 파일 목록에 해당 언어의 공식 번들 이름을 덧붙여 돌려준다.
std::vector<std::string> MatchLocalizedGameFiles(const o::BaseFileSystem& files,const std::vector<std::filesystem::path>& roots,std::string_view pattern) {
    auto result=files.MatchFinder(pattern);const auto mask=KoreanLeaf(pattern,true);if (!mask) return result; // 영어/절대사용자패턴은기존벡터를그대로반환한다.
    const auto separator=pattern.find_last_of("\\/");const auto prefix=std::string(pattern.substr(0,separator==pattern.npos ? 0:separator+1));
    for (const auto koreanName:kBuiltinKoreanNames) { // 같은공식stem의영어fallback만요청언어로바꾸고새번들만뒤에추가한다.
        const auto name=std::string(koreanName.substr(0,koreanName.size()-7))+mask->substr(mask->find_last_of('.')); // 같은 공식 stem에서 요청 언어 확장자만 바꾼다.
        if (!KoreanMatches(name,*mask)) continue;const auto logical=prefix+std::string(name);if (!FindBuiltinKoreanFile(files,roots,logical)) continue;
        const auto stem=KoreanStem(name);const auto found=std::find_if(result.begin(),result.end(),[&](const auto& old) { return KoreanStem(old)==stem; });
        if (found==result.end()) result.push_back(logical);else *found=logical; // 같은 stem의 원본/영어 항목을 검증 번들 경로로 한 번만 노출한다.
    }
    return result;
}
// BOM이 있는 UTF-8 도움말 원문을 게임 표시 인코딩으로 바꾼다.
std::string DecodeQuickHelpDisplaySource(std::string_view bytes) {
    if (!bytes.starts_with("\xEF\xBB\xBF")) return std::string(bytes); // 원문영어의NUL/1252/제어BYTE는새로해석하지않는다.
    const auto decoded=o::DecodeOriginalText({reinterpret_cast<const std::uint8_t*>(bytes.data()),bytes.size()});const auto display=o::EncodeDisplayText(decoded);return {display.begin(),display.end()};
}
}
