// 공개 RawSurfaceStorage의 장기 GumpForms(UI Form 생성·소유 ID·부모 삭제 통지)와 World/UI 등록표 알림 선택·pin 수명을 관측한다. (2026-12-07 WB04-E1822)
// E1819 관측 장면(DeletionProbeScene)을 같은 번역 단위에 포함해 재사용한다.
#define main AssetDeletionProbeMain
#include "asset-deletion-probe.cpp"
#undef main


namespace { // 이 관측에서만 쓰는 보조 구조다.
// pin 소유자의 소멸을 효과 순서에 기록하는 실제 shared_ptr이다.
std::shared_ptr<void> TracedPin(DeletionProbeScene& s, std::string label) {
    return std::shared_ptr<void>(new int(1), [&s, label](void* p) { s.trace += "unpin:" + label + ";"; delete static_cast<int*>(p); });
}
} // 보조 구조 범위다.

// originals를 읽기 전용 자산 경로로 받아 장기 UI 본체의 공개 관측을 TSV로 출력한다.
int main(int argc, char** argv) {
    std::cout << std::unitbuf;
    std::cerr << std::unitbuf;
    try {
        if (argc != 2) throw std::runtime_error("originals root required");
        o::BaseFileSystem files(argv[1]);
        files.RegisterArchive(std::filesystem::path(argv[1]) / "netstorm.tarc");
        c::GameAssets assets(files, o::OriginalEdition::Patch1078);

        // 소유 ID가 있는 Gump Form을 부모에 붙인 뒤 부모 삭제·Form 루트 삭제·직접 Notify가 고르는 알림과 pin 수명을 관찰한다.
        for (const auto mode : {"none", "world_ok", "world_nopin", "world_nonotice", "ui_only", "both", "ui_pin_null", "world_pin_throw", "ui_pin_throw", "notice_throw", "owner0", "form_root", "notify_direct", "world_pin_null", "type_current"}) {
            DeletionProbeScene s(assets);
            const std::string_view m = mode;
            const auto parent = s.Asset(0x50eb98U, 1, 100.0f, 100.0f, 0);
            if (m == "type_current") s.storage->containedGumpType = 3U;
            o::Sid form{};
            std::shared_ptr<c::RawSurfaceGumpBindings> world, ui;
            const auto makeNotice = [&s, m](std::string label) { return [&s, m, label](std::uint32_t owner, o::Sid sid) { s.trace += "notice:" + label + ":" + std::to_string(owner) + ":" + std::to_string(sid.value) + ";"; if (m == "notice_throw") throw std::runtime_error("gump boom"); }; };
            if (m == "world_ok" || m == "world_nopin" || m == "world_nonotice" || m == "both" || m == "world_pin_throw" || m == "notice_throw" || m == "world_pin_null" || m == "notify_direct" || m == "form_root" || m == "owner0") {
                world = std::make_shared<c::RawSurfaceGumpBindings>();
                if (m != "world_nonotice") world->notice = makeNotice("world");
                if (m != "world_nopin") world->pin = [&s, m]() -> std::shared_ptr<void> { s.trace += "pin:world;"; if (m == "world_pin_throw") throw std::runtime_error("world pin boom"); return m == "world_pin_null" ? std::shared_ptr<void>{} : TracedPin(s, "world"); };
                s.storage->BindGumpRuntime(world);
            }
            if (m == "ui_only" || m == "both" || m == "ui_pin_null" || m == "ui_pin_throw" || m == "notify_direct") {
                ui = std::make_shared<c::RawSurfaceGumpBindings>();
                ui->notice = makeNotice("ui");
                ui->pin = [&s, m]() -> std::shared_ptr<void> { s.trace += "pin:ui;"; if (m == "ui_pin_throw") throw std::runtime_error("ui pin boom"); return m == "ui_pin_null" ? std::shared_ptr<void>{} : TracedPin(s, "ui"); };
                s.storage->BindGumpUiRuntime(ui);
            }
            bool result{};
            const auto error = Capture([&] {
                form = s.storage->GumpForms().Create(2U);
                s.storage->GumpForms().SetOwner(form, m == "owner0" ? 0U : 0x80010001U);
                s.storage->GumpForms().Attach(form, parent, 0U);
                s.trace += "attached;";
                if (m == "form_root") result = s.storage->DestroyAsset(form, 0x10U);
                else if (m == "notify_direct") s.storage->GumpForms().Notify(form);
                else result = s.storage->DestroyAsset(parent, 0x10U);
            });
            std::ostringstream state;
            state << unsigned(s.storage->pool.Slot(parent)[11]) << ',' << unsigned(s.storage->pool.Slot(form)[11]) << ',' << Read32(s.storage->pool.Slot(form), 0) << ','
                  << s.storage->BaseDestroy().PreDepth() << ',' << s.storage->BaseDestroy().PostDepth();
            std::cout << "gump\t" << m << '\t' << result << '\t' << Hex(error) << '\t' << Hex(s.trace) << '\t' << state.str() << "\t-\n";
        }

        // 대여 등록의 누락/중복 계약이다. 실패는 현재 등록을 바꾸지 않는다.
        {
            DeletionProbeScene s(assets);
            auto w1 = std::make_shared<c::RawSurfaceGumpBindings>();
            auto ui1 = std::make_shared<c::RawSurfaceGumpBindings>();
            ui1->notice = [](auto, auto) {}; ui1->pin = []() -> std::shared_ptr<void> { return std::make_shared<int>(1); };
            const auto noNotice = std::make_shared<c::RawSurfaceGumpBindings>(); noNotice->pin = ui1->pin;
            const auto noPin = std::make_shared<c::RawSurfaceGumpBindings>(); noPin->notice = ui1->notice;
            const std::array<std::pair<std::string_view, std::string>, 8> checks{{
                {"world_null", Capture([&] { s.storage->BindGumpRuntime({}); })},
                {"world_first", Capture([&] { s.storage->BindGumpRuntime(w1); })},
                {"world_dup", Capture([&] { s.storage->BindGumpRuntime(std::make_shared<c::RawSurfaceGumpBindings>()); })},
                {"ui_nonotice", Capture([&] { s.storage->BindGumpUiRuntime(noNotice); })},
                {"ui_nopin", Capture([&] { s.storage->BindGumpUiRuntime(noPin); })},
                {"ui_first", Capture([&] { s.storage->BindGumpUiRuntime(ui1); })},
                {"ui_dup", Capture([&] { s.storage->BindGumpUiRuntime(ui1); })},
                {"forms_getter", Capture([&] { static_cast<void>(s.storage->GumpForms()); })},
            }};
            for (const auto& [name, err] : checks) std::cout << "bind\t" << name << "\t0\t" << (err.empty() ? "-" : "ERR") << "\t-\t0\t-\n";
        }
        return 0;
    } catch (const std::exception& error) {
        std::cerr << error.what() << '\n';
        return 1;
    }
}
