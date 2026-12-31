// 22차 nsmap 문서의 읽기·쓰기·문구 바꾸기·변환을 게임 실행 없이 검사한다. 세 판본이 함께 쓰는 shared/nsmap 표본과 원본 맵의 변환 지문을 기준으로 삼는다. (2026-12-31 CP-NSMAP-1·2)
#include "TestSupport.h"
#include "client/NsmapDocument.h"
#include "client/ScenarioDocument.h"
#include "o/BaseFile.h"
#include "o/OriginalText.h"
#include "platform/ModLanConfig.h"
#include <algorithm>
#include <filesystem>
#include <optional>

using namespace netstorm::client;
using netstorm::platform::Json;

namespace { // 이 파일의 검사 도우미다.
// 저장소 루트를 위쪽 폴더에서 찾는다.
std::filesystem::path Repository() { for (auto path=std::filesystem::current_path();;path=path.parent_path()) { if (std::filesystem::exists(path/"shared/nsmap/README.md")) return path;if (path==path.parent_path()) throw std::runtime_error("저장소 루트를 찾지 못함"); } }
// 파일 바이트를 읽는다.
std::vector<std::uint8_t> Bytes(const std::filesystem::path& path) { return netstorm::o::ReadFileBytes(path); }
// 파일을 JSON으로 읽는다.
Json ReadJson(const std::filesystem::path& path) { const auto bytes=Bytes(path);const auto value=Json::Parse({reinterpret_cast<const char*>(bytes.data()),bytes.size()});if (!value) throw std::runtime_error("표본 JSON 오류");return *value; }
// 바이트를 읽을 때의 오류 코드다. 열리면 accepted다.
std::string Code(std::span<const std::uint8_t> bytes) { try { static_cast<void>(DecodeNsmap(bytes));return "accepted"; }catch (const NsmapError& error) { return error.Code(); } }
// 폴더에서 이름이 같은 언어별 대본을 LF 글자로 읽는다. 확장자의 대소문자는 구별하지 않는다.
std::map<std::string,std::map<std::string,std::filesystem::path>> Maps(const std::filesystem::path& folder) {
    std::map<std::string,std::map<std::string,std::filesystem::path>> result;
    for (const auto& entry:std::filesystem::directory_iterator(folder)) { const auto extension=netstorm::o::AsciiLower(entry.path().extension().string());if (entry.is_regular_file() && extension.size()>1) result[netstorm::o::AsciiLower(entry.path().stem().string())][extension.substr(1)]=entry.path(); } // 맵 이름과 확장자로 모은다.
    return result;
}
// 찾은 파일 가운데 여섯 언어의 대본만 읽는다.
std::map<std::string,std::string> Scripts(const std::map<std::string,std::filesystem::path>& files) {
    std::map<std::string,std::string> result;
    for (const auto language:kNsmapLanguages) if (const auto at=files.find(std::string(language));at!=files.end()) result.emplace(language,NormalizeNsmapNewlines(ScenarioDocument::FromBytes(Bytes(at->second)).Text())); // 원본의 Windows-1252와 UTF-8을 함께 받는다.
    return result;
}
}

