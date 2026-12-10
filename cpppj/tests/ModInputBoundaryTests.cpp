// 모드7명령의 실제 원문 FIFO·전원 검증·누름/뗌 원자성과 세션/모달 거절을 검사한다.
#include "TestSupport.h"
#include "client/ModInputBoundary.h"
#include "client/ModStormPower.h"
#include <array>
#include <filesystem>
#include <fstream>
#include <iterator>
#include <limits>
#include <string>

namespace { // 기대 출력은 WB 공통 적합성 원문을 읽는다.
using netstorm::platform::Json; // 실제 값 사본 경계다.
using namespace netstorm::client; // 원래 InputQueue/InputCode다.
using namespace netstorm::client::modding; // 제품의 모드 입력 처리기다.
// 공통5경계 fixture를 기존 바이트 그대로 읽는다.
Json ReadJson(std::string_view name) {
    std::ifstream input(std::filesystem::path(NETSTORM_MOD_INPUT_ROOT) / name, std::ios::binary);
    CHECK(input.good()); const std::string text{std::istreambuf_iterator<char>(input), std::istreambuf_iterator<char>()};
    const auto json = Json::Parse(text); CHECK(json.has_value());
    return json.value_or(Json{});
}
// 같은 공통5경계 자료를 선택한다.
Json Trace() { return ReadJson("shared/modding/v0/conformance/core-trace.json"); }
// 공통 시작 사본이다. 게임 내 상태 주입용이 아닌 순수 경계 입력이다.
Json Snapshot() { const auto trace = Trace(); return trace["cases"].Items().front()["snapshot"]; }
// 공개7명령이 정규화된 WB 실제 출력이다.
Json Output() { const auto trace = Trace(); return trace["expected"].Items().front(); }
// 값형 JSON의 특정 사본만 바꾸는 검사 도우미다.
Json ChangeState(Json snapshot, std::string key, Json value) { auto state = snapshot["state"]; state.Set(std::move(key), std::move(value)); snapshot.Set("state", state); return snapshot; }
// 잘못된 경계가 공통 invalidArgument로 거절되는지 확인한다.
template<class F> bool Invalid(F&& action) {
    try { action(); } catch (const ModBoundaryError& error) { return std::string(error.Code()) == "invalidArgument"; }
    return false;
}
// 모든 요청의 같은 거절 코드를 검사하며 결과의 요청 순서도 유지한다.
void CheckRejected(const ModInputResult& result, const char* code) {
    CHECK(result.results.Items().size() == 7 && !result.pointer);
    // 번호1..7의 원래 요청 사건을 보존한다.
    for (std::size_t index = 0; index < result.results.Items().size(); ++index) {
        const auto& item = result.results.Items()[index];
        CHECK(item["eventSequence"].AsInt() == 1 && item["commandId"].AsInt() == static_cast<std::int64_t>(index + 1));
        CHECK(item["status"].AsString() == "rejected" && item["code"].AsString() == code);
    }
}
}

