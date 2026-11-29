// Client 장부의 고정 메모리만 JSON으로 복사하는 읽기 전용 보고다.
#pragma once
#include "platform/Json.h"

namespace netstorm::o { class PacketExecutionLedger; } // 보고를 위해 ledger를 생성하거나 실행하지 않는다.
namespace netstorm::client { // MCP의 정상 전체 보고에서만 직렬화한다.
platform::Json PacketExecutionDiagnostics(const o::PacketExecutionLedger& ledger); // 호출은 게임/큐/시계/VM을 관측하지 않는다.
} // namespace netstorm::client
