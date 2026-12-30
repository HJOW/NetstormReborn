// Squid 소유자 지정(vtable +0x74)을 저장된 실제 PE 제한 x86 관찰과 비교한다.
#include "TestSupport.h"
#include "o/SquidOwner.h"
#include "client/ClientPlayerRecords.h"
#include "o/RawPlayerParticipation.h"
#include <algorithm>
#include <cstdio>
#include <fstream>
#include <map>
#include <memory>
#include <stdexcept>
#include <string>

using namespace netstorm::o;
// 이 파일 안에서만 쓰는 도우미다: Scene.
namespace {
// 분석 도구와 같은 합성 풀 크기·객체 번호·타입 번호·목록 저장 칸 수다. 실제 게임 월드 배치를 뜻하지 않는다.
constexpr std::uint32_t kCapacity = 24000, kObjectType = 82, kListSlots = 6, kOwners = 9;
constexpr Sid kTarget{50};
// 명시적인 C++ 보호 예외를 원본 assert 실행 없이 확인한다.
template<class F> bool Throws(F action) { try { action(); return false; } catch (const std::exception&) { return true; } }
// 주석/빈 행을 제외하되 마지막 빈 필드도 보존하는 구분자 판독기다.
std::vector<std::string> Split(std::string_view text, char separator) {
    std::vector<std::string> result;
    std::size_t begin = 0;
    // 남은 마지막 필드까지 추가한다.
    for (;;) {
        const auto end = text.find(separator, begin);
        result.emplace_back(text.substr(begin, end == std::string_view::npos ? end : end - begin));
        if (end == std::string_view::npos) return result;
        begin = end + 1;
    }
}
// Git에 저장된 실제 기계어 기대값만 읽는다. Python/원본 PE는 테스트에 필요 없다.
const std::vector<std::vector<std::string>>& Fixture() {
    static const auto rows = [] {
        std::ifstream input(NETSTORM_OWNER_FIXTURE);
        if (!input) throw std::runtime_error("Missing owner fixture");
        std::vector<std::vector<std::string>> result;
        std::string line;
        // 설명 주석만 건너뛴다.
        while (std::getline(input, line)) {
            if (!line.empty() && line.back() == '\r') line.pop_back();
            if (!line.empty() && line.front() != '#') result.push_back(Split(line, '\t'));
        }
        return result;
    }();
    return rows;
}
// fixture의 부호 없는 DWORD 필드를 읽는다.
std::uint32_t Number(const std::string& value) { return static_cast<std::uint32_t>(std::stoul(value)); }
// Python zlib와 같은 전체 버퍼 Adler-32다.
std::uint32_t Adler(std::span<const std::uint8_t> bytes) {
    // 표준 소수다. 슬롯은 짧아 매 바이트마다 나머지를 취해도 된다.
    constexpr std::uint64_t prime = 65521;
    std::uint64_t a = 1, b = 0;
    // 바이트열의 Adler-32 두 누적값을 계산한다.
    for (auto byte : bytes) { a = (a + byte) % prime; b = (b + a) % prime; }
    return static_cast<std::uint32_t>((b << 16) | a);
}
// 판본마다 풀과 장부를 한 번 만들고, genus 값마다 타입 표가 다른 SquidOwner를 만들어 둔다.
struct Scene {
    // edition: 판본별 필드 배치와 동작을 선택하는 원본 버전. 입력 구성 또는 실행 결과 대조에 사용한다.
    OriginalEdition edition;
    // pool: 객체 슬롯의 생성·조회·반납에 사용하는 SID 풀. 입력 구성 또는 실행 결과 대조에 사용한다.
    SidPool pool;
    // bookkeeping: 객체 종류·소유자별 등록 목록과 개수를 관리하는 장부. 입력 구성 또는 실행 결과 대조에 사용한다.
    SquidPostPopState bookkeeping;
    // mode: 소유자 지정이 읽는 원본 모드 전역이다. 패치 주소 / CD 주소를 괄호에 둔다 (SquidOwnerMode).
    SquidOwnerMode mode;
    // owners: 소유자. 입력 구성 또는 실행 결과 대조에 사용한다.
    std::map<std::uint32_t, std::unique_ptr<SquidOwner>> owners;
    // 판본별 풀을 만들고 SID 5~70을 할당해 합성 번호 50을 쓸 수 있게 한다.
    explicit Scene(OriginalEdition which) : edition(which), pool(which, kCapacity, false) {
        // 클라이언트 영역의 앞 슬롯들을 할당해 합성 번호 50을 준비한다.
        for (int i = 5; i <= 70; ++i) CHECK(pool.Allocate(2).value == i);
    }
    // 장면이 10.78 판본인지 돌려준다.
    bool Patch() const { return edition == OriginalEdition::Patch1078; }
    // 판본별 소유자·extra 필드 위치다.
    std::size_t OwnerOffset() const { return Patch() ? 0x22 : 0x20; }
    // 판본에 따른 extra 필드의 오프셋을 돌려준다.
    std::size_t ExtraOffset() const { return Patch() ? 0x28 : 0x23; }
    // 타입 표는 SquidOwner가 복사하므로 genus 값마다 하나씩 만들어 재사용한다.
    SquidOwner& For(std::uint32_t genus) {
        auto& slot = owners[genus];
        if (!slot) {
            std::vector<RiftTypeRecord> types(Patch() ? 188 : 171);
            types[kObjectType].flags2 = genus;
            slot = std::make_unique<SquidOwner>(pool, types, bookkeeping, mode);
        }
        return *slot;
    }
};
// 판본 이름으로 고른 행을 모두 재생한다.
void ReplayEdition(const std::string& name, std::size_t minimum,bool bound=false,bool nonchallengeOnly=false) {
    Scene scene(name == "originals" ? OriginalEdition::Patch1078 : OriginalEdition::Cd1072);
    netstorm::client::ClientPlayerRecords records([](auto bytes) { std::fill(bytes.begin(),bytes.end(),std::uint8_t{0x79}); }); // 선택한 새 경로만 실제 할당 소유자를 쓴다.
    std::unique_ptr<netstorm::client::ClientPlayerRecords::Use> use; // Scene 목록 소비가 끝날 때까지 고정 Player뷰를 대여한다.
    std::array<std::span<std::uint32_t>,kOwners> backing{}; // Native의6칸 전체를 비교하는 초기 실제 factory 물리다.
    const auto put=[&](std::uint32_t owner,std::uint32_t offset,std::uint32_t value) { // fixture의 원시 Player 헤더 입력4BYTE다.
        auto raw=records.Records();for (std::uint32_t byte=0;byte<4;++byte) raw[owner*180+offset+byte]=static_cast<std::uint8_t>(value>>(byte*8)); // 현재 같은 Player만 쓴다.
    };
    if (bound) {
        use=records.Acquire();use->Initialize([&](auto owner,auto mask) {
            PlayerParticipationState state;std::array<std::uint8_t,9> hidden{}; // 실제 초기화 전역 known0과 숨김 BSS 입력이다.
            RawPlayerParticipation initial(OriginalEdition::Patch1078,records.Records(),records.Alliances(),hidden,state,{});initial.SetAlliance(owner,mask);
        });
        for (std::uint32_t owner=0;owner<kOwners;++owner) { // 새 제품과 동일한 현재 raw 헤더 연결을 만든다.
            use->BindFactory(scene.bookkeeping.ownerFactories[owner],owner);backing[owner]=scene.bookkeeping.ownerFactories[owner].Storage();
        }
    }
    std::size_t rows = 0;
    // 한 줄이 한 입력이다.
    for (const auto& row : Fixture()) {
        if (row[0] != "Owner" || row[1] != name) continue;
        CHECK(row.size() == 14);
        if (nonchallengeOnly && row[4]!="0") continue; // 새 집중 재생에서는 기존 MP/challenge 입력을 실행하지 않는다.
        scene.mode.fort = Number(row[2]) != 0;
        scene.mode.battle = Number(row[3]) != 0;
        scene.mode.challenge = Number(row[4]) != 0;
        // 슬롯을 0으로 지우고 타입·상태·소유자·extra만 채운다.
        auto raw = scene.pool.AllocatedBytes(kTarget);
        std::fill(raw.begin(), raw.end(), std::uint8_t{});
        raw[10] = static_cast<std::uint8_t>(kObjectType);
        raw[11] = static_cast<std::uint8_t>(Number(row[6]));
        raw[scene.OwnerOffset()] = static_cast<std::uint8_t>(Number(row[8]));
        raw[scene.ExtraOffset()] = static_cast<std::uint8_t>(Number(row[7]));
        // 소유자마다 "용량:개수:항목들"이다. 용량까지만 장부 목록에 넣고 그 뒤 칸은 원본 저장소의 옛 메모리로 따로 든다.
        const auto lists = Split(row[10], '|');
        CHECK(lists.size() == kOwners);
        std::vector<std::vector<std::uint32_t>> stale(kOwners);
        // 소유자마다 fixture의 factory 목록 용량과 항목을 장부에 채운다.
        for (std::uint32_t owner = 0; owner < kOwners && owner < lists.size(); ++owner) {
            const auto parts = Split(lists[owner], ':');
            const auto entries = Split(parts.at(2), ',');
            const std::uint32_t capacity = Number(parts.at(0));
            auto& list = scene.bookkeeping.ownerFactories[owner];
            if (!bound) list.entries.clear();
            // 앞쪽 용량만큼이 실제 목록 배열이다.
            for (std::uint32_t i = 0; i < kListSlots; ++i) {
                const auto value = Number(entries.at(i));
                if (bound) backing[owner][i]=value;
                else if (i < capacity) list.entries.push_back(value); else stale[owner].push_back(value);
            }
            if (bound) { put(owner,4,capacity);put(owner,8,Number(parts.at(1))); }
            else list.count = Number(parts.at(1));
        }
        scene.For(Number(row[5])).Set(kTarget, Number(row[9]));
        // 결과: 소유자 바이트, 소유자마다 "개수:저장 칸 전체", 슬롯 Adler-32.
        std::string actual;
        // 소유자별 factory 목록을 개수와 저장 칸 전체로 직렬화한다.
        for (std::uint32_t owner = 0; owner < kOwners; ++owner) {
            const auto& list = scene.bookkeeping.ownerFactories[owner];
            if (owner) actual += '|';
            actual += std::to_string(list.Count()) + ':';
            std::vector<std::uint32_t> all; // Native의 비활성 꼬리까지 같은 실제6칸을 비교한다.
            if (bound) all.assign(backing[owner].begin(),backing[owner].begin()+kListSlots);
            else { all=list.entries;all.insert(all.end(), stale[owner].begin(), stale[owner].end()); }
            // 저장 칸 전체를 쉼표로 잇는다.
            for (std::size_t i = 0; i < all.size(); ++i) { if (i) actual += ','; actual += std::to_string(all[i]); }
        }
        const auto after = scene.pool.Slot(kTarget);
        const bool same = after[scene.OwnerOffset()] == Number(row[11]) && actual == row[12] && Adler(after) == Number(row[13]);
        CHECK(same);
        if (!same) {
            std::printf("  %s 소유자 %s→%s genus %s 모드 %s%s%s\n    기대 %s | %s\n    실제 %u | %s\n", name.c_str(), row[8].c_str(), row[9].c_str(),
                row[5].c_str(), row[2].c_str(), row[3].c_str(), row[4].c_str(), row[11].c_str(), row[12].c_str(),
                static_cast<unsigned>(after[scene.OwnerOffset()]), actual.c_str());
            break;
        }
        ++rows;
    }
    if (nonchallengeOnly) CHECK(rows==minimum);else CHECK(rows>=minimum); // 새 부분집합은 최초 고정744행 전체가 필요하다.
}
}