// 실제 유한 지갑의 공개 사본을 정수화해도 원래 값과 엄격한 외부 상태 스키마는 바뀌지 않는다.
TEST_CASE(ModInput_StormPowerCopyNormalizesFiniteGameValues) {
    const std::array<std::pair<double,std::uint32_t>,11> cases{{{-600.5,0},{-0.0,0},{0.0,0},{0.75,0},{775.75,775},{5000,5000},{4294967294.75,4294967294U},{4294967295.0,0xffffffffU},{4294967296.0,0xffffffffU},{1e100,0xffffffffU},{-1e100,0}}}; // 독립 기대값으로 부호·절삭·상한을 나눈다.
    for (const auto& [raw,expected]:cases) { // 원본 입력을 바꾸지 않고 각 공개 값이 기존 스키마에 들어가는지 확인한다.
        const auto before=raw;auto snapshot=Snapshot();auto players=snapshot["players"];auto player=players.Items().front();player.Set("stormPower",PublicModStormPower(raw));auto replaced=Json::MakeArray();replaced.Push(player);
        snapshot.Set("players",std::move(replaced));const auto copy=ValidateModSnapshot(snapshot);CHECK(copy["players"].Items().front()["stormPower"].AsDouble()==expected && raw==before);
    }
    for (const double raw:{-1.0,0.75,4294967296.0}) { // 모드/외부에서 잘못 전달한 공개 사본은 여전히 거부한다.
        auto snapshot=Snapshot();auto player=snapshot["players"].Items().front();player.Set("stormPower",raw);auto players=Json::MakeArray();players.Push(player);snapshot.Set("players",std::move(players));CHECK(Invalid([&] { ValidateModSnapshot(snapshot); }));
    }
}
// NaN/무한대는 정상 지갑으로 숨기지 않고 공통 오류를 유지한다.
TEST_CASE(ModInput_StormPowerCopyRejectsNonFiniteGameValues) {
    for (const double raw:{std::numeric_limits<double>::quiet_NaN(),std::numeric_limits<double>::infinity(),-std::numeric_limits<double>::infinity()}) CHECK(Invalid([&] { PublicModStormPower(raw); })); // 비유한 입력의 세 부류를 모두 검사한다.
}
// UI를 여는 사람 입력과 같은 묶음의 수용/다음 경계 차단을 실제 WB 큐 결과와 대조한다.
TEST_CASE(ModInput_PrequeuedUiInputUsesCurrentBoundaryState) {
    const auto fixture = ReadJson("cpppj/tests/fixtures/mod-input-order-web-20261129.json"); CHECK(fixture["cases"].Items().size() == 2);
    // 경계마다 같은 원래 큐/정규화 출력으로 검증하며 사람 입력을 앞에서 꺼낸다.
    for (const auto& row : fixture["cases"].Items()) {
        InputQueue queue;
        // 실제 입력 단계 전부터 있던 사람 누름/뗌을 먼저 넣는다.
        for (const auto& human : row["human"].Items()) queue.Push(static_cast<std::uint32_t>(human["code"].AsInt()), static_cast<int>(human["x"].AsInt()), static_cast<int>(human["y"].AsInt()));
        const auto result = QueueModOutput(row["output"], static_cast<std::uint64_t>(row["output"]["eventSequence"].AsInt()), row["snapshot"]["state"]["sessionId"].AsString(), row["snapshot"], queue, row["blocked"].AsBool(), {100, 100});
        CHECK(result.results.Dump() == row["result"]["results"].Dump()); Json events = Json::MakeArray();
        // 원래39칸 FIFO를 끝까지 읽어 순서/좌표/누름·뗌을 비교한다.
        while (!queue.Empty()) { const auto event = queue.Pop(false); events.Push(Json::MakeObject().Set("code", event.code).Set("x", event.x).Set("y", event.y)); }
        CHECK(events.Dump() == row["events"].Dump());
    }
}

// 사람 입력을 추월하지 않고 같은7명령/결과를 실제 원래 큐에서 읽는다.
TEST_CASE(ModInput_CommonSevenCommandsMatchWebResultsAndActualFifo) {
    InputQueue queue; queue.Push('h', 10, 20);
    const auto result = QueueModOutput(Output(), 1, "session-1", Snapshot(), queue, false, {5, 7});
    const auto trace = Trace();
    CHECK(result.results.Dump() == trace["cases"].Items()[1]["event"]["results"].Dump());
    CHECK(result.pointer && result.pointer->x == 200 && result.pointer->y == 300);
    CHECK(queue.FreeSlots() == 24); const auto human = queue.Pop(false);
    CHECK(human.code == 'h' && human.x == 10 && human.y == 20);
    const std::array<std::uint32_t, 7> expected{InputCode::kLeftButton, 0x250000, 'p', 'n' | InputCode::kShift, 'a', 'd', 'c'};
    // 실제 버튼/가상 키/문자 코드와 누름/뗌 쌍을 요청 순서대로 검사한다.
    for (const auto code : expected) {
        const auto press = queue.Pop(false), release = queue.Pop(false);
        CHECK(press.code == code && release.code == (code | InputCode::kRelease));
        CHECK(press.x == 200 && press.y == 300 && release.x == 200 && release.y == 300);
    }
    CHECK(queue.Empty() && queue.FreeSlots() == 39);
}

// 큐 빈칸이 하나뿐이면 누름 한 개만 넣지 않는다.
TEST_CASE(ModInput_FullQueueCannotLeaveHalfPressedCommand) {
    InputQueue queue;
    // 원래40칸 중38칸을 사람 입력으로 채워 빈칸1을 남긴다.
    for (int index = 0; index < 38; ++index) queue.Push('h', index, -index);
    const auto result = QueueModOutput(Output(), 1, "session-1", Snapshot(), queue);
    CheckRejected(result, "queueFull"); CHECK(queue.FreeSlots() == 1);
    // 기존 사람 입력의 값/순서를 하나도 버리지 않는다.
    for (int index = 0; index < 38; ++index) { const auto value = queue.Pop(false); CHECK(value.code == 'h' && value.x == index && value.y == -index); }
    CHECK(queue.Empty());
}

