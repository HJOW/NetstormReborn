// 실제 자산과 공개 RawSurfaceStorage 장기 PostPop·Surface·Connections·Pop·Frame·Owner·자원 분배를 관측한다. (2026-12-07 WB04-E1818)
#include "client/RawSurfaceWorld.h"
#include "client/GameAssets.h"
#include "o/SquidFrame.h"
#include <array>
#include <bit>
#include <iomanip>
#include <iostream>
#include <sstream>
#include <string>

namespace {
namespace c = netstorm::client;
namespace o = netstorm::o;

std::string Hex(std::span<const std::uint8_t> bytes) {
    if (bytes.empty()) return "-";
    std::ostringstream out;
    out << std::hex << std::setfill('0');
    for (auto byte : bytes) out << std::setw(2) << unsigned(byte);
    return out.str();
}

std::string Hex(std::string_view text) {
    return Hex({reinterpret_cast<const std::uint8_t*>(text.data()), text.size()});
}

template <class F>
std::string Capture(F&& work) {
    try {
        work();
        return {};
    } catch (const std::exception& error) {
        return error.what();
    }
}

void Put(std::span<std::uint8_t> raw, std::size_t at, std::uint32_t value) {
    for (unsigned i = 0; i < 4; ++i) raw[at + i] = static_cast<std::uint8_t>(value >> (8 * i));
}

void Put16(std::span<std::uint8_t> raw, std::size_t at, std::uint16_t value) {
    raw[at] = static_cast<std::uint8_t>(value & 0xffU);
    raw[at + 1] = static_cast<std::uint8_t>((value >> 8) & 0xffU);
}

std::uint16_t Read16(std::span<const std::uint8_t> raw, std::size_t at) {
    return static_cast<std::uint16_t>(raw[at] | (raw[at + 1] << 8));
}

std::uint32_t Read32(std::span<const std::uint8_t> raw, std::size_t at) {
    return static_cast<std::uint32_t>(raw[at] | (raw[at + 1] << 8) | (raw[at + 2] << 16) | (raw[at + 3] << 24));
}

o::Sid AllocObj(c::RawSurfaceStorage& s, std::uint32_t vt, std::uint8_t type, std::uint8_t state, std::uint8_t owner, float x, float y, std::uint8_t extra = 0) {
    const auto sid = s.pool.Allocate();
    auto raw = s.pool.AllocatedBytes(sid);
    Put(raw, 0, vt);
    raw[10] = type;
    raw[11] = state;
    raw[34] = owner;
    raw[40] = extra;
    Put(raw, 14, std::bit_cast<std::uint32_t>(x));
    Put(raw, 18, std::bit_cast<std::uint32_t>(y));
    return sid;
}

struct Scene {
    std::shared_ptr<c::RawSurfaceStorage> storage;
    std::shared_ptr<o::FortSerializationGlobals> globals = std::make_shared<o::FortSerializationGlobals>();
    o::GameRandom random{0x13572468U};
    std::shared_ptr<o::GameRandom> buriedRandom = std::make_shared<o::GameRandom>(0x24681357U);
    std::shared_ptr<o::ScrambledSpStore> sp;
    std::shared_ptr<std::uint32_t> editor = std::make_shared<std::uint32_t>();
    std::optional<std::string> detail;
    std::string trace;
    bool savedGame{};
    std::uint32_t checking{};
    std::uint32_t local{1};
    std::uint32_t selected{};

