// 공통 JSON의 공개 이름·자원 프로필과 CPP의 원문 입력 대응을 실제 선언에 대조한다.
#include "TestSupport.h"
#include "platform/Json.h"
#include "platform/ModContract.h"
#include "platform/ModLanConfig.h" // 원래 입력 계약에 더한 실제 LAN 확장 버전을 대조한다.
#include "platform/ScriptEngine.h"
#include "client/InputEvent.h"
#include <fstream>
#include <iterator>
#include <string>

namespace { // 이 검사에만 필요한 자료 읽기와 배열 대조다.
using netstorm::platform::Json; // 제품과 같은 JSON 파서를 사용한다.
namespace contract = netstorm::platform::modding; // C++ 공통 이름/한도 선언이다.
// 저장소에 있는 UTF-8 공통 JSON을 읽고 형식 오류를 검사한다.
Json ReadShared(const char* name) {
    std::ifstream input(std::string(NETSTORM_MOD_CONTRACT_ROOT) + "/" + name, std::ios::binary);
    CHECK(input.good());
    const std::string bytes{std::istreambuf_iterator<char>(input), std::istreambuf_iterator<char>()};
    const auto json = Json::Parse(bytes);
    CHECK(json.has_value());
    return json.value_or(Json{});
}
// 정해진 배열의 개수·값·순서가 공통 계약과 같은지 확인한다.
template<std::size_t N> void CheckNames(const Json& actual, const std::array<std::string_view, N>& expected) {
    CHECK(actual.IsArray() && actual.Items().size() == N);
    if (actual.Items().size() != N) return;
    // 기존 순서를 보존해야 JSON 문자열 로그도 플랫폼 사이에 같다.
    for (std::size_t index = 0; index < N; ++index) CHECK(actual.Items()[index].AsString() == expected[index]);
}
}

// 외부에 공개하는 이름을 추가하거나 빠뜨리지 않는다.
TEST_CASE(ModContract_PublicNamesMatchSharedContract) {
    const auto json = ReadShared("contract.json");
    CHECK(json["apiVersion"].AsString() == contract::kApiVersion);
    CheckNames(json["rootNames"], contract::kRootNames);
    CheckNames(json["commandNames"], contract::kCommandNames);
    CheckNames(json["eventNames"], contract::kEventNames);
    CheckNames(json["keyNames"], contract::kKeyNames);
    CheckNames(json["errorCodes"], contract::kErrorCodes);
}

// 상한을 독자적으로 늘리거나 네이티브 격리 보장을 약화하지 않는다.
TEST_CASE(ModContract_LimitsAndNativeIsolationMatchSharedContract) {
    const auto json = ReadShared("contract.json");
    const auto& limits = json["limits"];
    CHECK(limits["maxInstalledMods"].AsInt() == contract::kMaxInstalledMods);
    CHECK(limits["maxPackageBytes"].AsInt() == contract::kMaxPackageBytes);
    CHECK(limits["maxModuleBytes"].AsInt() == contract::kMaxModuleBytes);
    CHECK(limits["maxModules"].AsInt() == contract::kMaxModules);
    CHECK(limits["maxHandlers"].AsInt() == contract::kMaxHandlers);
    CHECK(limits["maxCommandsPerEvent"].AsInt() == contract::kMaxCommandsPerEvent);
    CHECK(limits["maxCommandResultsPerEvent"].AsInt() == contract::kMaxCommandResultsPerEvent);
    CHECK(limits["maxLogsPerEvent"].AsInt() == contract::kMaxLogsPerEvent);
    CHECK(limits["maxLogCharacters"].AsInt() == contract::kMaxLogCharacters);
    CHECK(limits["maxMessageBytes"].AsInt() == contract::kMaxMessageBytes);
    CHECK(limits["tickGameSeconds"].AsInt() == contract::kTickGameSeconds);
    const netstorm::platform::ScriptEngineLimits engine;
    CHECK(limits["quickJsMemoryBytes"].AsInt() == contract::kQuickJsMemoryBytes && engine.memoryBytes == contract::kQuickJsMemoryBytes);
    CHECK(limits["quickJsStackBytes"].AsInt() == contract::kQuickJsStackBytes && engine.stackBytes == contract::kQuickJsStackBytes);
    CHECK(limits["timeLimitMilliseconds"].AsInt() == contract::kTimeLimitMilliseconds && engine.timeLimitMilliseconds == contract::kTimeLimitMilliseconds);
    const auto& profile = json["profiles"]["cpp"];
    CHECK(profile["isolation"].AsString() == "quickjs-runtime-per-mod");
    CHECK(profile["hardMemoryLimit"].AsBool() && profile["hardStackLimit"].AsBool());
}

// 대응표의 입력 코드는 실제 FIFO와 누름/뗌·보조 키 선언에 일치한다.
TEST_CASE(ModContract_CppBindingsUseActualInputQueue) {
    const auto json = ReadShared("cpp-bindings.json");
    CheckNames(json["rootNames"], contract::kRootNames);
    CheckNames(json["eventNames"], contract::kEventNames);
    CHECK(json["commands"].Members().size() == contract::kCommandNames.size());
    // 이름만 맞는 별도 호환 명령을 허용하지 않는다.
    for (const auto name : contract::kCommandNames) CHECK(json["commands"].Has(name));
    using namespace netstorm::client;
    CHECK(json["input"]["capacity"].AsInt() == InputQueue::kCapacity - 1);
    CHECK(json["input"]["eventsPerCommand"].AsInt() == 2);
    CHECK(!json["input"]["immediateGameMutation"].AsBool(true));
    CHECK(json["commands"]["click"]["left"].AsInt() == InputCode::kLeftButton);
    CHECK(json["commands"]["click"]["right"].AsInt() == InputCode::kRightButton);
    CHECK(json["nativeInputBits"]["release"].AsInt() == InputCode::kRelease);
    CHECK(json["nativeInputBits"]["shift"].AsInt() == InputCode::kShift);
    CHECK(json["nativeInputBits"]["control"].AsInt() == InputCode::kControl);
    CHECK(json["fixturePolicy"].AsString() == "force-disabled");
    CHECK(json["lanPolicy"].AsString() == "lan-v1-peer-local-input-with-matching-frozen-config");
    CHECK(json["lanExtension"]["version"].AsInt() == contract::kModLanVersion);
    CHECK(json["lanExtension"]["contract"].AsString() == "../lan-v1/contract.json");
    CHECK(json["lanExtension"]["nativeWireUnchanged"].AsBool());
    CHECK(json["lanExtension"]["status"].AsString() == "admission-runtime-and-recovery-validated");
    CHECK(json["lanExtension"]["execution"].AsString() == contract::kModLanExecution);
    CHECK(!json["lanExtension"]["newIdMidJoin"].AsBool(true) && json["lanExtension"]["frozenSourcesAndLocalFaults"].AsBool());
}
