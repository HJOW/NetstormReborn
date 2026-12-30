// o/Burning 프레임의 캡처 경계를 실제 client ShapeToBuffer 몸체에 연결한다.
#pragma once
#include "client/RawShapeToBuffer.h"
#include "o/RawBurningFrame.h"

// 게임 클라이언트(화면·입력·세션·메뉴)의 네임스페이스다. 이 파일에는 MakeBurningFrameCapture 함수가 있다.
namespace netstorm::client {
// 같은 SID 풀의 실제 캡처만 설치하고 호출자가 준 nonzero 소리 소비자는 유지한다.
o::BurningFrameHooks MakeBurningFrameCapture(const RawShapeToBuffer& capture,const o::SidPool& pool,o::BurningFrameHooks hooks={});
}