// 앞선 성공은 뒤 포화 때문에 되돌리지 않으며 마지막 성공 클릭만 포인터를 갱신한다.
TEST_CASE(ModInput_PartialCapacityPreservesEarlierAcceptedPair) {
    InputQueue queue;
    // 두 칸만 남겨 첫 클릭 쌍만 수용한다.
    for (int index = 0; index < 37; ++index) queue.Push('h', 0, 0);
    const auto result = QueueModOutput(Output(), 1, "session-1", Snapshot(), queue);
    CHECK(result.results.Items().front()["status"].AsString() == "queued" && result.pointer && queue.FreeSlots() == 0);
    // 나머지 여섯 요청은 자동 재시도하지 않는다.
    for (std::size_t index = 1; index < result.results.Items().size(); ++index) CHECK(result.results.Items()[index]["code"].AsString() == "queueFull");
}

// 이탈/새 미션/일시 정지/모달·채팅 등 호스트 차단은 큐에 아무 입력도 남기지 않는다.
TEST_CASE(ModInput_CurrentSessionAndBlockersAreRechecked) {
    InputQueue queue;
    CheckRejected(QueueModOutput(Output(), 1, "session-1", EmptyModSnapshot(1024, 768), queue), "noSession");
    CheckRejected(QueueModOutput(Output(), 1, "session-1", ChangeState(Snapshot(), "sessionId", "session-2"), queue), "staleSession");
    CheckRejected(QueueModOutput(Output(), 1, "session-1", ChangeState(Snapshot(), "paused", true), queue), "inputBlocked");
    CheckRejected(QueueModOutput(Output(), 1, "session-1", Snapshot(), queue, true), "inputBlocked");
    CHECK(queue.Empty() && queue.FreeSlots() == 39);
}

// 해상도 변경 뒤 클릭 좌표만 재검사하고 실패한 클릭은 이후 키의 포인터를 바꾸지 않는다.
TEST_CASE(ModInput_ResizeRejectsClickWithoutMovingFollowingKeys) {
    auto snapshot = ChangeState(Snapshot(), "logicalSize", Json::MakeObject().Set("width", 128).Set("height", 128));
    snapshot = ChangeState(snapshot, "mapRect", Json::MakeObject().Set("left", 0).Set("top", 0).Set("right", 128).Set("bottom", 128));
    InputQueue queue; const auto result = QueueModOutput(Output(), 1, "session-1", snapshot, queue, false, {11, 22});
    CHECK(!result.pointer && result.results.Items().front()["code"].AsString() == "invalidArgument" && queue.FreeSlots() == 27);
    // 클릭 거절 뒤 키는 그 전의 실제 포인터 사본을 쓴다.
    while (!queue.Empty()) { const auto value = queue.Pop(false); CHECK(value.x == 11 && value.y == 22); }
}

// 뒤 요청의 잘못된 번호/키/보조 필드를 전체 검증한 뒤 첫 효과도 거절한다.
TEST_CASE(ModInput_InvalidLaterCommandCannotCommitEarlierCommand) {
    auto output = Output(); auto commands = output["commands"].Items();
    commands[1].Set("commandId", 1); output.Set("commands", Json(commands));
    InputQueue queue; queue.Push('h', 9, 8);
    CHECK(Invalid([&] { QueueModOutput(output, 1, "session-1", Snapshot(), queue); }));
    CHECK(queue.FreeSlots() == 38 && queue.Pop(false).code == 'h' && queue.Empty());
    output = Output(); commands = output["commands"].Items(); auto args = commands[1]["args"]; args.Set("key", "F5"); commands[1].Set("args", args); output.Set("commands", Json(commands));
    CHECK(Invalid([&] { QueueModOutput(output, 1, "session-1", Snapshot(), queue); })); CHECK(queue.Empty());
    output = Output(); commands = output["commands"].Items(); args = commands[1]["args"]; auto modifiers = args["modifiers"]; modifiers.Set("alt", true); args.Set("modifiers", modifiers); commands[1].Set("args", args); output.Set("commands", Json(commands));
    CHECK(Invalid([&] { QueueModOutput(output, 1, "session-1", Snapshot(), queue); })); CHECK(queue.Empty());
}

