// 공개 RawSurfaceStorage의 장기 DependForms(감시 쌍 생성·부모 삭제 통지·World 알림 대여)와 NotifyDependency 분배를 관측한다. (2026-12-07 WB04-E1821)
// E1819 관측 장면(DeletionProbeScene)을 같은 번역 단위에 포함해 재사용하며, 윈드 아비어리 장면은 E1820 probe의 것과 같다.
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


namespace { // 이 관측에서만 쓰는 보조 함수다.
// 생성된 쌍의 Form 슬롯과 부모/watcher 상태를 한 칸으로 기록한다.
std::string PairState(DeletionProbeScene& s, o::Sid watched, o::Sid watcher, o::DependFormPair pair) {
    std::ostringstream out;
    auto& st = s.storage;
    out << unsigned(st->pool.Slot(watched)[11]) << ',' << unsigned(st->pool.Slot(watcher)[11]) << ','
        << unsigned(st->pool.Slot(pair.watchedForm)[11]) << ',' << unsigned(st->pool.Slot(pair.watcherForm)[11]) << ','
        << Read32(st->pool.Slot(pair.watchedForm), 0) << ',' << st->BaseDestroy().PreDepth() << ',' << st->BaseDestroy().PostDepth();
    return out.str();
}
} // 보조 함수 범위다.

