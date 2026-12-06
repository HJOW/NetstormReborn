// 실제 자산과 공개 RawSurfaceStorage 장기 삭제·수명·통지·Damageable·Balloon·Fence·Dais·Priest·Registry 분배를 관측한다. (2026-12-07 WB04-E1819)
#include "client/ClientGameplayGlobals.h"
#include "client/ClientPlayerRecords.h"
#include "client/ClientRandomGlobals.h"
#include "client/ClientSpGlobals.h"
#include "client/GameAssets.h"
#include "client/RawProcessHostStorage.h"
#include "client/RawSurfaceWorld.h"
#include "o/RawRainAviaryProcess.h"
#include "o/RawSunAviaryProcess.h"
#include "o/RawWindAviaryProcess.h"
#include <array>
#include <bit>
#include <iomanip>
#include <iostream>
#include <sstream>
#include <string>

namespace { // 독립 관측 보조 함수와 장면을 실행 파일 내부에만 둔다.
namespace c = netstorm::client; // 공개 Client 저장소/장치의 짧은 이름이다.
namespace o = netstorm::o; // 원본 폭의 Pool/프로세스/자산 본문의 짧은 이름이다.

// 보호 PE의83개 실제 자산 VT와 가상 진입점을 같은 순서로 사용한다.
struct NativeAssetDeletionEntry {
    std::uint32_t table; // 현재 자산의 가상 표이다.
    std::uint32_t pre; // 삭제 전처리 주소이다.
    std::uint32_t post; // 삭제 후처리 주소이다.
    std::uint32_t notice; // 부모 통지 주소이다.
};
#include "client/AssetDeletionVtables.inc"

// 실제 바이트를 TSV 구분자와 충돌하지 않는 소문자16진수로 기록한다.
std::string Hex(std::span<const std::uint8_t> bytes) {
    if (bytes.empty()) return "-";
    std::ostringstream out;
    out << std::hex << std::setfill('0');
    for (auto byte : bytes) out << std::setw(2) << unsigned(byte); // 원래 바이트 순서를 보존한다.
    return out.str();
}

// UTF-8 예외/효과 문자열도 같은 바이트 인코딩으로 기록한다.
std::string Hex(std::string_view text) {
    return Hex({reinterpret_cast<const std::uint8_t*>(text.data()), text.size()});
}

// 첫 실제 예외의 메시지만 반환하고 그 앞의 상태/효과는 복구하지 않는다.
template <class F>
std::string Capture(F&& work) {
    try {
        work();
        return {};
    } catch (const std::exception& error) {
        return error.what();
    }
}

// 비정렬 DWORD의 네 바이트만 원문 리틀엔디언으로 쓴다.
void Put(std::span<std::uint8_t> raw, std::size_t at, std::uint32_t value) {
    for (unsigned i = 0; i < 4; ++i) raw[at + i] = static_cast<std::uint8_t>(value >> (8 * i)); // 인접 필드를 보존한다.
}

// 종속 링크 WORD를 주변 필드 변경 없이 쓴다.
void Put16(std::span<std::uint8_t> raw, std::size_t at, std::uint16_t value) {
    raw[at] = static_cast<std::uint8_t>(value & 0xffU);
    raw[at + 1] = static_cast<std::uint8_t>((value >> 8) & 0xffU);
}

// 비정렬 DWORD의 현재 네 바이트를 그대로 읽는다.
std::uint32_t Read32(std::span<const std::uint8_t> raw, std::size_t at) {
    return static_cast<std::uint32_t>(raw[at] | (raw[at + 1] << 8) | (raw[at + 2] << 16) | (raw[at + 3] << 24));
}

// 실제 개수와 활성 항목만 기록하고 비활성 물리 꼬리는 건드리지 않는다.
std::string ListSummary(const o::SquidPostPopList& list) {
    std::ostringstream out;
    out << list.Count();
    const auto count = list.Count();
    const auto items = list.Items();
    for (std::uint32_t i = 0; i < count && i < items.size(); ++i) out << ',' << items[i]; // 실제 순서를 보존한다.
    return out.str();
}

// 같은 실제 Client 장기 저장소와 공개 장치를 소유하는 창 없는 관측 장면이다.
struct DeletionProbeScene {
    std::shared_ptr<c::ClientGameplayGlobals> gameplay = std::make_shared<c::ClientGameplayGlobals>(); // 권한/보조 전역/선택 상태다.
    std::shared_ptr<c::RawSurfaceStorage> storage; // 모든 호출이 공유하는 실제 Pool/자산 저장소다.
    std::shared_ptr<c::ClientRandomGlobals> random = std::make_shared<c::ClientRandomGlobals>(); // CRT/게임 난수 owner다.
    std::shared_ptr<c::ClientSpGlobals> sp; // 실제 SP 암호화/보상 owner다.
    std::shared_ptr<c::ClientPlayerRecords> players = std::make_shared<c::ClientPlayerRecords>(); // 현재9기록/동맹 owner다.
    std::shared_ptr<o::FortSerializationGlobals> serialization = std::make_shared<o::FortSerializationGlobals>(); // 현재 로딩 깊이다.
    std::shared_ptr<int> pinAnchor = std::make_shared<int>(1); // 관측 Runtime의 실제 생존 토큰이다.
    std::shared_ptr<c::RawSurfaceLifetimeBindings> lifetimeRuntime; // 현재 표면 효과 대여다.
    std::optional<std::string> detail; // 실제 진단 상세 문자열이다.
    std::string trace; // 선택된 효과의 순서다.
    bool savedGame{}; // PostPop이 빌리는 현재 저장 모드다.
    bool failClear{}; // 선택 해제 예외 뒤의 부분 상태를 관찰한다.

