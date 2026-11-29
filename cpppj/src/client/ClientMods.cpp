// 실제 Client/Session 조회와 원래 FIFO만 사용하며 별도 게임 상태를 만들지 않는다.
#include "client/ClientMods.h"
#include "client/ModLanBattle.h"
#include "client/ClientMain.h"
#include "client/ClientConnectionGlobals.h" // guest 실행기의 반납과 별개인 Client 장부를 빌린다.
#include "client/ClientRandomGlobals.h"
#include "client/ClientTimeSource.h"
#include "client/GameWorld.h"
#include "o/SpStore.h"
#include "o/SquidReward.h"
#include <algorithm>
#include <cmath>
#include <utility>

namespace netstorm::client::modding { // 같은 실제 소유자의 값 사본만 모드에 공개한다.
namespace { // 공유 소유권/원문 정수의 읽기 전용 보조 함수다.
// 동일 주소에 재할당된 다른 World를 같은 미션으로 오인하지 않는다.
bool SameOwner(const std::weak_ptr<GameWorld>& left, const std::weak_ptr<GameWorld>& right) { return !left.owner_before(right) && !right.owner_before(left); }
// 원문 필드를 비정렬 호스트 포인터 변환 없이 읽는다.
std::uint32_t Dword(std::span<const std::uint8_t> bytes, std::size_t offset) {
    std::uint32_t value = 0;
    // little endian 네 바이트를 정수 값으로만 조립한다.
    for (unsigned index = 0; index < 4; ++index) value |= static_cast<std::uint32_t>(bytes[offset + index]) << (index * 8U);
    return value;
}
} // namespace

// 실제 호스트의 입력/시계 대여는 VM에 전달하지 않는다.
ClientMods::ClientMods(Client& client, std::function<ClientModView()> view) : client_(client), view_(std::move(view)), forcedOff_(client.ModsForcedOff() || FixedClientTimeEnabled()) {
    if (!view_) throw std::invalid_argument("실제 모드 World/UI 조회 장치 누락");
    ModSessionHost host;
    host.execution=client_.ConnectionGlobals()->ExecutionLedger(); // 생성/등록/시작 누계는 현재 runner가 끝나도 보존한다.
    host.snapshot = [this] { return Snapshot(); };
    host.sessionSeed = [this] { return seed_; };
    host.beginInput = [this] { const auto current = client_.Poll(0); pointer_ = {current.x, current.y}; };
    host.commit = [this](const auto& output, auto sequence, const auto& id) {
        const auto snapshot = Snapshot(); const auto view = view_();
        bool blocked = view.inputBlocked || client_.TextCompositionActive();
        // 사람이 누르고 있는 마우스와 모드의 누름/뗌을 섞지 않는다.
        for (const auto code : {InputCode::kLeftButton, InputCode::kRightButton, InputCode::kMiddleButton}) if (!(client_.Poll(code).code & InputCode::kRelease)) blocked = true;
        auto result = QueueModOutput(output, sequence, id, snapshot, client_.Input(), blocked, pointer_);
        if (result.pointer) pointer_ = *result.pointer;
        return result.results;
    };
    host.holdClock = [this] { client_.PushGamePause(); };
    host.releaseClock = [this] { client_.PopGamePause(); };
    host.fault = [this](const auto& id, const auto& package, const auto& error) { if(disposed_)return;const auto found=sessionBattles_.find(runner_->SessionId());if(found!=sessionBattles_.end())if(const auto battle=found->second.lock())battle->MarkFault(id,package);if(fault)fault(id,package,error); }; // 다음 설정 저장 성공과 별개로 해당 전투의 같은 원문 오류를 먼저 보존한다.
    runner_ = std::make_unique<ModSessionRunner>(std::move(host), forcedOff_);
}
// 실행기의 마지막 사건도 실제 Client가 살아 있을 때 끝낸다.
ClientMods::~ClientMods() { Dispose(); }
// 현재 미션의 VM/원문을 교체하지 않는다.
void ClientMods::SetNextPackages(std::vector<platform::modding::ModPackageResult> packages, platform::modding::ModRuntimeSources sources) { if (!forcedOff_) runner_->SetNextPackages(std::move(packages), std::move(sources)); }
// 조회는 접속/SP 초기화가 끝난 실제 단일 플레이의 값만 복사한다.
platform::Json ClientMods::Snapshot() {
    using platform::Json;
    const int width = client_.GetScreen().Width(), height = client_.GetScreen().Height();
    auto snapshot = EmptyModSnapshot(width, height);
    if (forcedOff_ || disposed_) return snapshot;
    const auto view = view_(); const auto world = view.world.lock();
    if (!view.active || !world || SameOwner(view.world, retiredWorld_) || client_.Edition() != o::OriginalEdition::Patch1078) return snapshot;
    auto& session = world->Session();
    if (world->Connecting() || world->PreparingFort() || session.ConnectionCallbackActive() || !session.LocalConnectionReady() || !session.SpStore().Initialized() || session.Editor()) return snapshot;
    if(view.lan&&!view.lan->Ready())return snapshot;
    if (!SameOwner(view.world, observedWorld_)) { observedWorld_ = view.world; sessionId_ = "session-" + std::to_string(++serial_);clock_.Reset();if(view.lan){seed_=*view.lan->Seed();sessionBattles_[sessionId_]=view.lan;runner_->SetSessionPackages(sessionId_,view.lan->SessionPackages(),view.lan->Frozen()->sources);}else seed_ = client_.RandomGlobals()->FortCoreSeed(); } // LAN 고정 원문은 다음 미션 설정을 덮어쓰지 않는다.
    const auto rect = world->MapView(); const auto owner = session.LocalOwner();
    auto state = Json::MakeObject().Set("sessionId", sessionId_).Set("mission", view.mission).Set("gameSeconds", clock_.Observe(client_.Time().game)).Set("localOwner", owner >= 1 && owner <= 8 ? Json(owner) : Json{}).Set("paused", client_.Paused())
        .Set("logicalSize", Json::MakeObject().Set("width", width).Set("height", height)).Set("mapRect", Json::MakeObject().Set("left", rect.left).Set("top", rect.top).Set("right", rect.right).Set("bottom", rect.bottom));
    auto players = Json::MakeArray(); const auto records = session.PlayerRecords(); const auto alliances = session.Alliances();
    // 현재 사람 참가 비트 또는 실제 Brain이 있는 소유자만 번호순으로 반환한다.
    for (std::uint32_t player = 1; player <= 8; ++player) {
        if (!(Dword(records, player * 180U + 0x50U) & 1U) && !session.Participation().Brain(player)) continue;
        auto allies = Json::MakeArray();
        // 방향별 원문 동맹표를 자기 자신 제외 오름차순으로 복사한다.
        for (std::uint32_t other = 1; other <= 8; ++other) if (other != player && alliances[player * 9U + other]) allies.Push(other);
        const double sp = session.Sp(player);
        if (!std::isfinite(sp) || sp < 0 || sp > 0xffffffffU || std::floor(sp) != sp) throw ModBoundaryError("실제 Player SP의 공개 정수 범위 오류");
        players.Push(Json::MakeObject().Set("owner", player).Set("stormPower", static_cast<std::uint32_t>(sp)).Set("allies", std::move(allies)));
    }
    Json selection; const auto selected = world->Selected(); const auto& pool = session.Core().pool;
    if (selected >= 5 && selected < pool.Capacity() && selected <= 65535U) {
        const o::Sid sid{static_cast<std::uint16_t>(selected)}; const auto raw = pool.Slot(sid);
        if (!(raw[11] & 7U) && raw[10] >= 70) selection = Json::MakeObject().Set("typeId", raw[10]).Set("owner", raw[34]).Set("health", session.HitPoints().HasHitPoints(sid) ? Dword(raw, 26) : 0U);
    }
    return ValidateModSnapshot(Json::MakeObject().Set("state", std::move(state)).Set("players", std::move(players)).Set("selection", std::move(selection)));
}
// 정상 실행은 원래 입력 단계에서만 큐를 사용한다.
void ClientMods::BeforeInput() { if (!disposed_) runner_->BeforeInput(); }
// 모든 프레임의 실제 Kernel/표시 처리가 끝난 뒤 한 번 호출한다.
void ClientMods::AfterFrame() { if (!disposed_) { runner_->AfterFrame();const auto current=runner_->SessionId();std::erase_if(sessionBattles_,[&](const auto& entry){return entry.first!=current&&entry.first!=sessionId_;}); } } // 이전 종료 사건의 오류 callback이 끝난 뒤에만 약한 매핑을 수거한다.
// 반납 중인 실제 World를 다시 조회하지 않고 마지막 사본으로 끝낸다.
void ClientMods::End(std::string reason) { if (!disposed_) { retiredWorld_ = observedWorld_; runner_->End(std::move(reason));sessionBattles_.clear(); } }
// 늦은 오류 저장은 실제 관리 저장소 반납보다 먼저 끊는다.
void ClientMods::Dispose() { if (!disposed_) { disposed_ = true; runner_->Dispose();sessionBattles_.clear(); fault = {}; view_ = {}; } }
// 관리 UI와 고정 목적 검사만 실제 실행기의 읽기 전용 진단을 사용한다.
ModSessionRunner& ClientMods::Runner() { return *runner_; }
// 강제 비활성인 검사는 모드 파일/설정도 읽지 않는다.
bool ClientMods::ForcedOff() const { return forcedOff_; }
platform::Json ClientMods::Diagnostics()const{return platform::Json::MakeObject().Set("forcedOff",forcedOff_).Set("active",static_cast<std::uint32_t>(runner_->ActiveCount())).Set("sessionId",runner_->SessionId()).Set("seed",seed_).Set("snapshot",runner_->SnapshotCopy()).Set("clockHeldObservations",clock_.HeldObservations()).Set("nativeGameSeconds",client_.Time().game);} // MCP 보고는 원문/입력/새 세션을 실행하지 않는다.
} // namespace netstorm::client::modding
