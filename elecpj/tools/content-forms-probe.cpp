// 공개 RawSurfaceStorage의 장기 ContentForms(정렬 부착)·ContentLifetime(너겟 수입/삭제)·NoticeContent(부모 통지)를 관측한다. (2026-12-07 WB04-E1823)
// E1819 관측 장면(DeletionProbeScene)을 같은 번역 단위에 포함해 재사용한다.
#define main AssetDeletionProbeMain
#include "asset-deletion-probe.cpp"
#undef main

namespace { // 이 관측에서만 쓰는 보조 구조다.
// pin 소유자의 소멸을 효과 순서에 기록하는 실제 shared_ptr이다.
std::shared_ptr<void> TracedPin(DeletionProbeScene& s, std::string label) {
    return std::shared_ptr<void>(new int(1), [&s, label](void* p) { s.trace += "unpin:" + label + ";"; delete static_cast<int*>(p); });
}

// 장기 Content 현재 전역(커서·로컬 Player·내용물 번호)의 실제 주소 소유자와 효과 기록을 묶는다.
struct ContentEnv {
    std::shared_ptr<std::uint32_t> cursor = std::make_shared<std::uint32_t>(0); // 현재 preview/커서 DWORD다.
    std::shared_ptr<std::uint32_t> localOwner = std::make_shared<std::uint32_t>(1); // 현재 로컬 Player DWORD다.
    std::shared_ptr<std::uint32_t> contentType = std::make_shared<std::uint32_t>(6); // 현재 내용물 TYPE DWORD다.
};

// 최초 Content 장치를 연결한다(첫 공통 해제 앞). 효과는 trace에만 남긴다.
void BindContent(DeletionProbeScene& s, ContentEnv& env, bool failCursor = false) {
    c::RawSurfaceContentDevices devices;
    devices.cursor = env.cursor; devices.localOwner = env.localOwner; devices.contentType = env.contentType;
    devices.effects.cancelCursor = [&s, failCursor] { s.trace += "cancelCursor;"; if (failCursor) throw std::runtime_error("cursor boom"); };
    devices.effects.localNotice = [&s](auto code) { s.trace += "localNotice:" + std::to_string(code) + ";"; };
    devices.effects.remoteNotice = [&s](auto player) { s.trace += "remoteNotice:" + std::to_string(player) + ";"; };
    devices.effects.sound = [&s](auto x, auto y) { s.trace += "sound:" + std::to_string(static_cast<int>(x)) + "," + std::to_string(static_cast<int>(y)) + ";"; };
    s.storage->BindContentDevices(std::move(devices));
}

// 생성된 내용물 Form의 TYPE 번호 필드(+18)와 PAID 바이트를 쓴다.
o::Sid MakeContent(DeletionProbeScene& s, std::uint32_t contentTypeWord, std::uint8_t paid = 0) {
    const auto form = s.storage->Factory().Create(6U, 2U);
    auto raw = s.storage->pool.AllocatedBytes(form);
    Put16(raw, 18, static_cast<std::uint16_t>(contentTypeWord));
    raw[22] = paid;
    return form;
}

// 형제 순서·부모 머리·Form 상태를 한 칸으로 기록한다.
std::string ContentState(DeletionProbeScene& s, o::Sid parent, o::Sid form) {
    auto& st = s.storage;
    std::ostringstream out;
    const auto f = st->pool.Slot(form);
    out << unsigned(st->pool.Slot(parent)[11]) << ',' << unsigned(f[11]) << ',' << (f[16] | (f[17] << 8)) << ',' << unsigned(f[23]) << ',' << (f[20] | (f[21] << 8)) << ','
        << (st->pool.Slot(parent)[6] | (st->pool.Slot(parent)[7] << 8)) << ',' << st->BaseDestroy().PreDepth() << ',' << st->BaseDestroy().PostDepth() << ',' << Read32(st->pool.Slot(form), 0);
    return out.str();
}
} // 보조 구조 범위다.

