// 실제 도움말/채팅/메뉴 입력 차단과 스커미시 AI 조회를 검증하는 고정 목적 도구다.
#include "client/ClientMain.h"
#include "client/ClientMods.h"
#include "client/CampaignTestPlay.h"
#include "client/UberGump.h"
#include "platform/ErrorLog.h"
#include <array>
#include <bit>
#include <filesystem>
#include <fstream>
#include <iostream>
#include <iterator>
#include <map>
#include <sstream>

namespace { // 모드는 파일/진단/테스트 장치에 접근하지 않는다.
using netstorm::platform::Json; // 독립 결과/상태 사본의 값이다.
using namespace netstorm::client; // 기존 Client와 원래 입력 큐다.
namespace api = netstorm::platform::modding; // 실제 제품 AST/QuickJS다.
// 고정 배포 자산만 읽는다.
std::string Read(const std::filesystem::path& path) { std::ifstream stream(path, std::ios::binary); if (!stream) throw std::runtime_error("검사 자산 읽기 실패"); return {std::istreambuf_iterator<char>(stream), std::istreambuf_iterator<char>()}; }
// 진단 TSV의 한 행을 원시 열로 나눈다.
std::vector<std::string> Split(std::string_view line) {
    std::vector<std::string> fields; std::size_t begin = 0;
    // 빈 마지막 열도 보존한다.
    for (;;) { const auto end = line.find('\t', begin); fields.emplace_back(line.substr(begin, end == line.npos ? line.size() - begin : end - begin)); if (end == line.npos) return fields; begin = end + 1; }
}
// 전체 보고서의 행을 분리하며 게임 처리기를 호출하지 않는다.
std::vector<std::vector<std::string>> Rows(const std::string& text) { std::istringstream stream(text); std::string line; std::vector<std::vector<std::string>> rows; while (std::getline(stream, line)) rows.push_back(Split(line)); return rows; }
// 원문 hex 필드의 little endian DWORD를 비정렬 포인터 없이 읽는다.
std::uint32_t HexDword(const std::string& hex, std::size_t offset) {
    if (hex.size() < (offset + 4) * 2) throw std::runtime_error("Player 덤프 길이 오류"); std::uint32_t value = 0;
    // 네 바이트의 순서를 보존한다.
    for (unsigned byte = 0; byte < 4; ++byte) value |= static_cast<std::uint32_t>(std::stoul(hex.substr((offset + byte) * 2, 2), nullptr, 16)) << (byte * 8U);
    return value;
}
// 원래 사용자 입력과 동일한 누름/뗌만 넣는다.
void Press(Client& client, std::uint32_t code, int x = 100, int y = 100) { client.Input().Push(code, x, y); client.Input().Push(code | InputCode::kRelease, x, y); }
// 실제 등록/부착/표시 상태에서 독립적으로 읽은 UI 관측이다.
struct Ui {
    bool help = false; // 실제 Help 부모의 visible/parent다.
    bool chat = false; // 현재 Console의 visible 비트다.
    bool menu = false; // 현재 GameMenu serial의 실제 등록 여부다.
    std::string text; // 현재 채팅 입력 원문 hex다.
};
// 모드 차단 판정 함수를 재호출하지 않고 기존 원문 보고서로 열린 UI를 확인한다.
Ui ReadUi(const std::string& report) {
    Ui result; std::vector<std::uint32_t> helps; std::map<std::uint32_t, std::pair<std::uint32_t, std::uint32_t>> nodes;
    // 서로 다른 관측 행의 실제 토큰/부모를 연결한다.
    for (const auto& row : Rows(report)) {
        if (row[0] == "raw_modal_node" && row.size() >= 7) nodes[std::stoul(row[1])] = {std::stoul(row[2]), std::stoul(row[6])};
        if (row[0] == "raw_help" && row.size() >= 4) helps.push_back(std::stoul(row[1]));
        if (row[0] == "game_menu_bar" && row.size() >= 3) result.menu = row[2] == "1";
        if (row[0] == "raw_chat_window" && row.size() >= 6) result.chat = (std::stoul(row[2]) & 1U) && std::stoul(row[3]) && (std::stoul(row[5]) & 1U);
        if (row[0] == "raw_chat_input" && row.size() >= 3) result.text = row[2];
    }
    // 반납된 Help 기록을 현재 열린 창으로 세지 않는다.
    for (const auto token : helps) if (const auto found = nodes.find(token); found != nodes.end() && (found->second.first & 1U) && found->second.second) result.help = true;
    return result;
}
// 공개 참가자 값이 기존 원문 덤프의 실제 Player/Brain/동맹/SP와 같은지 검사한다.
Json CheckPlayers(const Json& snapshot, const std::string& dump) {
    std::array<std::string, 9> players; std::vector<std::string> alliances, sp;
    // 기존 덤프의 읽기 전용 행만 사용한다.
    for (const auto& row : Rows(dump)) {
        if (row[0] == "player" && row.size() == 3) players.at(std::stoul(row[1])) = row[2];
        else if (row[0] == "alliances") alliances = row;
        else if (row[0] == "sp") sp = row;
    }
    if (alliances.size() != 82 || sp.size() != 12 || sp[1] != "1") throw std::runtime_error("실제 참가자 덤프 초기화 오류");
    Json expected = Json::MakeArray(); unsigned brains = 0, humans = 0;
    // 참가/Brain은 각각 실제 +50/+b0 필드이며 과거 AI flag만으로 포함하지 않는다.
    for (unsigned owner = 1; owner <= 8; ++owner) {
        const bool human = (HexDword(players[owner], 0x50) & 1U) != 0, brain = HexDword(players[owner], 0xb0) != 0;
        humans += human; brains += brain; if (!human && !brain) continue;
        Json allies = Json::MakeArray();
        // 방향별 원문 동맹 DWORD를 번호순으로 비교한다.
        for (unsigned other = 1; other <= 8; ++other) if (other != owner && std::stoul(alliances[1 + owner * 9 + other])) allies.Push(other);
        const auto power = std::bit_cast<float>(static_cast<std::uint32_t>(std::stoul(sp[3 + owner])));
        expected.Push(Json::MakeObject().Set("owner", owner).Set("stormPower", static_cast<std::uint32_t>(power)).Set("allies", std::move(allies)));
    }
    if (expected.Dump() != snapshot["players"].Dump()) throw std::runtime_error("공개 참가자와 실제 원문 덤프 불일치");
    return Json::MakeObject().Set("players", std::move(expected)).Set("brains", brains).Set("humans", humans);
}
// 공개 API만 쓰는 유한 결과 피드백과 조회 probe다. 직접 게임 변경은 없다.
api::ModPackageResult Probe(const std::filesystem::path& root, const api::ModRuntimeSources& sources, bool controls) {
    const std::string source = controls ? R"js(export default ns => {
      let replies = 0;
      // 같은 사건의 조회 사본과 결과를 로그로 돌려준다.
      function note(event) { ns.log('warn', 'control-probe ' + JSON.stringify({event,state:ns.getState(),players:ns.getPlayers(),selection:ns.getSelection()})); }
      ns.on('sessionStart', event => { note(event); ns.commands.selectPriest(); });
      ns.on('commandResult', event => { note(event); if (++replies < 2048) ns.commands.selectPriest(); });
      ns.on('tick', note); ns.on('sessionEnd', note);
    };)js" : R"js(export default ns => {
      // 실제 AI 참가자 조회만 하며 생산/전투 명령을 만들지 않는다.
      function note(event) { ns.log('warn', 'control-probe ' + JSON.stringify({event,state:ns.getState(),players:ns.getPlayers(),selection:ns.getSelection()})); }
      ns.on('sessionStart', note); ns.on('tick', note); ns.on('sessionEnd', note);
    };)js";
    api::ModPackageValidator validator({sources.api, Read(root / "cpppj/assets/modding/v0/mod-package.js"), Read(root / "cpppj/third_party/acorn/acorn.mjs")});
    const auto package = validator.Validate(Json::MakeObject().Set("format", "netstorm-mod-package").Set("formatVersion", 1)
        .Set("manifest", Json::MakeObject().Set("id", "control.probe").Set("name", "실제 UI/AI 검사").Set("version", "1.0.0").Set("apiVersion", "0.1.0").Set("entry", "main.js"))
        .Set("modules", Json::MakeObject().Set("main.js", source)).Dump());
    if (!package.succeeded) throw std::runtime_error(package.message); return package;
}
} // namespace

