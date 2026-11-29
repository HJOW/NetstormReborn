// 사용자 코드를 실행하지 않고 실제 공통 Acorn AST/선언/경로/크기 검증을 수행한다.
#include "TestSupport.h"
#include "platform/ModPackage.h"
#include "platform/ModContract.h"
#include <chrono>
#include <fstream>
#include <iterator>
#include <string>

namespace { // 저장소 자료 읽기는 검사 호스트가 수행한다.
using netstorm::platform::Json; // 같은 제품 JSON으로 검사 입력만 만든다.
using netstorm::platform::modding::ModPackageValidator; // 실제 제품 검증기다.
// 원문을 바이트 그대로 읽는다.
std::string Read(const std::string& name) {
    std::ifstream input(std::string(NETSTORM_MOD_PACKAGE_ROOT) + "/" + name, std::ios::binary);
    CHECK(input.good());
    return {std::istreambuf_iterator<char>(input), std::istreambuf_iterator<char>()};
}
// 설치와 독립된 신뢰 배포 자산/고정 분석기 사본을 사용한다.
ModPackageValidator Validator() {
    return ModPackageValidator({Read("cpppj/assets/modding/v0/mod-api.js"), Read("cpppj/assets/modding/v0/mod-package.js"), Read("cpppj/third_party/acorn/acorn.mjs")});
}
// 최소한의 실제 ES 모듈 패키지를 만든다.
Json Package(std::string source = "export default ns => {};") {
    return Json::MakeObject().Set("format", "netstorm-mod-package").Set("formatVersion", 1)
        .Set("manifest", Json::MakeObject().Set("id", "test.mod").Set("name", "모드 검사").Set("version", "1.0.0").Set("apiVersion", "0.1.0").Set("entry", "main.js"))
        .Set("modules", Json::MakeObject().Set("main.js", std::move(source)));
}
// 같은 입력의 실패가 예상한 공통 코드인지 확인하며 예상 밖 오류는 문맥을 남긴다.
void Rejected(const ModPackageValidator& validator, const std::string& text, const char* code) {
    const auto result = validator.Validate(text);
    if (result.succeeded || result.code != code) netstorm::test::ReportFailure(__FILE__, __LINE__, ("actual " + result.code + ": " + result.message + ", expected " + code).c_str());
    CHECK(!result.succeeded && result.normalized.empty() && result.package.IsNull());
}
}

// 배포하는 API/검증 규칙은 WB 기준 원문과 바이트가 같다.
TEST_CASE(ModPackage_TrustedSourcesMatchWebReference) {
    CHECK(Read("cpppj/assets/modding/v0/mod-api.js") == Read("webpj/www/modding/mod-api.js"));
    CHECK(Read("cpppj/assets/modding/v0/mod-package.js") == Read("webpj/www/modding/mod-package.js"));
}

// 공통 예제와 적합성 패키지를 같은 선언/원문으로 정규화한다.
TEST_CASE(ModPackage_CommonExamplesAndNormalization) {
    const auto validator = Validator();
    // 두 공통 패키지 모두 entry를 실행하지 않고 검사한다.
    for (const auto* name : {"shared/modding/v0/examples/session-observer.nsmod.json", "shared/modding/v0/conformance/core-probe.nsmod.json"}) {
        const auto original = Json::Parse(Read(name));
        const auto result = validator.Validate(Read(name));
        if (!result.succeeded) netstorm::test::ReportFailure(__FILE__, __LINE__, result.message.c_str());
        CHECK(result.succeeded && original.has_value());
        CHECK(result.package.Dump() == original->Dump());
        const auto repeated = validator.Validate(result.normalized);
        CHECK(repeated.succeeded && repeated.normalized == result.normalized);
    }
}

