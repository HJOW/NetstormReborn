// 게임을 실행하지 않고 제단의 비활성 HP와 실제 완성 관문의 차이를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { completedReplayDais } from '../tools/build-replay-completion.mjs';

// 실제 E2294 관측의 최종 형태를 본뜬 독립 관문 입력이다. 실제 실행 증거로 사용하지 않는다.
const object = { sid: 15186, type: 165, vtable: 0x00507950, state: 0, flags: 132, hp: 1500, maximum: 0, hasHitPoints: false };

test('기록 제단은 비활성 HP0 조회와 관계없이 실제 등록·최종 상태를 요구한다', () => {
    const current = { builderBusy: false, registered: [15186, 15186, 15186, 15186], objects: [object] };
    assert.equal(completedReplayDais(new Set(), current), object);
    assert.equal(completedReplayDais(new Set([15186]), current), null);
    assert.equal(completedReplayDais(new Set(), { ...current, registered: [] }), null);
    // 반납/삭제·미완성·낙하·다른 클래스는 단순 객체 존재를 완성으로 오인하지 않는다.
    for (const invalid of [{ state: 1 }, { state: 2 }, { flags: 129 }, { flags: 136 }, { vtable: 0x50cfe0 }, { type: 164 }]) {
        assert.equal(completedReplayDais(new Set(), { ...current, objects: [{ ...object, ...invalid }] }), null);
    }
});
