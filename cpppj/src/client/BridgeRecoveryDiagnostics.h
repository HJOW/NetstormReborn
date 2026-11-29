// 명시한 SID의 Native 관측 사본만 MCP에 공개하며 게임 입력/상태는 변경하지 않는다.
#pragma once
#include "platform/Json.h"

namespace netstorm::client { // 게임 스레드의 고정 관측 버퍼와 JSON 경계다.
bool SetBridgeRecoveryWatch(const platform::Json& sid); // 정수0..65535만 허용하며0은 끄기다. 잘못된 입력은 기존 관측을 유지한다.
platform::Json BridgeRecoveryDiagnostics(); // 메모리 사본만 변환하며 Native 객체/시계/VM은 조회하지 않는다.
} // namespace netstorm::client
