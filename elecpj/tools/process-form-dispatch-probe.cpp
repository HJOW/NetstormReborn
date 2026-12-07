// 공개 RawSurfaceStorage의 장기 ProcessFormDispatch가 실제 Process Host·자산 가상 삭제·선택 해제를 같은 깊이로 분배하는 순서를 관측한다. (2026-12-07 WB04-E1820)
// 기존 E1819 관측 장면(DeletionProbeScene)을 그대로 재사용하기 위해 그 파일의 main만 이름을 바꿔 같은 번역 단위에 포함한다.
#define main AssetDeletionProbeMain
#include "asset-deletion-probe.cpp"
#undef main

namespace { // 이 관측에서만 쓰는 Process Form 보조 구조를 실행 파일 내부에 둔다.

// 실제 윈드/선 아비어리 Process를 자산 홈에 부착한 장면이다. 논리/필드는 저장소보다 늦게 만들어 먼저 소멸한다.
struct AviaryCase {
    DeletionProbeScene scene; // 모든 호출이 공유하는 실제 장기 저장소다.
    o::Sid home{}; // 부모 자산이다.
    o::Sid form{}; // 부착 뒤 만들어진 Process Form이다.
    o::SquidProcess* process{}; // Kernel이 소유한 현재 프로세스 주소이며 삭제 뒤에는 주소 비교에만 쓴다.
    std::unique_ptr<o::RawWindAviaryProcess> windLogic; // 윈드 논리다.
    std::unique_ptr<o::WindAviaryProcessFields> windFields; // 윈드 필드다.
    std::unique_ptr<o::RawSunAviaryProcess> sunLogic; // 선 논리다.
    std::unique_ptr<o::SunAviaryProcessFields> sunFields; // 선 필드다.

    // kind가 wind이면 윈드, 아니면 선 아비어리를 홈에 부착한다.
    AviaryCase(c::GameAssets& assets, bool wind, std::string_view setup = "full") : scene(assets, setup) {
        auto& s = scene;
        if (wind) {
            home = s.Asset(0x509aa0U, 1, 24.0f, 24.0f, 0);
            windLogic.reset(new o::RawWindAviaryProcess(s.storage->pool, {
                s.storage->ownerMode.fort,
                o::RawCheckingFlag(s.storage->GameAux()->MissionSettings()[3]),
                s.storage->Authority()->server,
                s.storage->Authority()->boss,
                s.gameplay->world.editor,
                o::RawCheckingFlag(s.gameplay->AiDebug().Checking()),
                s.storage->Processes().State().now,
                s.storage->GameAux()->WindAviaryProcessType(),
                s.storage->GameAux()->WindFlyerType(),
                s.storage->GameAux()->StateNotifyType(),
            }, {}));
            windFields = std::make_unique<o::WindAviaryProcessFields>();
            o::RawWindAviaryState::Initialize(*windFields, s.storage->Authority()->server, s.storage->Processes().State().now);
            process = s.storage->Processes().Host().Attach(std::make_unique<o::WindAviaryProcess>(*windLogic, *windFields), s.storage->GameAux()->WindAviaryProcessType(), home, 8);
        } else {
            home = s.Asset(0x509930U, 1, 20.0f, 20.0f, 0);
            sunLogic.reset(new o::RawSunAviaryProcess(s.storage->pool, {
                s.storage->Authority()->server,
                s.gameplay->world.editor,
                o::RawCheckingFlag(s.gameplay->AiDebug().Checking()),
                s.storage->Processes().State().now,
                s.storage->GameAux()->SunAviaryProcessType(),
                s.storage->GameAux()->SunFlyerType(),
            }, {}));
            sunFields = std::make_unique<o::SunAviaryProcessFields>();
            sunLogic->Initialize(*sunFields);
            process = s.storage->Processes().Host().Attach(std::make_unique<o::SunAviaryProcess>(*sunLogic, *sunFields), s.storage->GameAux()->SunAviaryProcessType(), home, 8);
        }
        if (!process) throw std::runtime_error("aviary attach failed");
        form = process->Form();
        s.trace.clear();
    }

    // 현재 홈/Form 상태 바이트·Kernel 등록·선택·깊이·목록을 한 칸으로 기록한다.
    std::string State(const o::SquidProcess* original) {
        auto& st = scene.storage;
        std::ostringstream out;
        out << unsigned(st->pool.Slot(home)[11]) << ',' << unsigned(st->pool.Slot(form)[11]) << ','
            << (st->Processes().Host().FromForm(form) == original) << ',' << scene.gameplay->selection.selected << ','
            << st->BaseDestroy().PreDepth() << ',' << st->BaseDestroy().PostDepth() << ',' << Read32(st->pool.Slot(form), 0);
        return out.str();
    }
};
} // 이 관측의 보조 구조 범위다.