    // 실제 장치를 최초 결합하고 setup에 지정한 누락 경계만 보존한다.
    DeletionProbeScene(c::GameAssets& assets, std::string_view setup = "full")
        : storage(c::MakeRawSurfaceStorage(assets, gameplay->Authority(), gameplay->GameAux())),
          sp(std::make_shared<c::ClientSpGlobals>(random, [] { return 321; })) {
        storage->BindChecking(o::RawCheckingFlag(gameplay->AiDebug().Checking()));
        storage->BindSerializationGlobals(serialization);
        storage->BindDisplayDiagnostics(detail, [this](auto expr, auto file, auto line) {
            trace += "assert:" + std::string(expr) + ":" + std::string(file) + ":" + std::to_string(line) + ";";
        });
        storage->BindGraphTrace([this](auto level, auto text) {
            trace += "log:" + std::to_string(level) + ":" + std::string(text) + ";";
        });
        storage->EnablePatchDestroyDiagnostics();
        storage->BindTransmissionDevices({
            [this](auto bytes) { trace += "tx:" + std::to_string(bytes.size()) + "," + std::to_string(unsigned(bytes[0])) + ";"; },
            [this](auto target) { return target == 1; },
            [this](auto target, auto bytes) { trace += "send:" + std::to_string(target) + ":" + std::to_string(bytes.size()) + ";"; },
        });
        c::RawSurfaceDisplayBindings display;
        display.view = [] { return o::SquidDisplayView{0, 0, 65536, {0, 0, 1024, 768}}; };
        display.suppressed = [] { return true; };
        display.invalidate = [](auto, auto) {};
        display.metaRefresh = [this](auto raw) { trace += "meta:" + std::to_string(unsigned(raw[10])) + ";"; };
        storage->BindDisplayDevices(std::move(display));
        storage->BindRewardDevices({
            std::shared_ptr<o::ScrambledSpStore>(sp, &sp->Store()),
            std::shared_ptr<const std::uint32_t>(gameplay, &gameplay->world.editor),
            [this] { trace += "spRef;"; },
            [this](auto owner, auto amount) { trace += "wallet:" + std::to_string(owner) + ":" + std::to_string(amount) + ";"; },
        });
        storage->BindPostPopDevices({
            [this](auto p, auto id, auto added) { trace += "ai:" + std::to_string(p) + ":" + std::to_string(id.value) + ":" + std::to_string(added) + ";"; },
            [this] { return gameplay->player.battleOwner; },
            [] {},
        });
        storage->BindDeletionDevices({
            [this](auto x, auto y, auto type) { trace += "remember:" + std::to_string(static_cast<int>(x)) + "," + std::to_string(static_cast<int>(y)) + "," + std::to_string(type) + ";"; },
            [this](auto sid) { trace += "unitLost:" + std::to_string(sid.value) + ";"; },
        });
        storage->BindProcessDevices({
            [this] { return gameplay->selection.selected; },
            [this] { trace += "clearSel;"; if (failClear) throw std::runtime_error("clear boom"); gameplay->selection.selected = 0; },
        });
        storage->BindSavedGame(savedGame);
        c::RawSurfaceResourceDevices res;
        res.random = [this]() -> o::GameRandom& { trace += "rng;"; return random->Game(); };
        res.carrierCheck = [this](auto sid) { trace += "cc:" + std::to_string(sid.value) + ";"; };
        res.geyserRegistration = [this](auto sid, auto op) { trace += "gr:" + std::to_string(sid.value) + ":" + std::to_string(op) + ";"; };
        res.damageableRegular = [this](auto sid, auto ev, auto cnt, auto payload) {
            trace += "dr:" + std::to_string(sid.value) + ":" + std::to_string(ev) + ":" + std::to_string(cnt) + ";";
            return payload;
        };
        res.startConstruction = [this](auto sid) { trace += "sc:" + std::to_string(sid.value) + ";"; };
        res.destroy = [this](auto sid, auto flags) { trace += "legacyDestroy:" + std::to_string(sid.value) + ":" + std::to_string(flags) + ";"; return false; };
        storage->BindResourceDevices(std::move(res));

        storage->links.bridgeType = 82;
        storage->links.islandType = 94;
        storage->links.stalagType = 95;
        storage->links.connectorType = 155;
        storage->links.noIslandType = 157;

        if (setup != "noDamageable" && setup != "bare") {
            storage->BindDamageableDevices({
                std::shared_ptr<o::ContainedFinderState>(gameplay, &gameplay->finder),
                std::shared_ptr<const std::uint32_t>(gameplay, &gameplay->FortKeepGenus()),
                [this](auto sid) { trace += "collapse:" + std::to_string(sid.value) + ";"; },
                [this](auto sid) { trace += "explosion:" + std::to_string(sid.value) + ";"; },
                [this](const o::DamageableSoundEvent& ev) { trace += "dmgSound:" + std::to_string(int(ev.sound)) + ":" + std::to_string(static_cast<int>(ev.x)) + "," + std::to_string(static_cast<int>(ev.y)) + ";"; },
                [this](auto x, auto y, auto t, auto w) { trace += "spawnPriest:" + std::to_string(static_cast<int>(x)) + "," + std::to_string(static_cast<int>(y)) + "," + std::to_string(t) + "," + std::to_string(w) + ";"; },
                [this](auto sid, auto idx, auto rnd) { trace += "dropDude:" + std::to_string(sid.value) + ":" + std::to_string(idx) + ":" + std::to_string(rnd ? 1 : 0) + ";"; },
                [this](auto x, auto y, auto fl, auto ow) { trace += "dropIsland:" + std::to_string(static_cast<int>(x)) + "," + std::to_string(static_cast<int>(y)) + "," + std::to_string(fl) + "," + std::to_string(ow) + ";"; },
            });
        }
        if (setup == "full" || setup == "noDaisFinish" || setup == "noReplenish") {
            players->Initialize([](auto, auto) {});
            storage->BindRegionLifecycle(
                [this](auto sid, auto p) { trace += "vortexOwner:" + std::to_string(sid.value) + ":" + std::to_string(p) + ";"; storage->Owner().Set(sid, p); },
                [this](auto sid, auto f) { trace += "vortexPre:" + std::to_string(sid.value) + ":" + std::to_string(f) + ";"; storage->CommonDeletion().PreDestroy(sid, f); },
                [this](auto x, auto y) { trace += "region:" + std::to_string(static_cast<int>(x)) + "," + std::to_string(static_cast<int>(y)) + ";"; });
            if (setup != "noReplenish") {
                storage->BindCarrierReplenishment([this] { trace += "replenish;"; });
            }
            storage->BindFenceAlliances([this](auto row, auto col) -> std::uint32_t {
                trace += "ally:" + std::to_string(row) + "," + std::to_string(col) + ";";
                return players->Alliances()[row * 9 + col];
            });
            storage->BindPlayerRecords(players);
            if (setup != "noDaisFinish") {
                storage->BindDaisFinish([this](auto sid) { trace += "daisFinish:" + std::to_string(sid.value) + ";"; });
            }
            lifetimeRuntime = std::make_shared<c::RawSurfaceLifetimeBindings>();
            lifetimeRuntime->fallWalker = [this](auto sid) { trace += "fallWalker:" + std::to_string(sid.value) + ";"; };
            lifetimeRuntime->bridgeEffect = [this](const o::BridgeLifecycleEvent& ev) {
                trace += "bridgeEff:" + std::to_string(int(ev.effect)) + ":" + std::to_string(ev.sid.value) + ";";
            };
            lifetimeRuntime->pin = [this]() -> std::shared_ptr<void> { return pinAnchor; };
            storage->BindSurfaceLifetimeRuntime(lifetimeRuntime);
        }
    }

