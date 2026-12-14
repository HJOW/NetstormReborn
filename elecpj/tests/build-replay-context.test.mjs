// 실제 C++ 고정 시각 관측의 펌프·원점·정지 성분을 메인 프레임 수와 혼동하지 않는지 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { fixedFrameBudget } from '../tools/build-replay-context.mjs';

test('E2296의 재생 전 게임시각 차이는 별도 펌프366회·원점·브리핑 정지로 구분된다', () => {
    const value = fixedFrameBudget({ advances: 546, starts: 180, wall: 13.6, game: 10.85 });
    assert.ok(Math.abs(value.main - 4.5) < 1e-10); assert.ok(Math.abs(value.pumps - 9.15) < 1e-10);
    assert.ok(Math.abs(value.origin - 0.05) < 1e-10); assert.ok(Math.abs(value.paused - 2.75) < 1e-10);
    assert.ok(Math.abs(value.gameOffset - 6.35) < 1e-10);
    const later = fixedFrameBudget({ advances: 1316, starts: 950, wall: 32.85, game: 30.1 });
    assert.ok(Math.abs(later.gameOffset - value.gameOffset) < 1e-10);
    assert.throws(() => fixedFrameBudget({ advances: 1, starts: 2, wall: 1, game: 1 }), /계수/);
});
