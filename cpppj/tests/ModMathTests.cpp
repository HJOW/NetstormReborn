// 실제 모드 realm의 고정 JS 수학285벡터·독립 RNG golden·게임 난수 보존을 검사한다.
#include "TestSupport.h"
#include "platform/ModRuntime.h"
#include "platform/ModPrelude.h"
#include "client/ClientRandomGlobals.h"
#include <filesystem>
#include <fstream>
#include <iterator>
#include <string>

namespace { // 기존 공통 fixture를 변경하지 않고 읽는 검사 도우미다.
using netstorm::platform::Json; // binary64 기대 비트는 문자열로 보존한다.
using netstorm::platform::ScriptEngine; // 공개하지 않는 신뢰 RNG 초기화 함수도 직접 확인한다.
using netstorm::platform::ScriptModuleSource; // 외부 장치 없는 메모리 모듈이다.
using namespace netstorm::platform::modding; // 제품과 같은 모드 실행/한도다.
// 고정 자료를 바이트 그대로 읽는다.
std::string Read(std::string_view relative) {
    std::ifstream input(std::filesystem::path(NETSTORM_MOD_MATH_ROOT) / relative, std::ios::binary);
    CHECK(input.good());
    return {std::istreambuf_iterator<char>(input), std::istreambuf_iterator<char>()};
}
// 같은 WB 원문에서 생성한 배포 API/수학을 사용한다.
ModRuntimeSources Sources() { return {Read("cpppj/assets/modding/v0/mod-api.js"), Read("cpppj/assets/modding/v0/mod-math.js")}; }
// JSON fixture의 구조 오류는 실제 검사 실패로 남긴다.
Json Fixture(std::string_view name) {
    const auto json = Json::Parse(Read("shared/modding/v0/conformance/" + std::string(name)));
    CHECK(json.has_value());
    return json.value_or(Json{});
}
// 작은 guest도 실제 runtime/최소 전역/공개 API를 거친다.
ModExecution Register(std::string source, std::uint32_t seed = 1, std::string id = "math.probe") {
    ModRuntime runtime(std::move(id), seed, Sources(), {{"main.js", std::move(source)}}, "main.js");
    const auto result = runtime.Register();
    if (!result.succeeded) netstorm::test::ReportFailure(__FILE__, __LINE__, (result.code + ": " + result.message).c_str());
    return result;
}
}

// NaN은 분류, 부호0/Infinity와 나머지는 big-endian binary64 비트를 정확 비교한다.
TEST_CASE(ModMath_AllShared285Binary64VectorsMatchExactly) {
    Json vectors = Json::MakeArray();
    // 경계29개와 격자256개 원문을 합치며 기대값은 바꾸지 않는다.
    for (const auto* file : {"math-vectors.json", "math-grid.json"}) {
        const auto fixture = Fixture(file); // 배열을 순회하는 동안 원래 JSON 소유자를 유지한다.
        // 각 파일의 원래 벡터 순서를 보존한다.
        for (const auto& value : fixture["vectors"].Items()) vectors.Push(value);
    }
    CHECK(vectors.Items().size() == 285);
    const auto source = "const vectors=" + vectors.Dump() + R"JS(;
// 출력 자체의 JSON 숫자 정규화를 피하려고 IEEE754 비트를 문자열로 돌려준다.
function bits(value) {
    if (Number.isNaN(value)) return 'NaN';
    const view = new DataView(new ArrayBuffer(8));
    view.setFloat64(0, value, false);
    return view.getBigUint64(0, false).toString(16).padStart(16, '0');
}
// 로그8회/1024자 상한 안에서 모든285개 결과를 보낸다.
export default function registerMod(ns) {
    let group = [];
    // 입력은 십진 문자열을 Number로 바꾸며 -0/큰 인수/서브노멀을 그대로 해석한다.
    for (const vector of vectors) {
        group.push(bits(Math[vector.name](...vector.args.map(value => Number(value)))));
        if (group.length === 36) { ns.log('info', JSON.stringify(group)); group = []; }
    }
    if (group.length) ns.log('info', JSON.stringify(group));
}
)JS";
    const auto result = Register(source);
    CHECK(result.succeeded && result.output["logs"].Items().size() == 8);
    std::size_t index = 0;
    // 로그/배열 순서를 보존하고 최초 불일치의 원래 입력·기대·실제를 함께 출력한다.
    for (const auto& log : result.output["logs"].Items()) {
        const auto actual = Json::Parse(log["text"].AsString()); CHECK(actual.has_value());
        if (!actual) continue;
        // 각 원문의16진 비트에 허용 오차 없이 대조한다.
        for (const auto& value : actual->Items()) {
            CHECK(index < vectors.Items().size());
            if (index >= vectors.Items().size()) break;
            const auto& expected = vectors.Items()[index++];
            if (value.AsString() != expected["expected"].AsString()) std::printf("%s %s: expected %s actual %s\n", expected["name"].AsString().c_str(), expected["args"].Dump().c_str(), expected["expected"].AsString().c_str(), value.AsString().c_str());
            CHECK(value.AsString() == expected["expected"].AsString());
        }
    }
    CHECK(index == 285);
}

