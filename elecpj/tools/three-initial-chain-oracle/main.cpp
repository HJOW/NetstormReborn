// 보존된 Client 슬롯을 실제 C++ Pool에 복원해 원문 종속 순회만 관찰한다.
#include "o/RawSquidDestroy.h"
#include "o/SquidHash.h"
#include "o/SquidUnpop.h"
#include <algorithm>
#include <array>
#include <cstdint>
#include <iostream>
#include <map>
#include <sstream>
#include <stdexcept>
#include <string>
#include <vector>

// 제품 C++ 원본 복원 형식이다.
namespace o = netstorm::o;

// 이 파일 안에서만 쓰는 도우미다: TraversalComplete, Capture.
namespace {
// 순회 뒤 선택 조회에서 중단해 실제 삭제·공간 변경은 실행하지 않는다.
struct TraversalComplete {};
// 한 독립 Client의 원래 SID·50바이트와 종속 머리다.
struct Capture {
    std::string sample; // 독립 Node 관측 이름이다.
    unsigned owner{}; // 해당 Client의 소유자 번호다.
    std::map<std::uint16_t, std::array<std::uint8_t, 50>> rows; // 원래 SID와 슬롯 바이트다.
    std::vector<std::uint16_t> roots; // 원래 종속 머리를 가진 부모 순서다.
};

// 고정 폭 16진 슬롯을 원래 바이트로 읽는다.
std::array<std::uint8_t, 50> Decode(const std::string& text) {
    if (text.size() != 100) throw std::runtime_error("슬롯 폭 오류");
    std::array<std::uint8_t, 50> result{};
    // 각 한 바이트를 두 자리에서 빠짐없이 복원한다.
    for (std::size_t i = 0; i < result.size(); ++i) {
        const auto digit = [](char value) -> unsigned {
            if (value >= '0' && value <= '9') return static_cast<unsigned>(value - '0');
            if (value >= 'a' && value <= 'f') return static_cast<unsigned>(value - 'a' + 10);
            throw std::runtime_error("슬롯 16진 오류");
        };
        result[i] = static_cast<std::uint8_t>(digit(text[i * 2]) * 16 + digit(text[i * 2 + 1]));
    }
    return result;
}

// 현재 실제 Pool에 관측 슬롯을 놓고 각 머리의 실제 C++ 효과 순서를 출력한다.
void Run(const Capture& input) {
    constexpr unsigned serverFirst = 15000, predictableFirst = 23001;
    if (input.rows.empty() || input.roots.empty()) throw std::runtime_error("빈 Client 관측");
    unsigned maxClient = 4, maxServer = serverFirst - 1;
    // 실제 관측의 클라이언트·서버 영역만 할당하며 예측 슬롯을 임의로 대체하지 않는다.
    for (const auto& [sid, raw] : input.rows) {
        static_cast<void>(raw);
        if (sid >= 5 && sid < serverFirst) maxClient = std::max(maxClient, static_cast<unsigned>(sid));
        else if (sid >= serverFirst && sid < predictableFirst) maxServer = std::max(maxServer, static_cast<unsigned>(sid));
        else throw std::runtime_error("관측 SID 영역 오류");
    }
    o::SidPool pool(o::OriginalEdition::Patch1078, 32768);
    // 두 자유 목록에서 실제 SID가 순차 확보됐는지 확인한다.
    for (unsigned sid = 5; sid <= maxClient; ++sid) if (pool.Allocate(2).value != sid) throw std::runtime_error("Client SID 확보 순서 오류");
    // 서버 SID 범위를 순서대로 할당하며 기대한 번호가 나오는지 확인한다.
    for (unsigned sid = serverFirst; sid <= maxServer; ++sid) if (pool.Allocate().value != sid) throw std::runtime_error("서버 SID 확보 순서 오류");
    // 순회 전에 보존된 원래 슬롯만 같은 실제 주소에 기록한다.
    for (const auto& [sid, raw] : input.rows) {
        auto slot = pool.AllocatedBytes(o::Sid{sid});
        std::copy(raw.begin(), raw.end(), slot.begin());
    }
    std::vector<o::RiftTypeRecord> types(188);
    o::SquidHash hash;
    std::vector<std::uint8_t> spots(65536);
    o::SquidUnpop unpop(pool, hash, spots);
    o::RawSquidDestroy destroy(pool, unpop, types);
    // 진단은 오류를 숨기지 않으며 로그만 화면에 섞지 않는다.
    destroy.BindPatchDiagnostics({[](auto, auto, auto) { throw std::runtime_error("C++ 순회 원본 단언"); }, [](auto, auto) {}, {}});
    // 각 머리는 실제 공통 삭제 본문의 종속 순회까지만 개별 실행한다.
    for (const auto root : input.roots) {
        const auto before = pool.Slot(o::Sid{root})[11];
        std::vector<std::uint16_t> released, destroyed;
        o::SquidDestroyHooks hooks;
        hooks.emit = [&](const o::SquidDestroyEvent& event) {
            if (event.effect == o::SquidDestroyEffect::PreDestroy) destroy.CompletePreDestroy();
            else if (event.effect == o::SquidDestroyEffect::ReleaseDependent) released.push_back(event.sid.value);
            else if (event.effect == o::SquidDestroyEffect::DestroyDependent) destroyed.push_back(event.sid.value);
        };
        hooks.selectedRaw = []() -> std::uint32_t { throw TraversalComplete{}; };
        bool stopped = false;
        try { destroy.Destroy(o::Sid{root}, 0, hooks); }
        catch (const TraversalComplete&) { stopped = true; }
        if (!stopped || released != destroyed || destroy.PreDepth() != 0) throw std::runtime_error("C++ 종속 순회 완료 오류");
        pool.AllocatedBytes(o::Sid{root})[11] = before;
        std::cout << input.sample << '\t' << input.owner << '\t' << root << '\t' << unsigned(pool.Slot(o::Sid{root})[10]);
        // 실제 원문이 방문한 SID와 현재 TYPE을 그대로 기록한다.
        for (const auto sid : released) std::cout << '\t' << sid << ':' << unsigned(pool.Slot(o::Sid{sid})[10]);
        std::cout << '\n';
    }
}
}