    // 참조한 장치/전역보다 먼저 저장소를 반납한다.
    ~DeletionProbeScene() { storage.reset(); }

    // 현재 생성자 VT의 첫 실제 TYPE로 자산을 만든 뒤 관측 입력만 조정한다.
    o::Sid Asset(std::uint32_t table, std::uint8_t owner = 1, float x = 100.0f, float y = 100.0f, std::uint8_t extra = 0) {
        for (std::uint32_t number = 70; number < storage->types.size(); ++number) { // 원문의 TYPE 오름차순을 유지한다.
            std::uint32_t vt{};
            try { vt = storage->Factory().ConstructorVtable(storage->types[number]); } catch (const std::logic_error&) { continue; }
            if (vt != table) continue;
            const auto sid = storage->CreateAsset(number, 2);
            auto raw = storage->pool.AllocatedBytes(sid);
            raw[34] = owner;
            raw[40] = extra;
            Put(raw, 14, std::bit_cast<std::uint32_t>(x));
            Put(raw, 18, std::bit_cast<std::uint32_t>(y));
            return sid;
        }
        throw std::runtime_error("missing VT in types: " + std::to_string(table));
    }

    // 임의 TYPE 사본 없이 같은 공장의 현재 가상 표만 조회한다.
    std::uint8_t TypeForVtable(std::uint32_t table) {
        for (std::uint32_t number = 70; number < storage->types.size(); ++number) { // 첫 일치에서 반환한다.
            try { if (storage->Factory().ConstructorVtable(storage->types[number]) == table) return static_cast<std::uint8_t>(number); } catch (const std::logic_error&) {}
        }
        throw std::runtime_error("missing VT in types: " + std::to_string(table));
    }
};
} // 관측 전용 내부 범위다.