// originals를 읽기 전용 자산 경로로 받아 장기 Process Form 분배의 공개 관측을 TSV로 출력한다.
int main(int argc, char** argv) {
    std::cout << std::unitbuf;
    std::cerr << std::unitbuf;
    try {
        if (argc != 2) throw std::runtime_error("originals root required");
        o::BaseFileSystem files(argv[1]);
        files.RegisterArchive(std::filesystem::path(argv[1]) / "netstorm.tarc");
        c::GameAssets assets(files, o::OriginalEdition::Patch1078);

        // 윈드/선 아비어리의 홈 삭제(종속 Form 연쇄)·Form 루트 삭제·플래그·선택 상태를 같은 공개 DestroyAsset로 관찰한다.
        for (const bool wind : {true, false}) {
            for (const auto mode : {"home", "home_flags0", "form", "form_flags0", "form_selected", "home_selected", "form_clear_fail", "kill", "kill_nonboss"}) {
                AviaryCase c(assets, wind);
                const std::string name = std::string(wind ? "wind_" : "sun_") + mode;
                auto& s = c.scene;
                const auto* original = c.process;
                const std::string_view m = mode;
                if (m == "form_selected") s.gameplay->selection.selected = c.form.value;
                if (m == "home_selected") s.gameplay->selection.selected = c.home.value;
                if (m == "form_clear_fail") { s.gameplay->selection.selected = c.form.value; s.failClear = true; }
                if (m == "kill_nonboss") s.storage->Authority()->boss = false;
                bool result{};
                const auto error = Capture([&] {
                    if (m == "kill" || m == "kill_nonboss") { s.storage->Processes().Host().Kill(*c.process, 0x10U); return; }
                    const auto target = m.starts_with("home") ? c.home : c.form;
                    const std::uint32_t flags = m.ends_with("flags0") ? 0U : 0x10U;
                    result = s.storage->DestroyAsset(target, flags);
                });
                std::cout << "form\t" << name << '\t' << result << '\t' << Hex(error) << '\t' << Hex(s.trace) << '\t' << c.State(original) << "\t-\n";
            }
        }

        // Host 훅의 전체 선택 DWORD가 같은 장기 분배기를 거쳐 현재 선택을 그대로 읽는지 확인한다.
        for (const auto value : {0U, 0x1234U, 0xfedcba98U}) {
            AviaryCase c(assets, true);
            auto& s = c.scene;
            s.gameplay->selection.selected = value;
            std::uint32_t read{};
            const auto error = Capture([&] { read = s.storage->Processes().Host().Hooks().selectedRaw(); });
            std::cout << "select\tselected_" << value << '\t' << read << '\t' << Hex(error) << '\t' << Hex(s.trace) << "\t-\t-\n";
        }

        // 자산 홈의 실제 VT가 아닌 알 수 없는 값은 호스트에서 실행하지 않고 첫 오류에서 멈춘다.
        for (const auto bad : {0xdeadbeefU, 0U}) {
            DeletionProbeScene s(assets);
            const auto sid = s.Asset(0x50eb98U);
            Put(s.storage->pool.AllocatedBytes(sid), 0, bad);
            s.trace.clear();
            bool result{};
            const auto error = Capture([&] { result = s.storage->DestroyAsset(sid, 0x10U); });
            std::cout << "route\tbad_vt_" << bad << '\t' << result << '\t' << (error.empty() ? "-" : "ERR") << '\t' << Hex(s.trace) << '\t'
                      << unsigned(s.storage->pool.Slot(sid)[11]) << ',' << s.storage->BaseDestroy().PreDepth() << ',' << s.storage->BaseDestroy().PostDepth() << "\t-\n";
        }

        // 최초 Host 앞 장치 누락의 실제 계약이다. 현재 삭제 대여가 살아 있으면 기존 장치를 그대로 쓴다.
        {
            DeletionProbeScene s(assets);
            const auto sid = s.Asset(0x50eb98U);
            s.trace.clear();
            bool result{};
            const auto error = Capture([&] { result = s.storage->DestroyAsset(sid, 0x10U); });
            std::cout << "route\tplain_asset\t" << result << '\t' << Hex(error) << '\t' << Hex(s.trace) << '\t'
                      << unsigned(s.storage->pool.Slot(sid)[11]) << "\t-\n";
        }
        return 0;
    } catch (const std::exception& error) {
        std::cerr << error.what() << '\n';
        return 1;
    }
}