    Scene(c::GameAssets& assets, std::string_view kind)
        : storage(c::MakeRawSurfaceStorage(assets)) {
        if (kind == "noSource") {
            auto actual = storage;
            storage = std::make_shared<c::RawSurfaceStorage>(o::OriginalEdition::Patch1078, actual->types, actual->frames, actual->shapes);
        }
        sp = std::make_shared<o::ScrambledSpStore>(random, [this] { trace += "seed;"; return 0x13579bdfU; });
        storage->BindChecking(o::RawCheckingFlag(checking));
        if (kind != "noNative") {
            storage->BindTransmissionDevices({
                [this](auto bytes) { trace += "tx:" + std::to_string(bytes.size()) + "," + std::to_string(unsigned(bytes[0])) + ";"; },
                [this](auto target) { trace += "conn:" + std::to_string(target) + ";"; return target == 1; },
                [this](auto target, auto bytes) { trace += "send:" + std::to_string(target) + ":" + std::to_string(bytes.size()) + ";"; },
            });
        }
        c::RawSurfaceDisplayBindings display;
        display.view = [this] { trace += "view;"; return o::SquidDisplayView{32, 64, 65536, {0, 0, 1024, 768}}; };
        display.suppressed = [] { return false; };
        display.invalidate = [this](auto rect, auto flags) {
            trace += "inv:" + std::to_string(rect.left) + "," + std::to_string(rect.top) + "," + std::to_string(rect.right) + "," + std::to_string(rect.bottom) + ":" + std::to_string(flags) + ";";
        };
        display.metaRefresh = [this](auto raw) { trace += "meta:" + std::to_string(unsigned(raw[10])) + ";"; };
        storage->BindDisplayDevices(display);
        storage->BindDisplayDiagnostics(detail, [this](auto expression, auto file, auto line) {
            trace += "assert:" + std::string(expression) + ":" + std::string(file) + ":" + std::to_string(line) + ";";
        });
        storage->BindGraphTrace([this](auto level, auto text) {
            trace += "log:" + std::to_string(level) + ":" + std::string(text) + ";";
        });
        if (kind != "noGlobals") storage->BindSerializationGlobals(globals);
        if (kind != "noPost") {
            storage->BindPostPopDevices({
                [this](auto player, auto sid, auto added) {
                    trace += "ai:" + std::to_string(player) + ":" + std::to_string(sid.value) + ":" + std::to_string(added) + ";";
                },
                [this] { trace += "local:" + std::to_string(local) + ";"; return local; },
                [this] { trace += "recheck;"; },
            });
        }
        storage->BindSavedGame(savedGame);
        if (kind != "noNative" && kind != "noResource") {
            c::RawSurfaceResourceDevices res;
            res.random = [this]() -> o::GameRandom& { trace += "rng;"; return random; };
            res.carrierCheck = [this](auto sid) { trace += "cc:" + std::to_string(sid.value) + ";"; };
            res.geyserRegistration = [this](auto sid, auto op) { trace += "gr:" + std::to_string(sid.value) + ":" + std::to_string(op) + ";"; };
            res.damageableRegular = [this](auto sid, auto ev, auto cnt, auto payload) {
                trace += "dr:" + std::to_string(sid.value) + ":" + std::to_string(ev) + ":" + std::to_string(cnt) + ";";
                return payload;
            };
            res.startConstruction = [this](auto sid) { trace += "sc:" + std::to_string(sid.value) + ";"; };
            res.destroy = [this](auto sid, auto flags) { trace += "destroy:" + std::to_string(sid.value) + ":" + std::to_string(flags) + ";"; return true; };
            storage->BindResourceDevices(std::move(res));
            storage->BindBuriedResource(buriedRandom, [this](auto tier) { trace += "choose:" + std::to_string(tier) + ";"; return 75U; });
        }
    }
};

std::string ListSummary(const o::SquidPostPopList& list) {
    std::ostringstream out;
    out << list.Count();
    const auto count = list.Count();
    const auto items = list.Items();
    for (std::uint32_t i = 0; i < count && i < items.size(); ++i) out << ',' << items[i];
    return out.str();
}

std::string RegularSummary(c::RawSurfaceStorage& s, o::Sid parent) {
    std::ostringstream out;
    auto& host = s.Processes().Host();
    for (std::uint32_t ev : {0U, 1U, 2U, 3U, 5U, 0x3a6U}) {
        if (auto* reg = host.FindEvent(parent, ev)) {
            out << ev << ':' << reg->Count() << ':' << std::bit_cast<std::uint32_t>(reg->Payload()) << ';';
        }
    }
    return out.str();
}
} // namespace