// originals를 읽기 전용 자산 경로로 받아 장기 Content 본체의 공개 관측을 TSV로 출력한다.
int main(int argc, char** argv) {
    std::cout << std::unitbuf;
    std::cerr << std::unitbuf;
    try {
        if (argc != 2) throw std::runtime_error("originals root required");
        o::BaseFileSystem files(argv[1]);
        files.RegisterArchive(std::filesystem::path(argv[1]) / "netstorm.tarc");
        c::GameAssets assets(files, o::OriginalEdition::Patch1078);

        // 정렬 부착·부모 통지(빈 표/파생 표/대여 pin 변형)와 Unpop·재부착을 같은 공개 ContentForms로 관찰한다.
        for (const auto mode : {"attach_plain", "attach_derived_none", "attach_derived_ok", "attach_derived_nopin", "attach_derived_pin_null", "attach_derived_nonotice", "attach_derived_throw", "attach_two", "unpop_derived", "unpop_plain", "damage_zero", "damage_pos", "attach_server"}) {
            DeletionProbeScene s(assets);
            ContentEnv env; BindContent(s, env);
            const std::string_view m = mode;
            const bool derived = m.find("derived") != std::string_view::npos || m == "unpop_derived";
            // 서버 번호 부모/Form은 flags0으로 만들어 실제 Pop 전송과 공통 깊이를 선택한다.
            const bool serverSide = m == "attach_server";
            const auto parent = serverSide ? s.storage->CreateAsset(s.TypeForVtable(0x50eb98U), 0U) : s.Asset(derived ? 0x504198U : 0x50eb98U, 1, 100.0f, 100.0f, 0);
            const auto form = serverSide ? [&] { const auto sid = s.storage->Factory().Create(6U, 0U); Put16(s.storage->pool.AllocatedBytes(sid), 18, 71); return sid; }() : MakeContent(s, 71);
            if (derived && m != "attach_derived_none") {
                auto rt = std::make_shared<c::RawSurfaceContentBindings>();
                if (m != "attach_derived_nonotice") rt->notice = [&s, m](auto p, auto f, auto reason) { s.trace += "notice:" + std::to_string(p.value) + ":" + std::to_string(f.value) + ":" + std::to_string(reason) + ";"; if (m == "attach_derived_throw") throw std::runtime_error("content boom"); };
                if (m != "attach_derived_nopin") rt->pin = [&s, m]() -> std::shared_ptr<void> { s.trace += "pin;"; return m == "attach_derived_pin_null" ? std::shared_ptr<void>{} : TracedPin(s, "content"); };
                s.storage->BindContentRuntime(rt);
                s.storage->pool.AllocatedBytes(form); // 대여를 약하게만 보유하므로 소유자는 장면이 유지한다.
                static std::vector<std::shared_ptr<c::RawSurfaceContentBindings>> keep; keep.push_back(rt);
            }
            float damaged = -1.0f;
            const auto error = Capture([&] {
                s.trace.clear();
                s.storage->ContentForms().Attach(form, parent, serverSide ? 0U : 0x10U);
                s.trace += "attached;";
                if (m == "attach_two") { const auto second = MakeContent(s, 72); s.storage->ContentForms().Attach(second, parent, 0x10U); s.trace += "second:" + std::to_string(Read32(s.storage->pool.Slot(second), 12)) + ";"; }
                if (m == "unpop_derived" || m == "unpop_plain") s.storage->ContentForms().Unpop(form);
                if (m == "damage_zero") damaged = s.storage->ContentForms().Damage(form, 0, 7.5f);
                if (m == "damage_pos") damaged = s.storage->ContentForms().Damage(form, 3, 7.5f);
            });
            std::cout << "attach\t" << m << '\t' << std::bit_cast<std::uint32_t>(damaged) << '\t' << Hex(error) << '\t' << Hex(s.trace) << '\t' << ContentState(s, parent, form) << "\t-\n";
        }

        // 너겟 수입/삭제: 로컬/원격/이미 지급/부모 dead/커서/비너겟/예외를 같은 공개 DestroyAsset로 관찰한다.
        for (const auto mode : {"nugget_local", "nugget_remote", "nugget_remote_nonboss", "nugget_paid", "nugget_parent_dead", "nugget_cursor", "nugget_cursor_fail", "non_nugget", "root_plain", "no_devices"}) {
            DeletionProbeScene s(assets);
            ContentEnv env;
            const std::string_view m = mode;
            if (m != "no_devices") BindContent(s, env, m == "nugget_cursor_fail");
            const auto nugget = static_cast<std::uint32_t>(s.storage->GameAux()->NuggetType());
            const bool remote = m == "nugget_remote" || m == "nugget_remote_nonboss";
            const auto parent = s.Asset(0x50eb98U, remote ? 2 : 1, 100.0f, 100.0f, 0);
            const auto form = MakeContent(s, m == "non_nugget" ? 71U : nugget, m == "nugget_paid" ? 1 : 0);
            if (m == "nugget_remote_nonboss") s.storage->Authority()->boss = false;
            bool result{};
            const auto error = Capture([&] {
                s.trace.clear();
                s.storage->ContentForms().Attach(form, parent, 0x10U);
                s.trace += "attached;";
                if (m == "nugget_parent_dead") { s.storage->pool.AllocatedBytes(parent)[11] |= 2U; }
                if (m == "nugget_cursor" || m == "nugget_cursor_fail") *env.cursor = form.value;
                result = s.storage->DestroyAsset(m == "root_plain" ? parent : form, 0x10U);
            });
            std::cout << "nugget\t" << m << '\t' << result << '\t' << Hex(error) << '\t' << Hex(s.trace) << '\t' << ContentState(s, parent, form) << ',' << unsigned(s.storage->pool.Slot(form)[22]) << "\t-\n";
        }

        // 수신자 대여 등록의 누락/중복 계약이다.
        {
            DeletionProbeScene s(assets);
            auto r1 = std::make_shared<c::RawSurfaceContentBindings>();
            const std::array<std::pair<std::string_view, std::string>, 5> checks{{
                {"rt_null", Capture([&] { s.storage->BindContentRuntime({}); })},
                {"rt_first", Capture([&] { s.storage->BindContentRuntime(r1); })},
                {"rt_dup", Capture([&] { s.storage->BindContentRuntime(std::make_shared<c::RawSurfaceContentBindings>()); })},
                {"forms_getter", Capture([&] { static_cast<void>(s.storage->ContentForms()); })},
                {"life_getter", Capture([&] { static_cast<void>(s.storage->ContentLifetime()); })},
            }};
            for (const auto& [name, err] : checks) std::cout << "bind\t" << name << "\t0\t" << (err.empty() ? "-" : "ERR") << "\t-\t0\t-\n";
        }
        return 0;
    } catch (const std::exception& error) {
        std::cerr << error.what() << '\n';
        return 1;
    }
}