// 정상 표본은 여섯 언어의 대본, 저장 검사 결과, 다시 쓴 바이트가 기준 구현과 같다.
TEST_CASE(Nsmap_ValidSamplesMatchReference) {
    std::size_t count{};
    for (const auto& entry:std::filesystem::directory_iterator(Repository()/"shared/nsmap/valid")) { // 표본마다 기대 파일을 함께 읽는다.
        if (entry.path().extension()!=".nsmap") continue;++count;auto base=entry.path();base.replace_extension();const auto document=DecodeNsmap(Bytes(entry.path()));const auto expected=ReadJson(base.string()+".expected.json");
        CHECK(EncodeNsmap(document)==Bytes(base.string()+".saved.nsmap.txt"));CHECK(EncodeNsmap(DecodeNsmap(EncodeNsmap(document)))==EncodeNsmap(document));
        for (const auto language:kNsmapLanguages) CHECK(ExpandNsmap(document,language)==expected["scripts"][language].AsString()); // 번역이 없는 언어도 기본 언어로 풀려야 한다.
        const auto issues=InspectNsmap(document);const auto& wanted=expected["issues"].Items();CHECK(issues.size()==wanted.size());
        for (std::size_t index=0;index<std::min(issues.size(),wanted.size());++index) { const auto& row=wanted[index].Items();CHECK(row[0].AsString()==(issues[index].error ? "error" : "warning") && row[1].AsString()==issues[index].code && row[2].AsString()==issues[index].language && row[3].AsString()==issues[index].where); } // 순서까지 같다.
    }
    CHECK(count==4);
}
// 거부 표본은 정해 둔 코드로 거부한다.
TEST_CASE(Nsmap_InvalidSamplesAreRejected) {
    const auto folder=Repository()/"shared/nsmap/invalid";const auto cases=ReadJson(folder/"cases.json");CHECK(cases.Members().size()>=25);
    for (const auto& [name,code]:cases.Members()) { const auto actual=Code(Bytes(folder/name));if (actual!=code.AsString()) std::fprintf(stderr,"  %s: %s\n",name.c_str(),actual.c_str());CHECK(actual==code.AsString()); } // 어긋난 파일 이름을 함께 알린다.
    CHECK(Code(std::vector<std::uint8_t>(kNsmapMaximumBytes+1,' '))=="tooLarge");
}
// 변환 표본은 저장 바이트와 옮기지 못한 구역이 기준 구현과 같다.
TEST_CASE(Nsmap_ConversionSamplesMatchReference) {
    std::size_t count{};
    for (const auto& entry:std::filesystem::directory_iterator(Repository()/"shared/nsmap/convert")) { // 폴더 하나가 맵 하나다.
        ++count;const auto files=Maps(entry.path()).at("map");const auto result=ConvertNsmap(Bytes(files.at("fort")),Scripts(files));CHECK(EncodeNsmap(result.document)==Bytes(entry.path()/"expected.nsmap"));
        const auto expected=ReadJson(entry.path()/"expected.issues.json");CHECK(expected.Items().size()==result.issues.size());
        for (std::size_t index=0;index<std::min(expected.Items().size(),result.issues.size());++index) { const auto& row=expected.Items()[index].Items();CHECK(result.issues[index]==(NsmapMergeIssue{row[0].AsString(),row[1].AsString(),static_cast<int>(row[2].AsInt()),row[3].AsString()})); } // 알리는 순서도 같다.
    }
    CHECK(count==4);
}
// 원본 맵 433개의 지도와 기준 언어 대본이 변환 뒤에도 같고, 변환한 파일이 기준 구현과 바이트까지 같다.
TEST_CASE(Nsmap_OriginalMapsSurviveConversion) {
    const auto root=Repository();const auto prints=ReadJson(root/"shared/nsmap/originals.json");std::size_t maps{},scripted{},pairs{},whole{},same{};
    for (const auto& [name,files]:Maps(root/"assets/game-data/d")) { // `.fort`가 있는 이름만 맵이다.
        const auto fort=files.find("fort");if (fort==files.end()) continue;++maps;const auto map=Bytes(fort->second);CheckNsmapFort(map);const auto scripts=Scripts(files);if (scripts.empty()) continue;++scripted;
        const auto result=ConvertNsmap(map,scripts);const auto saved=EncodeNsmap(result.document);const auto again=DecodeNsmap(saved);
        CHECK(again.fort==map);CHECK(ExpandNsmap(again,again.defaultLanguage)==scripts.at(again.defaultLanguage));if (scripts.size()>1) { ++pairs;whole+=result.issues.empty(); }
        const auto print=netstorm::platform::modding::ModLanSha256({reinterpret_cast<const char*>(saved.data()),saved.size()}).substr(0,16);if (print==prints[name].AsString()) ++same;else std::fprintf(stderr,"  지문이 다름: %s\n",name.c_str());
        const auto issues=InspectNsmap(again);CHECK(std::none_of(issues.begin(),issues.end(),[](const auto& issue) { return issue.error; })); // 원본 맵은 모두 저장할 수 있어야 한다.
    }
    CHECK(maps==433 && scripted==428 && pairs==64 && whole==54 && same==428 && prints.Members().size()==428);
}
// 로더에 넘기는 대본은 BOM이 있는 UTF-8과 CRLF이고, 지금의 시나리오 문서로 읽으면 값이 같다.
TEST_CASE(Nsmap_ScriptBytesFeedExistingLoader) {
    const auto document=DecodeNsmap(Bytes(Repository()/"shared/nsmap/valid/basic.nsmap"));const auto korean=ScenarioDocument::FromBytes(NsmapScriptBytes(document,"korean")),german=ScenarioDocument::FromBytes(NsmapScriptBytes(document,"german"));
    CHECK(korean.Encoding()==ScenarioDocumentEncoding::Utf8Bom);CHECK(korean.Raw("title")=="첫 번째 섬" && german.Raw("title")=="First Island");CHECK(korean.Raw("myStartMoney")=="5000");
    CHECK(korean.Section("A.")=="<h2>First Island</h2>\r\nDestroy the temple.\r\n$Button=시작!,DoNothing,0\r\n\r\n");
}