// 공통 FNV 초기 상태와 모든 공개 xorshift 샘플을 독립 정수 golden에 대조한다.
TEST_CASE(ModMath_SharedRandomInitialStateAndSamplesMatchExactly) {
    const auto vectors = Fixture("rng-vectors.json");
    ScriptEngine engine;
    const std::vector<ScriptModuleSource> modules{
        {"host/api.js", std::string(kTextEncoderPrelude) + Sources().api},
        {"host/seed.js", "import {modRandomSeed} from './api.js'; export default value => modRandomSeed(value.sessionSeed, value.modId);"}
    };
    CHECK(engine.LoadSynchronousModules(modules, "host/seed.js").succeeded);
    // 각 seed/id 조합은 새 미션 인스턴스에서 시작한다.
    for (const auto& vector : vectors["vectors"].Items()) {
        const auto seed = engine.InvokeSynchronousJson(Json::MakeObject().Set("sessionSeed", vector["sessionSeed"]).Set("modId", vector["modId"]).Dump());
        CHECK(seed.succeeded);
        const auto initial = Json::Parse(seed.text); CHECK(initial.has_value());
        CHECK(initial && initial->AsInt() == vector["initialState"].AsInt());
        Json limits = Json::MakeArray(), expected = Json::MakeArray();
        // 실제 공개 randomInt를 같은 호출 순서/상한으로 실행한다.
        for (const auto& sample : vector["samples"].Items()) { limits.Push(sample["limit"]); expected.Push(sample["value"]); }
        const auto result = Register("export default ns => ns.log('info',JSON.stringify(" + limits.Dump() + ".map(limit => ns.randomInt(limit))));", static_cast<std::uint32_t>(vector["sessionSeed"].AsInt()), vector["modId"].AsString());
        CHECK(result.succeeded && result.output["logs"].Items().size() == 1);
        if (!result.succeeded || result.output["logs"].Items().size() != 1) continue;
        const auto samples = Json::Parse(result.output["logs"].Items().front()["text"].AsString());
        CHECK(samples.has_value());
        CHECK(samples && samples->Dump() == expected.Dump());
    }
}

// 엔진 libm이 아니라 같은 고정 JS 함수와 ES 인수 변환 규칙을 쓴다.
TEST_CASE(ModMath_JsCoercionAndKnownCosineDifferenceArePreserved) {
    const auto result = Register(R"JS(
export default ns => {
    let converted = 0;
    const x = { valueOf() { converted++; return 2; } }, y = { valueOf() { converted++; return 3; } };
    ns.log('info', JSON.stringify([Math.pow(x,y),converted,Math.sin('0'),Math.cos(null)]));
    // BigInt/Symbol은 Number()와 달리 Math의 ToNumber에서 거절된다.
    for (const value of [1n, Symbol('x')]) {
        try { Math.sin(value); ns.log('info','accepted'); } catch(error) { ns.log('info',error.name); }
    }
    const view = new DataView(new ArrayBuffer(8)); view.setFloat64(0,Math.cos(0.1),false);
    ns.log('info',view.getBigUint64(0,false).toString(16));
}
)JS");
    const auto& logs = result.output["logs"].Items(); CHECK(logs.size() == 4);
    if (logs.size() != 4) return;
    CHECK(logs[0]["text"].AsString() == "[8,2,0,1]");
    CHECK(logs[1]["text"].AsString() == "TypeError" && logs[2]["text"].AsString() == "TypeError");
    CHECK(logs[3]["text"].AsString() == "3fefd712f9a817c1");
}

// 실제 Client 난수 소유자는 모드의 전용 난수/수학 호출로 전진하지 않는다.
TEST_CASE(ModMath_ClientGameAndCrtRandomOwnersRemainUnchanged) {
    netstorm::client::ClientRandomGlobals random;
    const auto game = random.Game().State(), crt = random.CrtState(), fortSeed = random.FortCoreSeed();
    const auto result = Register("export default ns => { let sum=0; for(let i=0;i<1000;i++) sum += ns.randomInt(1000) + Math.sin(i) + Math.pow(2,i%10); ns.log('info',String(Number.isFinite(sum))); };");
    CHECK(result.succeeded && result.output["logs"].Items().size() == 1);
    if (result.output["logs"].Items().size() == 1) CHECK(result.output["logs"].Items().front()["text"].AsString() == "true");
    CHECK(random.Game().State() == game && random.CrtState() == crt && random.FortCoreSeed() == fortSeed);
}

// 수학 자산이 없으면 엔진 기본 함수로 조용히 대체하지 않는다.
TEST_CASE(ModMath_MissingTrustedMathCannotFallBackToNativeLibrary) {
    auto sources = Sources(); sources.math.clear();
    ModRuntime runtime("math.missing", 1, std::move(sources), {{"main.js", "export default ns => {};"}}, "main.js");
    const auto result = runtime.Register();
    CHECK(!result.succeeded && runtime.Disabled() && runtime.MemoryUsedBytes() == 0);
}