// 독립 Node의 WB 실제 정규화 문자열과도 바이트 단위로 비교한다.
TEST_CASE(ModPackage_NormalizedBytesMatchIndependentWebNodeReference) {
    const auto reference = Json::Parse(Read("cpppj/tests/fixtures/mod-package-normalization-web-20261129.json"));
    CHECK(reference.has_value());
    const auto validator = Validator();
    // 공통 예제2개의 모듈/선언 순서와 문자열 이스케이프까지 같은지 확인한다.
    for (const auto& item : (*reference)["cases"].Items()) {
        const auto result = validator.Validate(Read(item["path"].AsString()));
        CHECK(result.succeeded && result.normalized == item["normalized"].AsString());
    }
}

// 무한 반복/예외를 가진 최상위 모듈도 AST만 읽으므로 실행되지 않는다.
TEST_CASE(ModPackage_ValidationNeverRunsGuestTopLevelOrEntry) {
    const auto validator = Validator();
    const auto started = std::chrono::steady_clock::now();
    const auto result = validator.Validate(Package("for (;;) {} throw new Error('must not execute'); export default () => { for (;;) {} };").Dump());
    CHECK(result.succeeded);
    CHECK(std::chrono::steady_clock::now() - started < std::chrono::seconds(3));
}

// import를 담은 문자열/주석/정규식을 문자열 치환으로 잘못 판정하지 않는다.
TEST_CASE(ModPackage_ParsesSyntaxRatherThanMatchingText) {
    const auto validator = Validator();
    CHECK(validator.Validate(Package("// import('url'); async await import.meta\nconst text = `import('x')`; const regex = /await import/; export default ns => {}; ").Dump()).succeeded);
}

// 상대 정적 import/export와 순환의 원래 ES 모듈 의미를 허용한다.
TEST_CASE(ModPackage_AllowsStaticRelativeModulesAndCycles) {
    auto package = Package("import {value} from './sub/value.js'; export const base = 1; export default ns => value();");
    auto modules = package["modules"];
    modules.Set("sub/value.js", "import {base} from '../main.js'; export function value() { return base; }");
    package.Set("modules", modules);
    CHECK(Validator().Validate(package.Dump()).succeeded);
}

// 동적 로드·URL/bare·async/await·import.meta를 공통 AST 규칙으로 거절한다.
TEST_CASE(ModPackage_RejectsDynamicImportsAsyncAndExternalAuthority) {
    const auto validator = Validator();
    // 실행되지 않는 함수 안의 구문도 거절 대상이다.
    for (const std::string source : {
        "export default ns => import('./main.js');", "export default ns => import.meta;", "export default async ns => {};",
        "await 1; export default ns => {};", "export default ns => { const f = async () => {}; };",
        "import value from 'std'; export default ns => {};", "import 'https://example.invalid/mod.js'; export default ns => {};",
        "export * from '../outside.js'; export default ns => {};", "export {default} from './main.js' with {type:'json'};"
    }) Rejected(validator, Package(source).Dump(), "permissionDenied");
}

// 사용하지 않는 모듈도 포함해 구문 오류와 default 누락을 거절한다.
TEST_CASE(ModPackage_RejectsMissingModulesAndMalformedUnusedCode) {
    const auto validator = Validator();
    Rejected(validator, Package("import './absent.js'; export default ns => {};").Dump(), "moduleNotFound");
    Rejected(validator, Package("export const value = 1;").Dump(), "invalidPackage");
    auto package = Package(), modules = package["modules"];
    modules.Set("unused.js", "export default => ;"); package.Set("modules", modules);
    Rejected(validator, package.Dump(), "invalidPackage");
}

// JSON.parse가 덮어쓰는 중복 키도 이스케이프를 푼 AST 값으로 검출한다.
TEST_CASE(ModPackage_RejectsDuplicateJsonKeysIncludingEscapedNames) {
    const auto validator = Validator();
    auto text = Package().Dump();
    auto at = text.find("\"formatVersion\":1");
    CHECK(at != std::string::npos);
    text.insert(at, "\"formatVersion\":1,");
    Rejected(validator, text, "invalidPackage");
    text = Package().Dump(); at = text.find("\"id\":\"test.mod\"");
    CHECK(at != std::string::npos);
    text.insert(at, "\"\\u0069d\":\"other.mod\",");
    Rejected(validator, text, "invalidPackage");
}