// 사용법: netstorm_mod_controls_live <게임자료사본> <빈검사루트> <결과.json> [controls|skirmish].
int main(int argc, char** argv) {
    try {
        if (argc != 5) throw std::invalid_argument("게임 자료/빈 사용자 루트/결과/controls 또는 skirmish를 지정하세요.");
        const auto root = std::filesystem::path(NETSTORM_MOD_LIVE_ROOT), output = std::filesystem::absolute(argv[3]); const std::string mode = argv[4]; const bool controls = mode == "controls";
        if (!controls && mode != "skirmish") throw std::invalid_argument("검사 모드 오류");
        netstorm::platform::ErrorLog::Configure(std::filesystem::absolute(argv[2]) / "logs", "11.01 mod-controls-1407");
        if (!controls) { CampaignTestPlayOptions play; play.allyAi = netstorm::o::AiDifficulty::Normal; play.startSp = 30000; play.enemyStartSp = 2000; ConfigureCampaignTestPlay(play); }
        api::ModRuntimeSources sources{Read(root / "cpppj/assets/modding/v0/mod-api.js"), Read(root / "cpppj/assets/modding/v0/mod-math.js")}; const auto package = Probe(root, sources, controls);
        Json events = Json::MakeArray(), transitions = Json::MakeArray(), faults = Json::MakeArray(), proof; std::uint64_t logOffset = 0; unsigned frame = 0, stage = 0, blocked = 0, queued = 0, checks = 0; bool configured = false, pure = true; double began = 0; std::string chatText;
        // 로그의 새 완성 행만 읽는다. JS에 진단/파일 장치를 공개하지 않는다.
        const auto consume = [&] {
            const auto file = netstorm::platform::ErrorLog::CurrentFile(); if (file.empty()) return;
            std::ifstream stream(file, std::ios::binary); stream.seekg(static_cast<std::streamoff>(logOffset)); std::string line;
            // 현재 phase가 실제 열린 뒤의 결과만 해당 경계 증거로 센다.
            while (std::getline(stream, line)) {
                logOffset += line.size() + 1; const auto at = line.find("control-probe "); if (at == line.npos) continue;
                auto row = Json::Parse(line.substr(at + 14)); if (!row) throw std::runtime_error("실제 probe 로그 JSON 오류");
                row->Set("phase", stage).Set("frame", frame); events.Push(*row);
                // 등록/시작/종료에는 결과가 없고 같은 결과 사건의 모든 요청을 검사한다.
                for (const auto& result : (*row)["event"]["results"].Items()) {
                    if (result["status"].AsString() == "queued") ++queued;
                    else if (result["code"].AsString() == "inputBlocked") ++blocked;
                    else throw std::runtime_error("예상 밖 실제 모드 명령 거절");
                }
            }
        };
        {
            ClientOptions options; options.gameDirectory = std::filesystem::absolute(argv[1]); options.userData.emplace(std::filesystem::absolute(argv[2])); options.noAudio = true; options.forceWindow = true; options.frameLimit = 900; options.screenshot = output.parent_path() / "exit.bmp"; if (controls) options.mission = "Tutorial2";
            options.settings = "WelcomeGiven=1;tellTips=0;autoDemo=0;intro=1;startInFullScreen=0;SCREENW=800;SCREENH=600;sleepPerLoop=1;currentLanguage=english;skirmishAiCount=2;skirmishAi2Ally=1;skirmishAi3Ally=0";
            Client client(std::move(options));
            client.inspectPoll = [](std::uint32_t code) -> std::optional<InputEvent> { return InputEvent{code ? code | InputCode::kRelease : 0, 100, 100}; };
            client.beforeInput = [&](Client& current) {
                ++frame;
                if (stage || frame % 30 || !current.Menu()) return;
                // 초기 안내/스커미시 Start도 실제 현재 버튼을 클릭한다.
                for (const auto label : {"OK", "MORE", "Go!", "Start", "Skirmish", "Campaign"}) if (const auto point = current.Menu()->ControlPoint(label)) { Press(current, InputCode::kLeftButton, point->x, point->y); break; }
            };
            client.afterFrame = [&](Client& current) {
                if (!current.Menu()) return; auto& mods = current.Menu()->Mods();
                if (!configured) { mods.SetNextPackages({package}, sources); mods.fault = [&](const auto& id, const auto&, const auto& message) { faults.Push(Json::MakeObject().Set("id", id).Set("message", message)); }; configured = true; }
                const auto snapshot = mods.Snapshot(); consume();
                if (snapshot["state"]["sessionId"].IsNull()) return;
                if (!began) began = snapshot["state"]["gameSeconds"].AsDouble();
                if (frame % 30 == 0) { const auto before = current.Menu()->SessionStateDump(); const auto copy = mods.Snapshot(); pure = pure && before == current.Menu()->SessionStateDump(); proof = CheckPlayers(copy, before); if (!checks) { std::ofstream native(output.parent_path() / "native-dump.tsv", std::ios::binary); native << before; } ++checks; }
                if (!controls) {
                    if (frame % 120 == 0) { std::ofstream report(output.parent_path() / "latest-report.tsv", std::ios::binary); report << current.Menu()->Report(); }
                    if (snapshot["state"]["gameSeconds"].AsDouble() >= began + 3 && checks >= 2 && proof["brains"].AsInt() == 3) { current.Capture(output.parent_path() / "skirmish.bmp"); stage = 10; current.RequestClose(); }
                    return;
                }
                const auto report = current.Menu()->Report(); const auto ui = ReadUi(report);
                // 실제 관측이 바뀐 뒤에만 다음 단계로 가며 성공 상태를 합성하지 않는다.
                const auto move = [&](unsigned next, std::string label) { transitions.Push(Json::MakeObject().Set("stage", stage).Set("next", next).Set("label", label).Set("frame", frame).Set("blocked", blocked).Set("queued", queued).Set("help", ui.help).Set("chat", ui.chat).Set("menu", ui.menu).Set("text", ui.text)); stage = next; blocked = queued = 0; };
                if (!stage && !current.Paused() && !snapshot["selection"].IsNull() && queued >= 3) { Press(current, 0x700000U); move(1, "help-opening"); }
                else if (stage == 1 && ui.help) { current.Capture(output.parent_path() / "help.bmp"); move(2, "help-active"); }
                else if (stage == 2 && blocked >= 3) { if (queued) throw std::runtime_error("도움말 중 모드 입력 수용"); const auto point = current.Menu()->ControlPoint("OK"); if (!point) throw std::runtime_error("현재 Help OK 버튼 좌표 누락"); Press(current, InputCode::kLeftButton, point->x, point->y); move(3, "help-closing"); }
                else if (stage == 3 && !ui.help && !current.Paused()) { Press(current, 13); move(4, "chat-opening"); }
                else if (stage == 4 && ui.chat) { chatText = ui.text; current.Capture(output.parent_path() / "chat.bmp"); move(5, "chat-active"); }
                else if (stage == 5 && blocked >= 3) { if (queued || ui.text != chatText) throw std::runtime_error("채팅 중 모드 입력/본문 변경"); Press(current, InputCode::kControl | 8U); Press(current, 13); move(6, "chat-closing"); } // 실제 Ctrl+Backspace/빈 Enter로 본문을 보내지 않고 입력줄을 닫는다.
                else if (stage == 6 && !ui.chat && !current.Paused()) { Press(current, 27); move(7, "menu-opening"); }
                else if (stage == 7 && ui.menu) { current.Capture(output.parent_path() / "menu.bmp"); move(8, "menu-active"); }
                else if (stage == 8 && blocked >= 3) { if (queued) throw std::runtime_error("메뉴 중 모드 입력 수용"); Press(current, 27); move(9, "menu-closing"); }
                else if (stage == 9 && !ui.menu && !ui.help && !ui.chat && !current.Paused() && queued >= 3) { move(10, "resumed"); current.RequestClose(); }
                if (frame % 120 == 0) { std::ofstream state(output.parent_path() / "latest-report.tsv", std::ios::binary); state << report; }
            };
            if (client.Run()) throw std::runtime_error("실제 Client 종료 코드 오류");
        }
        consume();
        const auto result = Json::MakeObject().Set("mode", mode).Set("frames", frame).Set("stage", stage).Set("queryChecks", checks).Set("queryPure", pure).Set("nativeProof", proof).Set("faults", faults).Set("events", events).Set("transitions", transitions);
        std::ofstream stream(output, std::ios::binary); stream << result.Dump(); if (!stream) throw std::runtime_error("검사 결과 쓰기 실패");
        std::cout << "mod-controls " << mode << " stage=" << stage << " frames=" << frame << " checks=" << checks << '\n';
        return stage == 10 && pure && checks && faults.Items().empty() ? 0 : 2;
    } catch (const std::exception& error) { std::cerr << error.what() << '\n'; return 1; }
}
