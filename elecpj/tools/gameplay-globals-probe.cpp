// 원래 장기 저장소의 초기/구별 가능한 합성 값만 출력하는 창 없는 프로브다.
#include "client/ClientGameplayGlobals.h"
#include <bit>
#include <cstdint>
#include <iostream>
#include <string>
namespace netstorm::observation { // 읽기 전용 관측 본문은 별도 번역 단위에서 링크한다.
std::string DumpObservedGameplay(client::ClientGameplayGlobals& gameplay); // 같은 현재 저장소의 TSV를 반환한다.
}
// 초기 물리와 구별 가능한 각 필드 값을 차례로 출력해 관측 순서와 원래 폭을 검사한다.
int main() {
    netstorm::client::ClientGameplayGlobals gameplay; // 실제 Client 소유자만 만들며 게임/창은 실행하지 않는다.
    std::cout<<netstorm::observation::DumpObservedGameplay(gameplay);
    gameplay.ManaRadius()=std::bit_cast<float>(0x3f800001U);
    gameplay.FullDeck()=0x45670001U;
    gameplay.FortKeepGenus()=0x45670002U;
    gameplay.StateAuxFC4()=0x45670003U;
    gameplay.MapRevision()=0x45670004U;
    gameplay.ShowGameTime()=0x45670005U;
    gameplay.BattleClockStamp()=0x45670006U;
    gameplay.BattleClockOrigin()=0x45670007U;
    gameplay.DrawWater()=0x45670008U;
    gameplay.HideBuildings()=0x45670009U;
    gameplay.DenySalvage()=std::bit_cast<std::int32_t>(0x8123000aU);
    gameplay.DenyAscend()=std::bit_cast<std::int32_t>(0x8123000bU);
    gameplay.PatchDiagnostic()=0x4567000cU;
    gameplay.PatchSample()=0x4567000dU;
    gameplay.WorldCells()=std::bit_cast<std::int32_t>(0x8123000eU);
    gameplay.GameServerPort()=0x4567000fU;
    gameplay.LocalAddress()=0x45670010U;
    gameplay.DrawHash()=0x45670011U;
    gameplay.DrawFire()=0x45670012U;
    gameplay.DrawSpot()=0x45670013U;
    gameplay.DrawBoard()=0x45670014U;
    gameplay.FireMode()=0x45670015U;
    gameplay.Server()=true;gameplay.Boss()=false;
    auto mana=gameplay.ManaRanges(); // 같은4float 저장소에 구별 가능한 입력 비트를 쓴다.
    for (std::size_t index=0;index<mana.size();++index) mana[index]=std::bit_cast<float>(0x3f800101U+static_cast<std::uint32_t>(index)); // 관측 결과를 대입하지 않는 명시 입력이다.
    auto& options=*gameplay.BattleOptionsOwner(); // 원래87BYTE 옵션 배열이다.
    for (std::size_t index=0;index<options.size();++index) options[index]=static_cast<std::uint8_t>(index*7U); // 서로 다른 현재 원소를 만든다.
    auto& deadlines=gameplay.PriestTakenDeadlines(); // 같은9double 기한 배열이다.
    for (std::size_t index=0;index<deadlines.size();++index) deadlines[index]=std::bit_cast<double>(0x3ff0000000000001ULL+index); // 반올림되지 않은 인접 비트를 입력한다.
    std::cout<<netstorm::observation::DumpObservedGameplay(gameplay);
}