// originals를 읽기 전용 자산 경로로 받아 장기 감시 본체의 공개 관측을 TSV로 출력한다.
int main(int argc, char** argv) {
    std::cout << std::unitbuf;
    std::cerr << std::unitbuf;
    try {
        if (argc != 2) throw std::runtime_error("originals root required");
        o::BaseFileSystem files(argv[1]);
        files.RegisterArchive(std::filesystem::path(argv[1]) / "netstorm.tarc");
        c::GameAssets assets(files, o::OriginalEdition::Patch1078);

        // 감시 쌍을 만든 뒤 상대 부모 삭제·Form 루트 삭제·Remove·Has를 같은 공개 경로로 관찰한다.
        for (const auto mode : {"create", "has", "destroy_watched_asset", "destroy_watched_ret8", "destroy_form_root", "destroy_watcher", "remove", "remove_reverse", "create_server", "destroy_server"}) {
            DeletionProbeScene s(assets);
            const std::string_view m = mode;
            const bool serverSide = m.ends_with("_server"); // 서버 번호 부모는 Form을 flags0으로 만들어 실제 Pop 전송을 선택한다.
            const auto serverAsset = [&](std::uint32_t table, float x) { const auto sid = s.storage->CreateAsset(s.TypeForVtable(table), 0U); auto raw = s.storage->pool.AllocatedBytes(sid); raw[34] = 1; Put(raw, 14, std::bit_cast<std::uint32_t>(x)); Put(raw, 18, std::bit_cast<std::uint32_t>(x)); return sid; };
            const auto watched = serverSide ? serverAsset(0x501dd0U, 100.0f) : s.Asset(0x501dd0U, 1, 100.0f, 100.0f, 0);
            const auto watcher = serverSide ? serverAsset(0x50eb98U, 110.0f) : s.Asset(m == "destroy_watched_ret8" ? 0x501dd0U : 0x50eb98U, 1, 110.0f, 110.0f, 0);
            s.trace.clear();
            o::DependFormPair pair{};
            std::string extra = "-";
            bool result{};
            const auto error = Capture([&] {
                pair = s.storage->DependForms().Create(watched, watcher);
                s.trace += "created;";
                if (m == "has") extra = std::to_string(s.storage->DependForms().Has(watched, watcher)) + std::to_string(s.storage->DependForms().Has(watcher, watched));
                if (m == "destroy_watched_asset" || m == "destroy_watched_ret8") result = s.storage->DestroyAsset(watched, 0x10U);
                if (m == "destroy_form_root") result = s.storage->DestroyAsset(pair.watchedForm, 0x10U);
                if (m == "destroy_watcher") result = s.storage->DestroyAsset(watcher, 0x10U);
                if (m == "remove") s.storage->DependForms().Remove(watcher, watched, 0x10U);
                if (m == "remove_reverse") s.storage->DependForms().Remove(watched, watcher, 0x10U);
                if (m == "destroy_server") result = s.storage->DestroyAsset(watched, 0x10U);
            });
            std::cout << "pair\t" << m << '\t' << result << '\t' << Hex(error) << '\t' << Hex(s.trace) << '\t' << PairState(s, watched, watcher, pair) << ',' << extra << "\t-\n";
        }

        // World의 알림 대여: 정상 pin·pin 누락·pin이 빈 소유자·빈 알림·만료·중복 등록의 선택 순서와 첫 예외를 관찰한다.
        for (const auto mode : {"rt_ok", "rt_nopin", "rt_pin_null", "rt_empty_notice", "rt_expired", "rt_dup", "rt_throw"}) {
            DeletionProbeScene s(assets);
            const std::string_view m = mode;
            const auto watched = s.Asset(0x501dd0U, 1, 100.0f, 100.0f, 0);
            const auto watcher = s.Asset(0x50eb98U, 1, 110.0f, 110.0f, 0);
            auto runtime = std::make_shared<c::RawSurfaceDependBindings>();
            if (m != "rt_empty_notice") runtime->notice = [&s, m](auto w, auto wd, auto f) { s.trace += "notice:" + std::to_string(w.value) + ":" + std::to_string(wd.value) + ":" + std::to_string(f.value) + ";"; if (m == "rt_throw") throw std::runtime_error("notice boom"); };
            if (m != "rt_nopin") runtime->pin = [&s, m]() -> std::shared_ptr<void> { s.trace += "pin;"; return m == "rt_pin_null" ? std::shared_ptr<void>{} : s.pinAnchor; };
            std::string dup = "-";
            s.storage->BindDependRuntime(runtime);
            if (m == "rt_dup") dup = Hex(Capture([&] { s.storage->BindDependRuntime(std::make_shared<c::RawSurfaceDependBindings>()); }));
            if (m == "rt_expired") runtime.reset();
            bool result{};
            o::DependFormPair pair{};
            const auto error = Capture([&] {
                pair = s.storage->DependForms().Create(watched, watcher);
                s.trace += "created;";
                result = s.storage->DestroyAsset(watched, 0x10U);
            });
            std::cout << "runtime\t" << m << '\t' << result << '\t' << Hex(error) << '\t' << Hex(s.trace) << '\t' << PairState(s, watched, watcher, pair) << ',' << dup << "\t-\n";
        }

        // 수신자 VT별 NotifyDependency 직접 선택: 자산, 세 빈 Form 표, Process Form, 미지 VT.
        for (const auto table : {0x501dd0U, 0x50eb98U, 0x512110U, 0x512188U, 0x512208U, 0xdeadbeefU}) {
            DeletionProbeScene s(assets);
            const auto receiver = s.Asset(0x50eb98U, 1, 100.0f, 100.0f, 0);
            Put(s.storage->pool.AllocatedBytes(receiver), 0, table);
            if (table == 0x501dd0U || table == 0x50eb98U) { /* 실제 자산 VT로 다시 만든다. */ }
            const auto sid = (table == 0x501dd0U || table == 0x50eb98U) ? s.Asset(table, 1, 120.0f, 120.0f, 0) : receiver;
            s.trace.clear();
            const auto error = Capture([&] { s.storage->NotifyDependency(sid, o::Sid{7}, o::Sid{9}); });
            std::cout << "notify\tvt_" << table << "\t0\t" << (error.empty() ? "-" : "ERR") << '\t' << Hex(s.trace) << '\t' << unsigned(s.storage->pool.Slot(sid)[11]) << "\t-\n";
        }

        // Process Form 수신자(윈드 아비어리)는 서버 관문과 현재 PID의 실제 통지를 선택한다.
        for (const bool server : {true, false}) {
            AviaryCase c(assets, true);
            c.scene.storage->Authority()->server = server;
            const auto error = Capture([&] { c.scene.storage->NotifyDependency(c.form, o::Sid{7}, o::Sid{9}); });
            std::cout << "notify\tprocess_" << server << "\t0\t" << (error.empty() ? "-" : "ERR") << '\t' << Hex(c.scene.trace) << '\t' << c.State(c.process) << "\t-\n";
        }
        return 0;
    } catch (const std::exception& error) {
        std::cerr << error.what() << '\n';
        return 1;
    }
}