// 선언의 버전·알 수 없는 필드·문자 수·UTF-8을 공통 규칙에 맞춘다.
TEST_CASE(ModPackage_RejectsInvalidManifestAndVersions) {
    const auto validator = Validator();
    auto package = Package(); package.Set("formatVersion", 2);
    Rejected(validator, package.Dump(), "unsupportedVersion");
    package = Package(); auto manifest = package["manifest"]; manifest.Set("apiVersion", "0.2.0"); package.Set("manifest", manifest);
    Rejected(validator, package.Dump(), "unsupportedVersion");
    package = Package(); package.Set("unknown", true);
    Rejected(validator, package.Dump(), "invalidPackage");
    // 이름·id·semver의 독립적인 오류를 검사한다.
    for (const auto& [field, value] : {std::pair{"id", "bad\nid"}, {"version", "01.0.0"}, {"name", ""}}) {
        package = Package(); manifest = package["manifest"]; manifest.Set(field, value); package.Set("manifest", manifest);
        Rejected(validator, package.Dump(), "invalidPackage");
    }
}

// Windows 예약 이름·대소문자 충돌·경로 탈출은 파일 읽기 전에 거절한다.
TEST_CASE(ModPackage_RejectsReservedNamesCaseAliasesAndPathEscapes) {
    const auto validator = Validator();
    // 모듈 표의 경로 규칙을 모든 항목에 적용한다.
    for (const std::string path : {"CON.js", "aux/main.js", "com1.js", "../escape.js", "/absolute.js", "C:/drive.js", "sub\\main.js", "sub//main.js", "./main.js", "main.js?query", "main%2ejs"}) {
        auto package = Package(), modules = package["modules"];
        modules.Set(path, "export const value = 1;"); package.Set("modules", modules);
        Rejected(validator, package.Dump(), "permissionDenied");
    }
    auto package = Package(), modules = package["modules"];
    modules.Set("MAIN.js", "export const value = 1;"); package.Set("modules", modules);
    Rejected(validator, package.Dump(), "invalidPackage");
}

// 잘못된 UTF-8을 QuickJS의 대체 문자로 받아들이지 않는다.
TEST_CASE(ModPackage_RejectsInvalidUtf8AndLoneSurrogates) {
    const auto validator = Validator();
    // overlong·불완전한 열·서로게이트·범위 밖 UTF-8 열이다.
    for (const std::string bytes : {std::string("\xc0\x80"), std::string("\xe3\x81"), std::string("\xed\xa0\x80"), std::string("\xf4\x90\x80\x80")}) Rejected(validator, bytes, "invalidPackage");
    auto text = Package().Dump();
    const auto at = text.find("test.mod"); text.replace(at, 8, "test\\ud800");
    Rejected(validator, text, "invalidPackage");
}

// 크기와 모듈 수 상한은 JS 평가 전과 AST 검증 양쪽에서 지킨다.
TEST_CASE(ModPackage_EnforcesPackageModuleSizeAndCountLimits) {
    const auto validator = Validator();
    Rejected(validator, std::string(netstorm::platform::modding::kMaxPackageBytes + 1, ' '), "invalidPackage");
    Rejected(validator, Package(std::string(netstorm::platform::modding::kMaxModuleBytes + 1, ' ')).Dump(), "invalidPackage");
    auto package = Package(), modules = package["modules"];
    // main과 보조32모듈은 합계33개로 상한32개를 넘는다.
    for (unsigned index = 0; index < 32; ++index) modules.Set("extra" + std::to_string(index) + ".js", "export const value = 1;");
    package.Set("modules", modules);
    Rejected(validator, package.Dump(), "invalidPackage");
}
