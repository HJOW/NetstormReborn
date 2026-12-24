// 10.78의 희생 사망 안내와 noIsland 랭크 상승 부모를 실제 장치에 연결한다.
#pragma once
#include "o/RawDaisRegular.h"
#include <functional>
#include <span>
#include <string>

namespace netstorm::o { // 기존 Dais의 계산·수신을 대신하지 않는 희생 후반 경계다.
std::string DaisSacrificeTell(const DaisChat& notice,std::span<const std::uint8_t> players); // 원문256BYTE 서식에 현재 Player 이름·색·상태를 넣는다. 반환은 원문 표시 바이트다.
struct LocalRankAdvanceHooks { // 0044fa00의 각 효과 위치에서 현재 실제 데이터를 읽는다.
    std::function<std::span<std::uint8_t>()> core; //0048f0d0의 현재 writable Core이며 rank BYTE는+4다.
    std::function<std::int32_t()> maximumRank; //004c6c20의 현재 icon B/C 개수 곱-1이다.
    std::function<void()> refreshRank,clearTechnology; //0042f540의 Chat 갱신과 flags14 내용물 삭제다.
    std::function<void(std::uint32_t)> ensureBaseTechnology,ensureThemeTechnology; // 세 기본 TYPE와 subscriber%3 테마 TYPE의004923a0이다.
    std::function<std::uint32_t()> subscriber; //00540c74의 현재 subscriber DWORD다.
    std::function<void(std::string_view)> tell; //004cf960의 NewRank(rank+1) 안내다.
    std::function<void()> snapshot,saveReconnect; //004bfac0 뒤004b54e0의 기존 실제 저장이다.
};
void AdvanceLocalRank(OriginalEdition edition,std::uint32_t argument,const LocalRankAdvanceHooks& hooks); // 비영 인수는 rank/prefix만, 인수0은 기술 재구성·안내·저장까지 원문 순서로 실행한다.
}