// 패치 10.78의 실제 기계어 관찰을 재생한다.
TEST_CASE(owner_patch_x86_fixture) { ReplayEdition("originals", 1000); }
// 같은 최초 PE fixture를 실제 Client Player+0/+4/+8과 같은 factory 할당으로 다시 재생한다.
TEST_CASE(owner_patch_x86_bound_player_records_fixture) { ReplayEdition("originals",1000,true); }
// CD 10.72 배포본의 관찰.
TEST_CASE(owner_cd_x86_fixture) { ReplayEdition("originalCD", 1000); }
// 추가 10.37 실행 파일은 CD와 같은 코드 배치지만 별도 PE의 출력을 재생한다.
TEST_CASE(owner_1037_x86_fixture) { ReplayEdition("original1037", 1000); }
// 실제 진단 장치 부재의 중단과 유효 번호가 선택한 목록 물리 부재의 늦은 중단을 구별한다.
TEST_CASE(owner_rejects_out_of_range_players_before_writing) {
    Scene scene(OriginalEdition::Patch1078);
    auto raw = scene.pool.AllocatedBytes(kTarget);
    std::fill(raw.begin(), raw.end(), std::uint8_t{});
    raw[10] = static_cast<std::uint8_t>(kObjectType);
    raw[scene.OwnerOffset()] = 3;
    scene.mode.battle = true;
    auto& owner = scene.For(0x4000);
    scene.bookkeeping.ownerFactories[3].entries = {kTarget.value, 0};
    scene.bookkeeping.ownerFactories[3].count = 1;
    CHECK(Throws([&] { owner.Set(kTarget, 9); }));
    scene.mode.challenge = true;
    CHECK(Throws([&] { owner.Set(kTarget, 0); }));
    CHECK(Throws([&] { owner.Set(kTarget, 20); }));
    CHECK(Throws([&] { owner.Set(kTarget, 40); }));
    // challenge의 유효20은 제거/BYTE 뒤 목록 물리에서 중단되고, 무효40의 미연결 진단은 그 상태를 보존한다.
    CHECK(scene.pool.Slot(kTarget)[scene.OwnerOffset()] == 20);
    CHECK(scene.bookkeeping.ownerFactories[3].count == 0);
}

// 원문 첫 관측의 비challenge744행을 실제 Player factory 물리로만 다시 읽는다.
TEST_CASE(owner_current_patch_nonchallenge_bound_fixture) { ReplayEdition("originals",744,true,true); }
// CD의 별도 목록/슬롯 배치를 같은 비challenge744행으로 확인한다.
TEST_CASE(owner_current_cd_nonchallenge_fixture) { ReplayEdition("originalCD",744,false,true); }
