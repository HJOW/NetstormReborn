// 실제 창/OS 시계/원래 입력으로 미션별 모드 수명을 확인하는 고정 목적 개발 도구다.
#include "client/ClientMods.h"
#include "client/ClientMain.h"
#include "client/ClientLocalStateGlobals.h"
#include "client/ClientGameplayGlobals.h"
#include "client/ClientTimeSource.h"
#include "client/MissionGuideInput.h"
#include "client/UberGump.h"
#include "platform/ErrorLog.h"
#include "platform/UserDataRoot.h"
#include <filesystem>
#include <fstream>
#include <iostream>
#include <iterator>
#include <set>

namespace { // 사용자 JS/경로를 실행 인수로 받지 않는 고정 검사 장치다.
using netstorm::platform::Json; // 실제 공개 값 사본의 출력이다.
namespace api = netstorm::platform::modding; // 제품 AST/QuickJS 실행기를 사용한다.
using namespace netstorm::client; // 기존 Client/입력 큐다.
// 신뢰 저장소 자산만 읽고 게임 데이터에는 쓰지 않는다.
std::string Read(const std::filesystem::path& path) { std::ifstream file(path, std::ios::binary); if (!file) throw std::runtime_error("검사 신뢰 자산 읽기 실패"); return {std::istreambuf_iterator<char>(file), std::istreambuf_iterator<char>()}; }
// 단일 고정 probe는 값 조회/기존 P 키/정규화 결과만 관찰한다.
api::ModPackageResult Probe(const std::filesystem::path& root, const api::ModRuntimeSources& sources) {
    api::ModPackageValidator validator({sources.api, Read(root / "cpppj/assets/modding/v0/mod-package.js"), Read(root / "cpppj/third_party/acorn/acorn.mjs")});
    const std::string source = R"js(export default ns => {
      let selected = false;
      // 실제 사건에서 같은 공개 조회값을 진단 로그로 남긴다.
      function note(event) { ns.log('warn', 'live-probe ' + JSON.stringify({event, state: ns.getState(), players: ns.getPlayers(), selection: ns.getSelection()})); }
      ns.on('sessionStart', event => { note(event); ns.commands.selectPriest(); });
      ns.on('commandResult', note);
      ns.on('tick', event => { note(event); if (!selected) { selected = true; ns.commands.selectPriest(); } });
      ns.on('sessionEnd', note);
    };)js";
    const auto result = validator.Validate(Json::MakeObject().Set("format", "netstorm-mod-package").Set("formatVersion", 1)
        .Set("manifest", Json::MakeObject().Set("id", "live.probe").Set("name", "실제 미션 검사").Set("version", "1.0.0").Set("apiVersion", "0.1.0").Set("entry", "main.js"))
        .Set("modules", Json::MakeObject().Set("main.js", source)).Dump());
    if (!result.succeeded) throw std::runtime_error(result.message); return result;
}
// 기존 사람 입력과 같은 누름/뗌 두 사건만 큐에 넣는다.
void Press(Client& client, std::uint32_t key, int x = 100, int y = 100) { client.Input().Push(key, x, y); client.Input().Push(key | InputCode::kRelease, x, y); }
} // namespace