// 공개 인수/번호/명령을 속여 원문 명령 큐로 보내지 못한다.
TEST_CASE(ModInput_RejectsForgedOutputEnvelopeAndRegistrationCommands) {
    auto output = Output();
    CHECK(Invalid([&] { ValidateModOutput(output, 2, "session-1"); }));
    CHECK(Invalid([&] { ValidateModOutput(output, 1, "session-2"); }));
    CHECK(Invalid([&] { ValidateModOutput(output, 0, "session-1"); }));
    auto registration = output; registration.Set("eventSequence", 0);
    CHECK(Invalid([&] { ValidateModOutput(registration, 0, "session-1"); }));
    output.Set("extra", true); CHECK(Invalid([&] { ValidateModOutput(output, 1, "session-1"); }));
    output = Output(); auto commands = output["commands"].Items(); commands[0].Set("name", "rawCommand"); output.Set("commands", Json(commands));
    CHECK(Invalid([&] { ValidateModOutput(output, 1, "session-1"); }));
}

// UTF-8 바이트 수 대신 JS UTF-16 길이를 로그 상한에 쓴다.
TEST_CASE(ModInput_LogUnicodeLengthUsesJsUtf16Units) {
    auto output = Json::MakeObject().Set("eventSequence", 0).Set("commands", Json::MakeArray());
    std::string text;
    // 보조 평면512문자는UTF-16 1024칸이다.
    for (int index = 0; index < 512; ++index) text += "🌩";
    output.Set("logs", Json::MakeArray().Push(Json::MakeObject().Set("level", "info").Set("text", text)));
    CHECK(!Invalid([&] { ValidateModOutput(output, 0, ""); }));
    output.Set("logs", Json::MakeArray().Push(Json::MakeObject().Set("level", "info").Set("text", text + "🌩")));
    CHECK(Invalid([&] { ValidateModOutput(output, 0, ""); }));
}

// 상태/목록의 부정한 순서·비유한 값·자기 동맹·알 수 없는 필드를 거절한다.
TEST_CASE(ModInput_SnapshotSchemaAndIndependentCopiesAreValidated) {
    const auto original = Snapshot(); auto copy = ValidateModSnapshot(original); copy.Set("selection", nullptr);
    CHECK(!original["selection"].IsNull());
    CHECK(Invalid([&] { ValidateModSnapshot(ChangeState(original, "gameSeconds", std::numeric_limits<double>::infinity())); }));
    CHECK(Invalid([&] { ValidateModSnapshot(ChangeState(original, "sessionId", "session-01")); }));
    CHECK(Invalid([&] { ValidateModSnapshot(ChangeState(original, "extra", true)); }));
    auto snapshot = original; auto players = original["players"].Items(); std::swap(players[0], players[1]); snapshot.Set("players", Json(players));
    CHECK(Invalid([&] { ValidateModSnapshot(snapshot); }));
    players = original["players"].Items(); players[0].Set("allies", Json::MakeArray().Push(1)); snapshot.Set("players", Json(players));
    CHECK(Invalid([&] { ValidateModSnapshot(snapshot); }));
    CHECK(Invalid([&] { EmptyModSnapshot(0, 10); }));
}

// 독립 Node의 실제 WB 처리기12경로와 결과/포인터/원문 큐 사건 전체를 비교한다.
TEST_CASE(ModInput_IndependentWebHostBoundaryVectorsMatchExactly) {
    const auto reference = ReadJson("cpppj/tests/fixtures/mod-input-web-20261129.json");
    CHECK(reference["cases"].Items().size() == 12);
    // 정상/포화/부분수용/이탈/교체/차단/크기/우클릭/공개17키를 모두 같은 값으로 실행한다.
    for (const auto& item : reference["cases"].Items()) {
        InputQueue queue;
        // WB와 같은 사람 입력을 먼저 넣는다.
        for (int index = 0; index < item["prefill"].AsInt(); ++index) queue.Push('h', index, -index);
        const auto result = QueueModOutput(item["output"], 1, "session-1", item["snapshot"], queue, item["blocked"].AsBool(),
            {static_cast<std::int32_t>(item["pointer"]["x"].AsInt()), static_cast<std::int32_t>(item["pointer"]["y"].AsInt())});
        Json events = Json::MakeArray();
        // 실제 네이티브 Pop의 코드/좌표/순서를 대조한다.
        while (!queue.Empty()) { const auto event = queue.Pop(false); events.Push(Json::MakeObject().Set("code", event.code).Set("x", event.x).Set("y", event.y)); }
        const auto actual = Json::MakeObject().Set("results", result.results).Set("pointer", result.pointer ? Json::MakeObject().Set("x", result.pointer->x).Set("y", result.pointer->y) : Json{}).Set("events", events);
        if (actual.Dump() != item["expected"].Dump()) std::printf("WB boundary mismatch: %s\n", item["name"].AsString().c_str());
        CHECK(actual.Dump() == item["expected"].Dump());
    }
}
