// 장기 후단 검사에 실제 발급 핸들을 넣어 선택 함수 실행 중 보유와 복귀 뒤 반납을 관측한다.
import assert from 'node:assert/strict';
import { createRuntimePin } from '../../webpj/www/core/runtime-pin.js';

// 기존 pin의 빈 값/누락 계약은 유지하며 일반 owner 반환만 실제 발급 핸들로 감싼다.
export function observeRuntimePins(runtime) {
    // 호출별 발급·반납 수와 중첩 깊이를 추적한다. 제품 상태에는 쓰지 않는다.
    let active = 0, issued = 0, returned = 0;
    const pin = runtime.pin;
    if (typeof pin === 'function') runtime.pin = () => {
        const owner = pin();
        if (!owner) return owner;
        active++; issued++;
        return createRuntimePin(owner, () => { active--; returned++; });
    };
    // 선택된 후단은 실제 보유 범위에서만 실행돼야 한다. 누락 함수는 새로 만들지 않는다.
    for (const name of Object.keys(runtime)) {
        if (name === 'pin' || typeof runtime[name] !== 'function') continue;
        const call = runtime[name];
        runtime[name] = (...args) => { assert.ok(active > 0, name + '의 실제 pin 보유'); return call(...args); };
    }
    return {
        // 정상 반환과 예외 반환 모두 발급 수와 반납 수가 같아야 한다.
        assertReleased() { assert.equal(active, 0, '장기 후단의 Runtime pin 반납'); assert.equal(returned, issued); },
    };
}