// originals를 읽기 전용 자산 경로로 받아 공개 저장소의 실제 관측만 TSV로 출력한다.
int main(int argc, char** argv) {
    std::cout << std::unitbuf;
    std::cerr << std::unitbuf;
    try {
        if (argc != 2) throw std::runtime_error("originals root required");
        o::BaseFileSystem files(argv[1]);
        files.RegisterArchive(std::filesystem::path(argv[1]) / "netstorm.tarc");
        c::GameAssets assets(files, o::OriginalEdition::Patch1078);

        // 모든 자산 가상 표의 실제 DestroyAsset 전/후처리를 관찰한다.
        for (const auto& entry : kNativeAssetDeletionEntries) { // 모든 실제 자산의 같은 공개 가상 삭제를 호출한다.
            const auto table = entry.table;
            DeletionProbeScene s(assets);
            const auto sid = s.Asset(table, 1, 100.0f, 100.0f, 0);
            auto raw = s.storage->pool.AllocatedBytes(sid);
            if (table == 0x50ee08U) Put(s.players->Records().subspan(1U * 0xb4U + 0x9cU, 4), 0, sid.value);
            if (table == 0x507950U) {
                Put(s.players->Records().subspan(1U * 0xb4U + 0x94U, 4), 0, sid.value);
                Put(s.players->Records().subspan(1U * 0xb4U + 0x8cU, 4), 0, sid.value);
            }
            if (table == 0x508cc8U) s.storage->sidLists.dudes.Append(sid.value);
            if (table == 0x50f540U) s.storage->sidLists.residences.Append(sid.value);
            if (table == 0x50da88U) s.storage->sidLists.geysers.Append(sid.value);
            if (table == 0x509210U) { s.storage->sidLists.outposts.Append(sid.value); s.storage->sidLists.residences.Append(sid.value); }
            if (table == 0x50f210U) {
                s.storage->sidLists.priests.Append(sid.value);
                const auto ff = s.Asset(0x507770U, 1, 100.0f, 100.0f, 0);
                s.storage->hash.Bucket(1, 100, 100) = ff.value;
            }
            if (table == 0x50e888U || table == 0x50e940U) {
                const auto rbl = s.storage->pool.Allocate(2);
                auto rb = s.storage->pool.AllocatedBytes(rbl);
                rb[10] = 70; rb[11] = 4;
                s.storage->types[70].flags2 = 0x1000000U;
                Put(rb, 14, std::bit_cast<std::uint32_t>(100.0f));
                Put(rb, 18, std::bit_cast<std::uint32_t>(100.0f));
                s.storage->hash.Bucket(0, 100, 100) = rbl.value;
                s.storage->types[raw[10]].flags1 |= 0x400U;
            }
            s.trace.clear();
            bool destroyed{};
            const auto err = Capture([&] { destroyed = s.storage->DestroyAsset(sid, 0x10U); });
            std::ostringstream extra;
            if (table == 0x50ee08U) {
                extra << Read32(s.players->Records().subspan(1U * 0xb4U + 0x9cU, 4), 0) << ','
                      << Read32(s.players->Records().subspan(1U * 0xb4U + 0x50U, 4), 0);
            } else if (table == 0x507950U) {
                extra << Read32(s.players->Records().subspan(1U * 0xb4U + 0x94U, 4), 0) << ','
                      << Read32(s.players->Records().subspan(1U * 0xb4U + 0x98U, 4), 0) << ','
                      << Read32(s.players->Records().subspan(1U * 0xb4U + 0x8cU, 4), 0) << ','
                      << Read32(s.players->Records().subspan(1U * 0xb4U + 0x90U, 4), 0);
            } else if (table == 0x508cc8U) {
                extra << ListSummary(s.storage->sidLists.dudes);
            } else if (table == 0x50f540U) {
                extra << ListSummary(s.storage->sidLists.residences);
            } else if (table == 0x50da88U) {
                extra << ListSummary(s.storage->sidLists.geysers);
            } else if (table == 0x509210U) {
                extra << ListSummary(s.storage->sidLists.outposts) << '|' << ListSummary(s.storage->sidLists.residences);
            } else if (table == 0x50f210U) {
                extra << ListSummary(s.storage->sidLists.priests) << '|' << s.storage->pool.FreeCount();
            }
            std::cout << "vt\t" << std::hex << table << std::dec << '\t' << destroyed << '\t'
                      << Hex(err) << '\t' << Hex(s.trace) << '\t'
                      << unsigned(s.storage->pool.Slot(sid)[11]) << ','
                      << s.storage->BaseDestroy().PreDepth() << ',' << s.storage->BaseDestroy().PostDepth() << ','
                      << s.storage->pool.FreeCount() << '\t' << (extra.str().empty() ? "-" : extra.str()) << '\n'; // 빈 마지막 칸도 명시해 TSV의 후행 탭을 만들지 않는다.
        }

        // Damageable 종속 해방과 실제 사제 생성·공장/소유자/Pop의 복합 효과를 관찰한다.
        {
            DeletionProbeScene s(assets);
            const auto parent = s.Asset(0x501ea0U, 2, 100.0f, 100.0f, 0);
            const auto bulfType = static_cast<std::uint8_t>(s.storage->GameAux()->BulfType());
            auto prow = s.storage->pool.AllocatedBytes(parent);
            prow[10] = bulfType;
            s.storage->types[bulfType].flags1 |= 0x410U;
            s.storage->types[bulfType].flags2 = 0x4200U;
            s.storage->types[bulfType].footX = 1;
            s.storage->types[bulfType].footY = 1;
            s.storage->spots[100U * 256U + 100U] = 2U;
            s.gameplay->Boss() = true;
            s.gameplay->FortKeepGenus() = 0x40480002U;
            const auto wbType = s.TypeForVtable(0x501ea0U);
            s.storage->types[wbType].flags2 |= 0x2U;

            // 사제158·비전투 허용 배터리·전투에서만 해방되는 다리82를 같은 종속 체인에 둔다.
            const auto c1 = s.storage->pool.Allocate(2);
            auto cr1 = s.storage->pool.AllocatedBytes(c1);
            cr1[10] = 6; cr1[11] = 4; cr1[12] = 77; cr1[18] = 158; cr1[20] = 0x20;
            const auto c2 = s.storage->pool.Allocate(2);
            auto cr2 = s.storage->pool.AllocatedBytes(c2);
            cr2[10] = 6; cr2[11] = 4; cr2[12] = 88; cr2[18] = wbType; cr2[20] = 0x20;
            const auto c3 = s.storage->pool.Allocate(2);
            auto cr3 = s.storage->pool.AllocatedBytes(c3);
            cr3[10] = 6; cr3[11] = 4; cr3[12] = 99; cr3[18] = 82; cr3[20] = 0x20;
            Put16(cr1, 4, c2.value);
            Put16(cr2, 4, c3.value);
            Put16(prow, 6, c1.value);

            s.trace.clear();
            s.storage->DamageableRelease().Release(parent);
            s.trace += "|battle|";
            s.storage->ownerMode.battle = true;
            s.storage->DamageableRelease().ReleaseNative(parent, s.storage->ownerMode.battle, s.storage->links.bridgeType);
            std::cout << "rich\tdmg_release\t1\t-\t" << Hex(s.trace) << '\t'
                      << s.storage->pool.FreeCount() << "\t-\n";
        }

        // 폭발과 벌프3드롭·잔해/섬 정리·피해Regular·인접 다리 약화를 실제 가상 삭제로 관찰한다.
        {
            DeletionProbeScene s(assets);
            const auto parent = s.Asset(0x501ea0U, 2, 100.0f, 100.0f, 0);
            const auto bulfType = static_cast<std::uint8_t>(s.storage->GameAux()->BulfType());
            auto prow = s.storage->pool.AllocatedBytes(parent);
            prow[10] = bulfType;
            s.storage->types[bulfType].flags1 |= 0x410U;
            s.storage->types[bulfType].flags2 = 0x4200U;
            s.storage->types[bulfType].group = 1;
            s.storage->types[bulfType].maxHitPoints = 100;
            s.storage->types[bulfType].footX = 1;
            s.storage->types[bulfType].footY = 1;
            s.storage->spots[100U * 256U + 100U] = 2U;
            s.gameplay->Boss() = true;
            s.storage->ownerMode.battle = true;

            // 같은100,100 위치의 잔해와 HP 피해 대상을 실제1단계 버킷에 연결한다.
            const auto victim = s.Asset(0x501ea0U, 1, 100.0f, 100.0f, 0);
            s.storage->types[s.storage->pool.Slot(victim)[10]].flags1 |= 0x10U;
            s.storage->types[s.storage->pool.Slot(victim)[10]].maxHitPoints = 50;
            s.storage->types[s.storage->pool.Slot(victim)[10]].footX = 1;
            s.storage->types[s.storage->pool.Slot(victim)[10]].footY = 1;
            const auto rubble = s.Asset(0x50eb98U, 0, 100.0f, 100.0f, 0);
            const auto rtype = s.storage->pool.Slot(rubble)[10];
            s.storage->types[rtype].flags2 |= 0x1000000U;
            s.storage->types[rtype].footX = 1;
            s.storage->types[rtype].footY = 1;
            Put16(s.storage->pool.AllocatedBytes(rubble), 4, victim.value);
            s.storage->hash.Bucket(1, 100, 100) = rubble.value;

            // 인접101,100의 다리82에서 프레임 약화를 관찰한다.
            const auto bridge = s.storage->CreateAsset(82, 2);
            auto brow = s.storage->pool.AllocatedBytes(bridge);
            brow[34] = 2;
            Put(brow, 14, std::bit_cast<std::uint32_t>(101.0f));
            Put(brow, 18, std::bit_cast<std::uint32_t>(100.0f));
            const auto codes = s.storage->frames[82].Codes();
            std::uint32_t uncracked = 0;
            while (uncracked < codes.size() && (codes[uncracked].flags & 0x60U)) ++uncracked; // 첫 온전한 실제 프레임을 고른다.
            Put(brow, 36, uncracked);
            s.storage->hash.Bucket(0, 101, 100) = bridge.value;

            s.trace.clear();
            const auto destroyed = s.storage->DestroyAsset(parent, 0x00110010U);
            std::cout << "rich\tdamageable\t" << destroyed << "\t-\t" << Hex(s.trace) << '\t'
                      << unsigned(s.storage->pool.Slot(parent)[11]) << ','
                      << Read32(s.storage->pool.Slot(bridge), 36) << ','
                      << Read32(s.storage->pool.Slot(bridge), 12) << ','
                      << (s.storage->Processes().Host().FindEvent(victim, s.storage->GameAux()->DamageRegularEvent()) ? 1U : 0U) << ','
                      << s.storage->BaseDestroy().PreDepth() << ',' << s.storage->BaseDestroy().PostDepth() << ','
                      << s.storage->pool.FreeCount() << "\t-\n";
        }

        // Carrier의 Damageable 전처리 뒤 보충 예외가 보존하는 부분 상태다.
        {
            DeletionProbeScene s(assets, "noReplenish");
            s.storage->BindCarrierReplenishment([&]() {
                s.trace += "repFail:" + std::to_string(s.storage->BaseDestroy().PreDepth()) + ";";
                throw std::runtime_error("rep boom");
            });
            const auto carrier = s.Asset(0x503d80U, 1, 50.0f, 50.0f, 0);
            // 보충 관문에 도달하도록 현재 내용물 mask1을 실제 부모 체인에 연결한다.
            const auto nugget = s.storage->pool.Allocate(2);
            auto contained = s.storage->pool.AllocatedBytes(nugget);
            contained[10] = 6; contained[11] = 4; contained[20] = 1;
            Put16(s.storage->pool.AllocatedBytes(carrier), 6, nugget.value);
            s.gameplay->Boss() = true;
            s.trace.clear();
            const auto err = Capture([&] { s.storage->DestroyAsset(carrier, 0x200010U); });
            std::cout << "rich\tcarrier_rep_fail\t0\t" << Hex(err) << '\t' << Hex(s.trace) << '\t'
                      << unsigned(s.storage->pool.Slot(carrier)[11]) << ','
                      << s.storage->BaseDestroy().PreDepth() << ',' << s.storage->BaseDestroy().PostDepth() << "\t-\n";
        }

        // 벌룬 후처리의 그림자 생성과 별도 벌룬 삭제의 그림자 우선 삭제다.
        {
            DeletionProbeScene s(assets);
            const auto btype = s.TypeForVtable(0x504198U);
            const auto balloon = s.Asset(0x504198U, 1, 60.0f, 60.0f, 0);
            s.storage->types[btype].flags1 |= 0x400000U;
            s.storage->spots[60U * 256U + 60U] = 0x10U;
            s.trace.clear();
            s.storage->PostPop().ActivationDepth() = 1U;
            const auto postErr = Capture([&] { s.storage->PostPop().PostPopVirtual(balloon, 1U); });
            const auto shadow1 = static_cast<std::uint16_t>(s.storage->pool.Slot(balloon)[8] | (s.storage->pool.Slot(balloon)[9] << 8));

            const auto b2 = s.Asset(0x504198U, 1, 65.0f, 65.0f, 0);
            const auto s2 = s.Asset(0x504198U, 1, 65.0f, 65.0f, 0);
            Put16(s.storage->pool.AllocatedBytes(b2), 8, s2.value);
            const auto destroyed = s.storage->DestroyAsset(b2, 0x10U);
            std::cout << "rich\tballoon_cloud\t" << destroyed << '\t' << Hex(postErr) << '\t' << Hex(s.trace) << '\t'
                      << shadow1 << ',' << unsigned(s.storage->pool.Slot(b2)[11]) << ','
                      << unsigned(s.storage->pool.Slot(s2)[11]) << "\t-\n";
        }

        // 펜스 후처리와 현재 동맹/사거리·표식 삭제를 같은 실제 장치로 관찰한다.
        {
            DeletionProbeScene s(assets);
            const auto f1 = s.Asset(0x509470U, 1, 40.0f, 40.0f, 0);
            const auto f2 = s.Asset(0x509470U, 2, 43.0f, 40.0f, 0);
            const auto ftype = s.storage->pool.Slot(f1)[10];
            s.storage->types[ftype].footX = 1; s.storage->types[ftype].footY = 1; s.storage->types[ftype].range = 8;
            Put(s.storage->pool.AllocatedBytes(f1), 36, 0);
            Put(s.storage->pool.AllocatedBytes(f2), 36, 0);
            s.storage->hash.Bucket(1, 43, 40) = f2.value;
            s.players->Alliances()[2 * 9 + 1] = 1;
            s.trace.clear();
            s.storage->PostPop().ActivationDepth() = 1U;
            s.storage->PostPop().PostPopVirtual(f1, 1U);
            const auto allyConn = s.storage->FenceNeighbors().Connections(f1);

            const auto f3 = s.Asset(0x509470U, 1, 80.0f, 80.0f, 0);
            const auto f4 = s.Asset(0x509470U, 2, 82.0f, 80.0f, 0);
            const auto m1 = s.storage->CreateAsset(static_cast<std::uint8_t>(s.storage->GameAux()->FenceMarkerType()), 0);
            auto m1row = s.storage->pool.AllocatedBytes(m1);
            m1row[11] = 0;
            Put(m1row, 14, std::bit_cast<std::uint32_t>(81.0f));
            Put(m1row, 18, std::bit_cast<std::uint32_t>(80.0f));
            s.storage->hash.Bucket(0, 81, 80) = m1.value;
            s.storage->hash.Bucket(1, 82, 80) = f4.value;
            const auto destroyed = s.storage->DestroyAsset(f3, 0x10U);
            std::cout << "rich\tfence\t" << destroyed << "\t-\t" << Hex(s.trace) << '\t'
                      << allyConn << ',' << unsigned(s.storage->pool.Slot(f3)[11]) << ','
                      << unsigned(s.storage->pool.Slot(m1)[11]) << ','
                      << (s.storage->Processes().Host().FindEvent(f2, 2) ? 1U : 0U) << "\t-\n";
        }

        // 다이스의 희생 완료 장치 누락이 앞선 삭제 상태를 보존하는지 관찰한다.
        {
            DeletionProbeScene s(assets, "noDaisFinish");
            const auto dais = s.Asset(0x507950U, 1, 100.0f, 100.0f, 0);
            const auto altar = s.Asset(0x5076b8U, 1, 100.0f, 100.0f, 0);
            s.storage->hash.Bucket(1, 100, 100) = altar.value;
            s.storage->Processes().Host().AddRegular(altar, 24, 0.1f);
            s.trace.clear();
            const auto err = Capture([&] { s.storage->DestroyAsset(dais, 0x400010U); });
            std::cout << "rich\tdais_no_finish\t0\t" << Hex(err) << '\t' << Hex(s.trace) << '\t'
                      << unsigned(s.storage->pool.Slot(dais)[11]) << ','
                      << s.storage->BaseDestroy().PreDepth() << ',' << s.storage->BaseDestroy().PostDepth() << "\t-\n";
        }

        // 부모 통지의 즉시 삭제·세 홈 통지와 실제 NULL/Host 갱신을 관찰한다.
        {
            // 48f0a0은 같은 자산을 flags0으로 가상 삭제한다.
            DeletionProbeScene s(assets);
            const auto dummy = s.Asset(0x50eb98U, 1, 10.0f, 10.0f, 0);
            s.trace.clear();
            s.storage->SurfaceLifetime().Hooks().emit({o::SquidDestroyEffect::ReleaseDependent, dummy, {}, 0});
            std::cout << "notice\t48f0a0\t0\t-\t" << Hex(s.trace) << '\t'
                      << unsigned(s.storage->pool.Slot(dummy)[11]) << ',' << s.storage->pool.FreeCount() << "\t-\n";

            // 훨리베이스 NULL은 Unpop·프레임27·Repop 뒤에야 원문 경계에서 거부한다.
            const auto sunHome = s.Asset(0x509930U, 1, 20.0f, 20.0f, 0);
            s.trace.clear();
            const auto sunNullErr = Capture([&] {
                s.storage->SurfaceLifetime().Hooks().emit({o::SquidDestroyEffect::ReleaseDependent, sunHome, {}, 0});
            });
            std::cout << "notice\tsun_null\t0\t" << Hex(sunNullErr) << '\t' << Hex(s.trace) << '\t'
                      << Read32(s.storage->pool.Slot(sunHome), 36) << "\t-\n";

            // 실제 부착된 선 아비어리의 상태/dirty와 Form 갱신이다.
            o::RawSunAviaryProcess sunLogic(s.storage->pool, {
                s.storage->Authority()->server,
                s.gameplay->world.editor,
                o::RawCheckingFlag(s.gameplay->AiDebug().Checking()),
                s.storage->Processes().State().now,
                s.storage->GameAux()->SunAviaryProcessType(),
                s.storage->GameAux()->SunFlyerType(),
            }, {});
            o::SunAviaryProcessFields sf{};
            sunLogic.Initialize(sf);
            auto sunProc = std::make_unique<o::SunAviaryProcess>(sunLogic, sf);
            auto* sunRaw = sunProc.get();
            s.storage->Processes().Host().Attach(std::move(sunProc), s.storage->GameAux()->SunAviaryProcessType(), sunHome, 8);
            s.trace.clear();
            const auto sunLiveErr = Capture([&] {
                s.storage->SurfaceLifetime().Hooks().emit({o::SquidDestroyEffect::ReleaseDependent, sunHome, {}, 0});
            });
            std::cout << "notice\tsun_live\t0\t" << Hex(sunLiveErr) << '\t' << Hex(s.trace) << '\t'
                      << sunRaw->Fields().Stage() << ',' << unsigned(sunRaw->Fields().Dirty()) << "\t-\n";

            // 실제 레인 아비어리의 현재 시각·난수·상태 갱신이다.
            const auto rainHome = s.Asset(0x5099e8U, 1, 22.0f, 22.0f, 0);
            o::RawRainAviaryProcess rainLogic(s.storage->pool, {
                s.storage->ownerMode.fort,
                o::RawCheckingFlag(s.storage->GameAux()->MissionSettings()[3]),
                s.storage->Authority()->server,
                s.gameplay->world.editor,
                o::RawCheckingFlag(s.gameplay->AiDebug().Checking()),
                s.storage->Processes().State().now,
                s.storage->GameAux()->RainAviaryProcessType(),
                s.storage->GameAux()->RainFlyerType(),
            }, {});
            o::RainAviaryProcessFields rf{};
            rainLogic.Initialize(rf);
            auto rainProc = std::make_unique<o::RainAviaryProcess>(rainLogic, rf);
            auto* rainRaw = rainProc.get();
            s.storage->Processes().Host().Attach(std::move(rainProc), s.storage->GameAux()->RainAviaryProcessType(), rainHome, 8);
            s.storage->Processes().State().now = 50.0;
            s.trace.clear();
            s.storage->SurfaceLifetime().Hooks().emit({o::SquidDestroyEffect::ReleaseDependent, rainHome, {}, 0});
            std::cout << "notice\train_live\t0\t-\t" << Hex(s.trace) << '\t'
                      << rainRaw->Fields().Stage() << ',' << std::bit_cast<std::uint64_t>(rainRaw->Fields().Time()) << "\t-\n";

            // 실제 윈드 아비어리의 AP2/dirty4와 현재 Form 갱신이다.
            const auto windHome = s.Asset(0x509aa0U, 1, 24.0f, 24.0f, 0);
            o::RawWindAviaryProcess windLogic(s.storage->pool, {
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
            }, {});
            o::WindAviaryProcessFields wf{};
            o::RawWindAviaryState::Initialize(wf, s.storage->Authority()->server, s.storage->Processes().State().now);
            auto windProc = std::make_unique<o::WindAviaryProcess>(windLogic, wf);
            auto* windRaw = windProc.get();
            s.storage->Processes().Host().Attach(std::move(windProc), s.storage->GameAux()->WindAviaryProcessType(), windHome, 8);
            s.trace.clear();
            s.storage->SurfaceLifetime().Hooks().emit({o::SquidDestroyEffect::ReleaseDependent, windHome, {}, 0});
            std::cout << "notice\twind_live\t0\t-\t" << Hex(s.trace) << '\t'
                      << Read32(windRaw->Fields().bytes, 24) << ',' << unsigned(windRaw->Fields().bytes[8]) << "\t-\n";
        }

        // 아웃포스트·플라이어 대상·사제/보호막의 실제 연쇄 삭제다.
        {
            DeletionProbeScene s(assets);
            const auto outpost = s.Asset(0x509210U, 1, 30.0f, 30.0f, 0);
            s.storage->sidLists.outposts.entries[0] = outpost.value;
            s.storage->sidLists.outposts.count = 1;
            const auto flyer = s.Asset(0x50a388U, 1, 35.0f, 35.0f, 0);
            const auto flChild = s.Asset(0x50eb98U, 1, 35.0f, 35.0f, 0);
            Put16(s.storage->pool.AllocatedBytes(flyer), 8, flChild.value);
            const auto priest = s.Asset(0x50f210U, 1, 40.0f, 40.0f, 0);
            const auto ff = s.storage->CreateAsset(static_cast<std::uint8_t>(s.storage->GameAux()->PriestForcefieldType()), 0);
            auto ffrow = s.storage->pool.AllocatedBytes(ff);
            ffrow[11] = 0;
            ffrow[34] = 1;
            Put(ffrow, 14, std::bit_cast<std::uint32_t>(40.0f));
            Put(ffrow, 18, std::bit_cast<std::uint32_t>(40.0f));
            s.storage->hash.Bucket(0, 40, 40) = ff.value;
            s.storage->sidLists.priests.entries[0] = priest.value;
            s.storage->sidLists.priests.count = 1;

            s.trace.clear();
            const auto d1 = s.storage->DestroyAsset(outpost, 0x10U);
            const auto d2 = s.storage->DestroyAsset(flyer, 0x10U);
            const auto d3 = s.storage->DestroyAsset(priest, 0x10U);
            std::cout << "rich\tlifecycle_ext\t" << d1 << ',' << d2 << ',' << d3 << "\t-\t" << Hex(s.trace) << '\t'
                      << ListSummary(s.storage->sidLists.outposts) << '|'
                      << unsigned(s.storage->pool.Slot(flChild)[11]) << '|'
                      << unsigned(s.storage->pool.Slot(ff)[11]) << '|'
                      << ListSummary(s.storage->sidLists.priests) << "\t-\n";
        }

        // 누락/중복 장치의 실제 최초 계약을 관찰한다.
        {
            DeletionProbeScene s(assets, "bare");
            const auto f1 = s.Asset(0x509470U, 1, 10.0f, 10.0f, 0);
            const auto f2 = s.Asset(0x509470U, 2, 12.0f, 10.0f, 0);
            const auto ftype = s.storage->pool.Slot(f1)[10];
            s.storage->types[ftype].footX = 1;
            s.storage->types[ftype].footY = 1;
            s.storage->types[ftype].range = 8;
            s.storage->hash.Bucket(1, 12, 10) = f2.value;
            const std::array<std::pair<std::string_view, std::string>, 14> checks{{
                {"unb_dmgPre", Capture([&] { s.storage->DamageablePre(); })},
                {"unb_dmgRel", Capture([&] { s.storage->DamageableRelease(); })},
                {"unb_dmgPost", Capture([&] { s.storage->DamageablePost(); })},
                {"unb_carPre", Capture([&] { s.storage->CarrierPre(); })},
                {"unb_bombPre", Capture([&] { s.storage->BombPre(); })},
                {"unb_flyPre", Capture([&] { s.storage->FlyerPre(); })},
                {"unb_geyser", Capture([&] { s.storage->GeyserLifetime(); })},
                {"unb_balloon", Capture([&] { s.storage->BalloonBody(); })},
                {"unb_fenceGet", Capture([&] { s.storage->FenceNeighbors(); })},
                {"unb_fenceAlly", Capture([&] { s.storage->FenceNeighbors().Neighbor(f1, 2, true); })},
                {"unb_priestPre", Capture([&] { s.storage->PriestPre(); })},
                {"unb_vortex", Capture([&] { auto v = s.Asset(0x5196f0U); s.trace.clear(); s.storage->DestroyAsset(v, 0x10U); })},
                {"unb_player", Capture([&] { auto p = s.Asset(0x50ee08U); s.trace.clear(); s.storage->DestroyAsset(p, 0x10U); })},
                {"unb_surfLife", Capture([&] { auto b = s.Asset(0x5034c8U, 1, 15.0f, 15.0f, 0); s.trace.clear(); s.storage->DestroyAsset(b, 0x10U); })},
            }};
            for (const auto& [name, err] : checks) { // 원문 호출 뒤 같은 장면의 부분 효과를 기록한다.
                std::cout << "err\t" << name << "\t0\t" << (err.empty() ? "-" : "ERR") << "\t" << Hex(s.trace) << "\t0\t" << Hex(err) << "\n";
            }

            DeletionProbeScene full(assets, "full");
            const std::array<std::pair<std::string_view, std::string>, 6> dups{{
                {"dup_region", Capture([&] { full.storage->BindRegionLifecycle([](auto, auto) {}, [](auto, auto) {}, [](auto, auto) {}); })},
                {"dup_rep", Capture([&] { full.storage->BindCarrierReplenishment([] {}); })},
                {"dup_fenceAlly", Capture([&] { full.storage->BindFenceAlliances([](auto, auto) { return 0U; }); })},
                {"dup_dais", Capture([&] { full.storage->BindDaisFinish([](auto) {}); })},
                {"dup_player", Capture([&] { full.storage->BindPlayerRecords(full.players); })},
                {"dup_surfLife", Capture([&] { full.storage->BindSurfaceLifetimeRuntime(full.lifetimeRuntime); })},
            }};
            for (const auto& [name, err] : dups) { // 중복 등록이 현재 장치를 교체하지 않는지 기록한다.
                std::cout << "err\t" << name << "\t0\t" << (err.empty() ? "-" : "ERR") << "\t-\t0\t-\n";
            }
        }
        // 현재 선택 해제의 정상/첫 예외와 현재 간헐천 프레임·signed 목록을 실제 가상 삭제로 관찰한다.
        for (const auto mode : {"selected", "clear_fail", "geyser_current"}) { // 각 사례는 새 실제 장면을 사용한다.
            DeletionProbeScene s(assets);
            const bool geyser = std::string_view(mode) == "geyser_current";
            const auto sid = s.Asset(geyser ? 0x50da88U : 0x50eb98U);
            if (geyser) {
                static_cast<void>(s.storage->GeyserLifetime()); // 구성 후의 현재 TYPE 값을 읽어야 한다.
                s.storage->types[s.storage->pool.Slot(sid)[10]].defaultFrame = 1;
                s.storage->sidLists.geysers.SetCount(0xffffffffU);
            } else {
                s.gameplay->selection.selected = sid.value;
                s.failClear = std::string_view(mode) == "clear_fail";
            }
            s.trace.clear();
            bool result{};
            const auto error = Capture([&] { result = s.storage->DestroyAsset(sid, 0x10U); });
            std::cout << "current\t" << mode << '\t' << result << '\t' << Hex(error) << '\t' << Hex(s.trace) << '\t'
                      << unsigned(s.storage->pool.Slot(sid)[11]) << ',' << s.storage->BaseDestroy().PreDepth() << ','
                      << s.storage->BaseDestroy().PostDepth() << ',' << s.gameplay->selection.selected << ','
                      << Read32(s.storage->pool.Slot(sid), 36) << ',' << s.storage->sidLists.geysers.Count() << "\t-\n";
        }
        return 0;
    } catch (const std::exception& error) {
        std::cerr << error.what() << '\n';
        return 1;
    }
}
