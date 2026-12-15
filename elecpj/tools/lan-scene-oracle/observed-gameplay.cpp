// 실제 Client Gameplay 값을 변경 없이 원래 폭의 비트로 읽는 관측기다.
#include "observed-gameplay.h"
#include "client/ClientGameplayGlobals.h"
#include <array>
#include <bit>
#include <cstdint>
#include <sstream>

namespace netstorm::observation { // 제품 상태를 소유하지 않는 검사 전용 출력 범위다.
// 같은 Session 요청 안에서 현재22필드·권한·마나 범위·전투 옵션·사제 기한을 읽는다.
std::string DumpObservedGameplay(client::ClientGameplayGlobals& gameplay) {
    const std::array<std::uint32_t,22> fields{{
        std::bit_cast<std::uint32_t>(gameplay.ManaRadius()),
        static_cast<std::uint32_t>(gameplay.FullDeck()),
        static_cast<std::uint32_t>(gameplay.FortKeepGenus()),
        static_cast<std::uint32_t>(gameplay.StateAuxFC4()),
        static_cast<std::uint32_t>(gameplay.MapRevision()),
        static_cast<std::uint32_t>(gameplay.ShowGameTime()),
        static_cast<std::uint32_t>(gameplay.BattleClockStamp()),
        static_cast<std::uint32_t>(gameplay.BattleClockOrigin()),
        static_cast<std::uint32_t>(gameplay.DrawWater()),
        static_cast<std::uint32_t>(gameplay.HideBuildings()),
        static_cast<std::uint32_t>(gameplay.DenySalvage()),
        static_cast<std::uint32_t>(gameplay.DenyAscend()),
        static_cast<std::uint32_t>(gameplay.PatchDiagnostic()),
        static_cast<std::uint32_t>(gameplay.PatchSample()),
        static_cast<std::uint32_t>(gameplay.WorldCells()),
        static_cast<std::uint32_t>(gameplay.GameServerPort()),
        static_cast<std::uint32_t>(gameplay.LocalAddress()),
        static_cast<std::uint32_t>(gameplay.DrawHash()),
        static_cast<std::uint32_t>(gameplay.DrawFire()),
        static_cast<std::uint32_t>(gameplay.DrawSpot()),
        static_cast<std::uint32_t>(gameplay.DrawBoard()),
        static_cast<std::uint32_t>(gameplay.FireMode())
    }}; // JS 선언 순서와 같은 원천 getter를 명시하며 결과값을 생성하지 않는다.
    std::ostringstream out; // 게임 저장소와 분리된 UTF-8 TSV 출력 버퍼다.
    out<<"netstorm_gameplay_globals\t1\n";
    out<<"gameplayFields";
    for (const auto value:fields) out<<'\t'<<value; // 원래 DWORD/float 비트를 생략하지 않는다.
    out<<"\ngameplayAuthority\t"<<gameplay.Server()<<'\t'<<gameplay.Boss();
    out<<"\ngameplayManaRanges";
    for (const auto value:gameplay.ManaRanges()) out<<'\t'<<std::bit_cast<std::uint32_t>(value); // 산술 변환 없이 단정도 비트를 보존한다.
    out<<"\ngameplayBattleOptions";
    for (const auto value:*gameplay.BattleOptionsOwner()) out<<'\t'<<+value; // BYTE를 문자로 출력하지 않는다.
    out<<"\ngameplayPriestTaken";
    for (const auto value:gameplay.PriestTakenDeadlines()) out<<'\t'<<std::bit_cast<std::uint64_t>(value); // 기한 double의 전체64비트다.
    out<<'\n';return out.str();
}
}
