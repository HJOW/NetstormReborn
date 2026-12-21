// 실제 Client 소유 생산 Deck 블록(Player+68의 352바이트)을 읽기 전용 원문으로 기록한다.
#pragma once
#include <memory>
#include <string>
namespace netstorm::client { class Client; }
namespace netstorm::observation {
std::string DumpObservedProductionDeck(const client::Client& client); // 현재 모든 살아 있는 Deck 블록의 토큰과 352바이트를 토큰 순서로, 이어서 같은 Client의 Subscriber·Fort 이름·배지 장부를 기록한다(판 2, 2026-12-22 EL-9-05).
}
