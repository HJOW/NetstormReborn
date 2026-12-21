// 실제 Client 소유 생산 Deck 블록(Player+68의 352바이트)을 읽기 전용 원문으로 기록한다.
#pragma once
#include <memory>
#include <string>
namespace netstorm::client { class ClientPlayerRecords; }
namespace netstorm::observation {
std::string DumpObservedProductionDeck(const std::shared_ptr<client::ClientPlayerRecords>& records); // 현재 모든 살아 있는 Deck 블록의 토큰과 352바이트를 토큰 순서로 기록한다.
}