// TSV의 각 Client를 독립 풀로 읽어 실제 C++ 순회 결과만 표준 출력한다.
int main() {
    try {
        Capture capture; std::string line; bool open = false;
        // 입력 그룹과 슬롯·머리를 순서대로 처리한다.
        while (std::getline(std::cin, line)) {
            if (!line.empty() && line.back() == '\r') line.pop_back();
            std::istringstream input(line); std::string kind; input >> kind;
            if (kind == "BEGIN") { if (open) throw std::runtime_error("중첩 Client 입력"); capture = {}; input >> capture.sample >> capture.owner; open = true; }
            else if (kind == "ROW") { unsigned sid{}; std::string hex; input >> sid >> hex; if (!open || sid > 65535 || !capture.rows.emplace(static_cast<std::uint16_t>(sid), Decode(hex)).second) throw std::runtime_error("슬롯 입력 오류"); }
            else if (kind == "ROOT") { unsigned sid{}; input >> sid; if (!open || sid > 65535) throw std::runtime_error("머리 입력 오류"); capture.roots.push_back(static_cast<std::uint16_t>(sid)); }
            else if (kind == "END") { if (!open) throw std::runtime_error("Client 종료 오류"); Run(capture); open = false; }
            else throw std::runtime_error("알 수 없는 입력 행");
            if (!input && kind != "END") throw std::runtime_error("잘못된 입력 행");
        }
        if (open) throw std::runtime_error("Client 입력 미완료");
        return 0;
    } catch (const std::exception& error) { std::cerr << error.what() << '\n'; return 1; }
}
