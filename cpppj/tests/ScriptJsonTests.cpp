// JS UTF-16 값의 JSON 왕복과 기존 엄격 파서/UTF-8 로그 경계를 검사한다.
#include "TestSupport.h"
#include "platform/ScriptJson.h"
#include "platform/ModRuntime.h"
#include "platform/ModPackage.h"
#include <filesystem>
#include <fstream>
#include <iterator>

namespace { // 게임/파일 권한은 검사 호스트에만 있다.
using namespace netstorm::platform; // 실제 제품 JSON/JS 경계다.
// 신뢰 API/parser/수학만 바이트 그대로 읽는다.
std::string ReadScriptAsset(std::string_view name) { std::ifstream file(std::filesystem::path(NETSTORM_SCRIPT_JSON_ROOT) / name, std::ios::binary); CHECK(file.good()); return {std::istreambuf_iterator<char>(file), std::istreambuf_iterator<char>()}; }
// 짝 없는 대리 코드 단위의 JSON 원문이다. CHECK 안에 직접 쓰면 MSVC 14.44가 문자열화한 식을 C3850으로 거부하므로 밖에 둔다. (CP1576)
constexpr std::string_view kLoneHighJson = R"("\ud800")"; // 낮은 짝이 없는 높은 대리 코드 단위다.
constexpr std::string_view kLoneLowJson = R"("\udfff")"; // 높은 짝이 없는 낮은 대리 코드 단위다.
constexpr std::string_view kSplitUnitsJson = R"("\ud800X\udc00")"; // 일반 문자로 갈라진 두 코드 단위의 JSON이다.
constexpr std::string_view kSplitUnitsLog = R"(\ud800X\udc00)"; // 같은 값의 로그 표시 문자열이다.
} // namespace

// 기본 MCP 파서의 짝 없는 대리쌍 거부 정책을 유지한다.
TEST_CASE(ScriptJson_DefaultParserStillRejectsLoneEscapes) {
    CHECK(!Json::Parse(kLoneHighJson)); CHECK(!Json::Parse(kLoneLowJson));
    const auto normal = Json::Parse(R"("\ud83d\ude00")"); const auto script = ParseScriptJson(R"("\ud83d\ude00")");
    CHECK(normal && script && normal->Dump() == script->Dump() && script->AsString().size() == 4);
}
// JS가 허용하는 두 짝 없는 코드 단위를 삭제/대체하지 않는다.
TEST_CASE(ScriptJson_LoneUnitsRoundTripAndLogAsEscapes) {
    const auto value = ParseScriptJson(kSplitUnitsJson); CHECK(value);
    CHECK(value->AsString().size() == 7 && value->Dump() == kSplitUnitsJson);
    CHECK(EscapeScriptSurrogates(value->AsString()) == kSplitUnitsLog);
    CHECK(ParseScriptJson(value->Dump())->AsString() == value->AsString());
}
// 뒤의 정상 대리쌍을 앞의 짝 없는 코드 단위가 소비하지 않는다.
TEST_CASE(ScriptJson_MixedPairsPreserveCodeUnitOrder) {
    const auto value = ParseScriptJson(R"("\ud800\ud83d\ude00\udfff")"); CHECK(value);
    CHECK(value->AsString() == std::string("\xed\xa0\x80") + "\xf0\x9f\x98\x80" + "\xed\xbf\xbf");
    CHECK(ParseScriptJson(value->Dump())->AsString() == value->AsString());
}
// 문자열 경계가 아닌 escaped quote/backslash와 객체 키도 보존한다.
TEST_CASE(ScriptJson_EscapedBackslashQuoteAndObjectKeyAreIndependent) {
    const auto value = ParseScriptJson(R"({"literal":"\\ud800","quote":"\"","key\ud800":"\udfff"})"); CHECK(value);
    CHECK((*value)["literal"].AsString() == "\\ud800" && (*value)["quote"].AsString() == "\"");
    CHECK(value->Has(std::string("key") + "\xed\xa0\x80"));
    CHECK(ParseScriptJson(value->Dump())->Dump() == value->Dump());
}
// 대리 문자 허용은 손상된 JSON 문법을 허용하는 것이 아니다.
TEST_CASE(ScriptJson_MalformedSyntaxStillFails) {
    // 닫힘/16진수/제어문자/위치/후행 문법의 오류를 각각 거절한다.
    for (const auto text : {"\"\\ud800", "\"\\ud800\\uZZZZ\"", "\"\\ud800\n\"", "\\ud800", "\"\\ud800\"x", "{\"x\":\"\\ud800\",}", "\"\\ud800\\q\""}) CHECK(!ParseScriptJson(text));
}
// 정상 한국어/보조 평면/개행/실제 역슬래시의 표시 의미를 바꾸지 않는다.
TEST_CASE(ScriptJson_NormalUtf8LogTextIsUnchanged) {
    const std::string text = "사제\n\xf0\x9f\x98\x80\\ud800"; CHECK(EscapeScriptSurrogates(text) == text);
    CHECK(Json(text).Dump() == Json::Parse(Json(text).Dump())->Dump());
}
// WB 패키지의 UTF-8 제한과 JS 실행 문자열의 UTF-16 의미를 구별한다.
TEST_CASE(ScriptJson_PackagesRejectRawSurrogatesButAcceptEscapedSource) {
    namespace mod = netstorm::platform::modding; // 실제 제품 AST/메모리 모듈 로더다.
    const mod::ModRuntimeSources sources{ReadScriptAsset("cpppj/assets/modding/v0/mod-api.js"), ReadScriptAsset("cpppj/assets/modding/v0/mod-math.js")};
    mod::ModPackageValidator validator({sources.api, ReadScriptAsset("cpppj/assets/modding/v0/mod-package.js"), ReadScriptAsset("cpppj/third_party/acorn/acorn.mjs")});
    const std::string lone = "\xed\xa0\x80";
    auto input = Json::MakeObject().Set("format", "netstorm-mod-package").Set("formatVersion", 1)
        .Set("manifest", Json::MakeObject().Set("id", "unicode.mod").Set("name", lone).Set("version", "1.0.0").Set("apiVersion", "0.1.0").Set("entry", "main.js"))
        .Set("modules", Json::MakeObject().Set("main.js", std::string("export default ns => ns.log('info','") + lone + "');"));
    const auto invalidName = validator.Validate(input.Dump()); CHECK(!invalidName.succeeded && invalidName.code == "invalidPackage");
    input.Set("manifest", Json::MakeObject().Set("id", "unicode.mod").Set("name", "문자열 검사").Set("version", "1.0.0").Set("apiVersion", "0.1.0").Set("entry", "main.js"));
    const auto invalidSource = validator.Validate(input.Dump()); CHECK(!invalidSource.succeeded && invalidSource.code == "invalidPackage");
    input.Set("modules", Json::MakeObject().Set("main.js", "export default ns => ns.log('info','\\ud800');"));
    const auto package = validator.Validate(input.Dump()); CHECK(package.succeeded);
    auto runtime = mod::CreateValidatedModRuntime(package, 7, sources); const auto result = runtime->Register(); CHECK(result.succeeded);
    CHECK(result.output["logs"].Items().front()["text"].AsString() == lone);
}