int main(int argc, char** argv) {
    try {
        if (argc != 2) throw std::runtime_error("originals root required");
        o::BaseFileSystem files(argv[1]);
        files.RegisterArchive(std::filesystem::path(argv[1]) / "netstorm.tarc");
        c::GameAssets assets(files, o::OriginalEdition::Patch1078);

        // Group 1: PostPop / BindPostPopDevices / loaded costs / rebind / fresh vs prepared
        for (const std::string_view mode : {
                 "pp_normal", "pp_noSource", "pp_postBeforeBind", "pp_borrowedBeforeBind",
                 "pp_rebind", "pp_freshVsPrepared"}) {
            Scene s(assets, mode == "pp_noSource" ? "noSource" : mode == "pp_postBeforeBind" ? "noPost" : "normal");
            auto& owner = *s.storage;
            // Mutable type 100 cost modified to -555; loaded Asset costs stay original!
            owner.types[100].flags1 = 0x10000010U; // kProvider + something
            owner.types[100].flags2 = 0x4200U;     // kFactoryMask
            owner.types[100].cost = -555;
            owner.types[100].footX = 1;
            owner.types[100].footY = 1;
            owner.postPopState.pendingPlacement = true;
            const auto sid = AllocObj(owner, 0x501dd0U, 100, 4, 1, 20.0f, 21.0f);
            s.trace.clear();
            std::string firstErr, actionErr, extra;
            o::SquidPostPop* pp{};
            firstErr = Capture([&] { pp = &owner.PostPop(); });
            const auto eager = s.trace;
            s.trace.clear();

            if (mode == "pp_postBeforeBind") {
                actionErr = Capture([&] {
                    owner.BindPostPopDevices({
                        [&](auto p, auto id, auto added) { s.trace += "late_ai:" + std::to_string(p) + "," + std::to_string(id.value) + "," + std::to_string(added) + ";"; },
                        [&] { return 1U; },
                        [&] { s.trace += "late_recheck;"; },
                    });
                });
            } else if (mode == "pp_borrowedBeforeBind") {
                Scene s2(assets, "noPost");
                auto& owner2 = *s2.storage;
                auto use = owner2.AcquirePrepared();
                actionErr = Capture([&] {
                    owner2.BindPostPopDevices({
                        [&](auto, auto, auto) {},
                        [] { return 1U; },
                        [] {},
                    });
                });
            } else if (mode == "pp_rebind") {
                owner.BindPostPopDevices({
                    [&](auto p, auto id, auto added) { s.trace += "ai2:" + std::to_string(p) + ":" + std::to_string(id.value) + ":" + std::to_string(added) + ";"; },
                    [&] { s.trace += "local2;"; return 2U; },
                    [&] { s.trace += "recheck2;"; },
                });
                actionErr = Capture([&] {
                    owner.PostPop().ActivationDepth() = 1U;
                    owner.PostPop().PostPopVirtual(sid, 1U);
                });
            } else if (mode == "pp_freshVsPrepared") {
                owner.PostPop().ActivationDepth() = 1U;
                owner.PostPop().PostPopVirtual(sid, 1U);
                s.savedGame = true;
                { auto u = owner.AcquirePrepared(); }
                const bool savedAfterPrep = owner.Surface().SurfaceLetter(0, 0) == 0 && owner.islandPostPopState.SavedGame();
                const auto sameAfterPrep = (&owner.PostPop() == pp);
                { auto u = owner.Acquire(); }
                const bool savedAfterFresh = owner.islandPostPopState.SavedGame();
                const bool graphsAfterFresh = owner.postPopState.graphsEnabled;
                const bool suppAfterFresh = owner.postPopState.Suppressed();
                owner.ownerMode.challenge = true;
                const bool suppChallengeAfterFresh = owner.postPopState.Suppressed();
                extra = std::to_string(savedAfterPrep) + "," + std::to_string(sameAfterPrep) + "," + std::to_string(savedAfterFresh) + "," + std::to_string(graphsAfterFresh) + "," + std::to_string(suppAfterFresh) + "," + std::to_string(suppChallengeAfterFresh);
            } else {
                actionErr = Capture([&] {
                    owner.PostPop().ActivationDepth() = 1U;
                    owner.PostPop().PostPopVirtual(sid, 1U);
                });
            }
            const bool same = pp && (pp == &owner.PostPop());
            std::cout << "postpop\t" << mode << '\t' << Hex(firstErr) << '\t' << Hex(eager) << '\t' << same << '\t'
                      << Hex(actionErr) << '\t' << Hex(s.trace) << '\t'
                      << owner.postPopState.TotalCost() << ',' << owner.postPopState.depth << ','
                      << ListSummary(owner.sidLists.providers) << '|' << ListSummary(owner.sidLists.factories) << '\t'
                      << owner.postPopState.LocalCounts()[100] << ',' << owner.postPopState.GlobalCounts()[100] << ','
                      << owner.postPopState.productionDirty << '\t' << extra << '\n';
        }

        // Group 2: Surface (BindSavedGame H/F), Connections (bridge-island), Building (TerrainType), Frame (CurrentTypes), Pop (TransmitPop)
        for (const std::string_view mode : {
                 "surf_H_false", "surf_H_true", "surf_bridge_connect", "frame_currentTypes",
                 "building_islandType", "pop_transmit"}) {
            Scene s(assets, "normal");
            auto& owner = *s.storage;
            owner.ownerMode.battle = true;
            std::string extra, err;
            s.trace.clear();

            if (mode == "surf_H_false" || mode == "surf_H_true") {
                // Arrange 3x3 island pad at (18..20, 18..20) plus island base & stalag; then place noIsland at (20,20) whose west/north give 'H' or directly pop noIsland with F west -> C, etc.
                // Let's make west (19,20)='E' and north (20,19)='B' -> NextLetter('E','B')='H'!Wait check raw-island-post-pop: E(0x45)->H(0x48)!
                // Need west/north cell heads of noIslandType(157) with codes whose side is 'E'.
                // Easier: put noIsland at (20,20) already containing frame for 'H' with loadingDepth=0, AND fill 3x3 at 18..20, 18..20 plus head at (18,18) owned by player 3, plus island 94 & stalag 95 at 20,20!
                s.globals->loadingDepth = 0U;
                owner.islandPostPopState.sharedLoadingDepth = &owner.LoadingDepth();
                s.savedGame = (mode == "surf_H_true");
                // Fill 3x3 cells (18..20, 18..20) with noIsland (157) at frame 0 (make sure frame has side 'H' in codes[157])
                auto findSideFrame = [&](std::uint32_t t, char side) -> std::uint32_t {
                    for (std::size_t i = 0; i < owner.codes[t].size(); ++i) {
                        if (owner.codes[t][i].side == static_cast<std::uint8_t>(side)) return static_cast<std::uint32_t>(i);
                    }
                    return 0U;
                };
                const auto hFrame = findSideFrame(157, 'H');
                o::Sid centerSurf{};
                for (int cx = 18; cx <= 20; ++cx) {
                    for (int cy = 18; cy <= 20; ++cy) {
                        const auto cellSid = AllocObj(owner, 0x506f08U, 157, 4, (cx == 18 && cy == 18) ? 3U : 0U, float(cx), float(cy));
                        Put(owner.pool.AllocatedBytes(cellSid), 36, hFrame);
                        owner.hash.MutableEntries(0)[cy * 256 + cx] = cellSid.value;
                        if (cx == 20 && cy == 20) centerSurf = cellSid;
                    }
                }
                const auto isl = AllocObj(owner, 0x506d98U, 94, 4, 0, 20.0f, 20.0f);
                const auto stg = AllocObj(owner, 0x501dd0U, 95, 4, 0, 20.0f, 20.0f);
                // Put isl & stg into surface hash bucket or general hash at (20,20) via PopAsset(flags=0)? Or register in hash directly?
                // Actually PopAsset on isl/stg with Pop().PopCurrent puts them in hash cleanly! Wait noIsland prefix calls connect & FindTypeAt.
                owner.PopAsset(isl, 20.0f, 20.0f, 0U);
                owner.PopAsset(stg, 20.0f, 20.0f, 0U);
                s.trace.clear();
                err = Capture([&] {
                    owner.PostPop().ActivationDepth() = 1U;
                    owner.PostPop().PostPopVirtual(centerSurf, 1U);
                });
                extra = std::to_string(unsigned(owner.pool.Slot(centerSurf)[34])) + "," + std::to_string(unsigned(owner.pool.Slot(isl)[34])) + "," + std::to_string(unsigned(owner.pool.Slot(stg)[34])) + "," + std::to_string(owner.pool.FreeCount());
            } else if (mode == "surf_bridge_connect") {
                const auto isl = AllocObj(owner, 0x506d98U, 94, 4, 0, 20.0f, 20.0f);
                const auto stg = AllocObj(owner, 0x501dd0U, 95, 4, 0, 20.0f, 20.0f);
                const auto brg = AllocObj(owner, 0x5034c8U, 82, 4, 2, 21.0f, 20.0f);
                owner.PopAsset(isl, 20.0f, 20.0f, 0U);
                owner.PopAsset(stg, 20.0f, 20.0f, 0U);
                owner.PopAsset(brg, 21.0f, 20.0f, 0U);
                s.trace.clear();
                err = Capture([&] {
                    owner.PostPop().ActivationDepth() = 1U;
                    owner.PostPop().PostPopVirtual(brg, 1U);
                });
                extra = std::to_string(unsigned(owner.pool.Slot(isl)[34])) + "," + std::to_string(Read32(owner.pool.Slot(isl), 36)) + "," + std::to_string(Read32(owner.pool.Slot(stg), 36)) + "," + std::to_string(unsigned(owner.pool.Slot(brg)[40])) + "," + std::to_string(owner.pool.FreeCount());
            } else if (mode == "frame_currentTypes") {
                const auto sid = AllocObj(owner, 0x501dd0U, 100, 4, 1, 20.0f, 21.0f);
                owner.PopAsset(sid, 20.0f, 21.0f, 0U);
                // Flip flags2 to island/bridge bit (0x2) AFTER Frame might have copied types: Frame().BindCurrentTypes must read live types!
                owner.Frame().StoreLevel(sid);
                const auto beforeLevel = unsigned(owner.pool.Slot(sid)[0x21]);
                owner.types[100].flags2 |= 2U;
                const auto afterLevel = owner.Frame().StoreLevel(sid);
                owner.Frame().Set(sid, 1, 0U);
                extra = std::to_string(beforeLevel) + "," + std::to_string(afterLevel) + "," + std::to_string(Read32(owner.pool.Slot(sid), 36));
            } else if (mode == "building_islandType") {
                const auto surf = AllocObj(owner, 0x506f08U, 97, 4, 1, 10.0f, 10.0f);
                owner.hash.MutableEntries(0)[10 * 256 + 10] = surf.value;
                const bool firstHas = owner.Building().HasIsland(10.0f, 10.0f);
                owner.GameAux()->TerrainType() = 98U;
                const bool afterChange = owner.Building().HasIsland(10.0f, 10.0f);
                const auto surf2 = AllocObj(owner, 0x506f08U, 98, 4, 1, 12.0f, 12.0f);
                owner.hash.MutableEntries(0)[12 * 256 + 12] = surf2.value;
                const bool matchNew = owner.Building().HasIsland(12.0f, 12.0f);
                extra = std::to_string(firstHas) + "," + std::to_string(afterChange) + "," + std::to_string(matchNew);
            } else if (mode == "pop_transmit") {
                const auto sid = AllocObj(owner, 0x501dd0U, 100, 4, 1, 22.0f, 22.0f);
                owner.Authority()->server = true;
                // flags=0x8 enables transmission? Check: kLocalMask=0x50 suppresses transmit; flags=0 or flags=8 transmits!
                const auto res = owner.PopAsset(sid, 22.0f, 22.0f, 0U);
                extra = std::to_string(static_cast<int>(res)) + "," + std::to_string(owner.hash.Cell(0, 22, 22) == sid.value);
            }
            std::cout << "surface\t" << mode << '\t' << Hex(err) << '\t' << Hex(s.trace) << '\t' << extra << '\n';
        }

        // Group 3: DefaultResourcePostPop dispatch across resource VTs + error gates
        struct Case { std::string_view name; std::uint32_t vt; std::uint8_t type; std::uint32_t flags; std::uint32_t loading; bool boss; std::string_view sceneKind; };
        const std::array cases{
            Case{"res_carrier", 0x503d80U, 100, 0U, 1U, false, "normal"},
            Case{"res_carrier_noGlobals", 0x503d80U, 100, 1U, 0U, true, "noGlobals"},
            Case{"res_damageable", 0x50a820U, 100, 1U, 0U, true, "normal"},
            Case{"res_bomb_gravity", 0x502c38U, 174, 1U, 0U, true, "normal"},
            Case{"res_bomb_heal", 0x502cf0U, 175, 1U, 0U, true, "normal"},
            Case{"res_forcefield", 0x507770U, 167, 1U, 0U, true, "normal"},
            Case{"res_nugget", 0x50dc30U, 154, 1U, 0U, true, "normal"},
            Case{"res_dude", 0x508cc8U, 70, 1U, 0U, true, "normal"},
            Case{"res_buried", 0x50a748U, 161, 1U, 0U, true, "normal"},
            Case{"res_buried_noGlobals", 0x50a748U, 161, 1U, 0U, true, "noGlobals"},
            Case{"res_ice_growing", 0x50e888U, 150, 1U, 0U, true, "normal"},
            Case{"res_factory", 0x509148U, 85, 1U, 0U, true, "normal"},
            Case{"res_geyser", 0x50da88U, 122, 1U, 0U, true, "normal"},
            Case{"res_generator", 0x501ea0U, 100, 1U, 0U, true, "normal"},
            Case{"res_decoration", 0x50b570U, 101, 1U, 0U, true, "normal"},
            Case{"res_residence_repop", 0x50f540U, 89, 0U, 0U, true, "normal"},
            Case{"res_residence_first_unwired", 0x50f540U, 89, 1U, 0U, true, "normal"},
        };
        for (const auto& tc : cases) {
            Scene s(assets, tc.sceneKind);
            auto& owner = *s.storage;
            s.globals->loadingDepth = tc.loading;
            owner.Authority()->boss = tc.boss;
            if (tc.name == "res_carrier") {
                const auto surf = AllocObj(owner, 0x506f08U, 157, 4, 0, 20.0f, 20.0f);
                owner.hash.MutableEntries(0)[20 * 256 + 20] = surf.value;
            }
            if (tc.name == "res_geyser") {
                owner.types[122].cost = 42.75f;
            }
            const auto sid = AllocObj(owner, tc.vt, tc.type, 4, 1, 20.0f, 20.0f);
            s.trace.clear();
            const auto err = Capture([&] {
                owner.PostPop().ActivationDepth() = 1U;
                owner.PostPop().PostPopVirtual(sid, tc.flags);
            });
            // Read after clean host teardown or keep regular summary
            std::cout << "resource\t" << tc.name << '\t' << Hex(err) << '\t' << Hex(s.trace) << '\t'
                      << owner.postPopState.TotalCost() << ',' << owner.postPopState.depth << ','
                      << Read16(owner.pool.Slot(sid), 12) << ',' << Read32(owner.pool.Slot(sid), 36) << ','
                      << RegularSummary(owner, sid) << '|' << ListSummary(owner.sidLists.dudes) << '|'
                      << ListSummary(owner.sidLists.geysers) << '\n';
        }
        return 0;
    } catch (const std::exception& error) {
        std::cerr << error.what() << '\n';
        return 1;
    }
}