// 사용법: netstorm_mod_client_live <게임자료사본> <빈검사루트> <결과.json> [normal|forced|fixed].
int main(int argc, char** argv) {
    try {
        if (argc < 4 || argc > 5) throw std::invalid_argument("게임 자료 사본/검사 루트/결과 경로와 선택 모드를 지정하세요.");
        const auto root = std::filesystem::path(NETSTORM_MOD_LIVE_ROOT); const auto user = std::filesystem::absolute(argv[2]); const std::string mode = argc == 5 ? argv[4] : "normal";
        if (mode != "normal" && mode != "forced" && mode != "fixed") throw std::invalid_argument("검사 모드 오류");
        netstorm::platform::ErrorLog::Configure(user / "logs", "11.01 mod-live-1405");
        if (mode == "fixed") EnableFixedClientTime({16});
        api::ModRuntimeSources sources{Read(root / "cpppj/assets/modding/v0/mod-api.js"), Read(root / "cpppj/assets/modding/v0/mod-math.js")}; const auto probe = Probe(root, sources);
        Json samples = Json::MakeArray(), faults = Json::MakeArray(), network = Json::MakeArray(); std::set<std::string> ids; // 세션 진입 때 실제 네트워크 옵션도 값으로 기록한다.
        bool installed = false, forcedOff = false, sawSelection = false, queryPure = true; unsigned stage = 0, frame = 0, pureChecks = 0; double start = 0; std::string id;
        {
            ClientOptions options; options.gameDirectory = std::filesystem::absolute(argv[1]); options.userData.emplace(user); options.noAudio = true; options.forceWindow = true; options.forceModsOff = mode == "forced"; options.frameLimit = mode == "normal" ? 2400 : 120; options.mission = "Tutorial1";
            options.settings = "WelcomeGiven=1;tellTips=0;autoDemo=0;intro=1;startInFullScreen=0;SCREENW=800;SCREENH=600;sleepPerLoop=1;maxFps=60";
            Client client(std::move(options));
            client.inspectPoll = [](std::uint32_t code) -> std::optional<InputEvent> { return InputEvent{code ? code | InputCode::kRelease : 0, 100, 100}; };
            client.beforeInput = [&](Client& current) {
                ++frame;
                if (frame % 30 == 0 && current.Menu()) {
                    bool clicked = false;
                    // 실제 현재 버튼이 있을 때만 일반 클릭으로 안내를 닫는다.
                    for (const auto label : {"OK", "MORE", "Continue", "Begin", "Start", "Play Early Missions"}) if (const auto point = current.Menu()->ControlPoint(label)) { Press(current, InputCode::kLeftButton, point->x, point->y); clicked = true; break; }
                    if (!clicked && current.Paused()) Press(current, 0x200000U);
                }
            };
            client.afterFrame = [&](Client& current) {
                if (!current.Menu()) return;
                auto& mods = current.Menu()->Mods();
                if (!installed) { forcedOff = mods.ForcedOff(); mods.SetNextPackages({probe}, sources); mods.fault = [&](const auto& name, const auto&, const auto& message) { faults.Push(Json::MakeObject().Set("id", name).Set("message", message)); }; installed = true; }
                const auto before = frame % 60 == 0 ? current.Menu()->SessionStateDump() : std::string{};
                const auto snapshot = mods.Snapshot(); const auto next = snapshot["state"]["sessionId"].AsString();
                if (!before.empty()) { ++pureChecks; queryPure = queryPure && before == current.Menu()->SessionStateDump(); }
                if (!next.empty() && next != id) { id = next; ids.insert(id); start = snapshot["state"]["gameSeconds"].AsDouble(); samples.Push(snapshot);network.Push(Json::MakeObject().Set("sessionId",id).Set("simulconnect",current.LocalStateGlobals()->Simulconnect()).Set("localGamePort",current.GameplayGlobals()->GameServerPort())); } // 옵션을 덮어쓰지 않고 같은 실제 전역만 관측한다.
                if (!snapshot["selection"].IsNull() && !sawSelection) { sawSelection = true; current.Capture(std::filesystem::path(argv[3]).parent_path() / "selected.bmp"); }
                if (frame % 60 == 0) samples.Push(snapshot);
                if (mode != "normal" || next.empty() || current.Paused() || snapshot["state"]["gameSeconds"].AsDouble() < start + 4) return;
                if (!stage) { stage = 1; start = 1e30; current.Input().Push(kMissionReloadCommand, 0, 0); }
                else if (stage == 1 && ids.size() >= 2) { stage = 2; start = 1e30; current.Menu()->StartMission("Tutorial2"); }
                else if (stage == 2 && ids.size() >= 3) { stage = 3; current.RequestClose(); }
            };
            const auto result = client.Run(); if (result) throw std::runtime_error("실제 Client 종료 코드 오류");
        }
        const auto result = Json::MakeObject().Set("mode", mode).Set("forcedOff", forcedOff).Set("frames", frame).Set("sessions", static_cast<std::uint32_t>(ids.size())).Set("stage", stage).Set("selection", sawSelection).Set("queryPure", queryPure).Set("queryChecks", pureChecks).Set("faults", std::move(faults)).Set("samples", std::move(samples)).Set("networkOptions",std::move(network)).Set("log", netstorm::platform::ErrorLog::CurrentFile().string());
        std::ofstream output(std::filesystem::path(argv[3]), std::ios::binary); output << result.Dump(); if (!output) throw std::runtime_error("실제 검사 결과 쓰기 실패");
        std::cout << "mod-live " << mode << " sessions=" << ids.size() << " stage=" << stage << " selection=" << sawSelection << '\n';
        return mode == "normal" ? (ids.size() == 3 && stage == 3 && sawSelection && queryPure && pureChecks ? 0 : 2) : (forcedOff && ids.empty() && queryPure ? 0 : 3);
    } catch (const std::exception& error) { std::cerr << error.what() << '\n'; return 1; }
}
