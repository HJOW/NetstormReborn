// 11.01 최종 캠페인 엔딩 모듈의 제외 문맥·확인 조건·새 누름·전체 화면 맞춤·수명을 검사한다(cpppj netstorm_final_ending_tests 대응, 게임/창 없음).
// (2026-12-18 WB04-E2797)
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { FinalCampaignEnding, FINAL_ENDING_IMAGE } from '../www/core/final-campaign-ending.js';
import { decodeBackgroundGif } from '../www/assets/gif.js';

// 공식 최종 미션의 정상 문맥이다.
const context = Object.freeze({ mission: 'FinalConfrontation', campaign: true, demo: false, testBattle: false, editor: false, lan: false });
// 2×2 색 번호의 확인용 그림이다.
const image = () => ({ width: 2, height: 2, indices: Uint8Array.of(1, 2, 3, 4) });

test('최종 엔딩: 공식 최종 미션의 성공 안내만 무장하고 제외 문맥과 다른 구역은 해제한다', () => {
    const ending = new FinalCampaignEnding();
    // 각 제외 문맥은 같은 성공 안내라도 무장하지 않는다.
    for (const changed of [{ mission: 'thewarbegins' }, { mission: 'Skirmish' }, { campaign: false }, { demo: true }, { testBattle: true }, { editor: true }, { lan: true }]) {
        ending.arm({ ...context, ...changed }, 'BadTeamDead'); assert.equal(ending.armed, false, JSON.stringify(changed));
    }
    ending.arm(context, 'badteamdead'); assert.equal(ending.armed, true, '대소문자를 무시한다');
    // 성공 안내 뒤의 실패 구역 안내는 무장을 해제한다.
    ending.arm(context, 'Failed'); assert.equal(ending.armed, false);
    assert.equal(ending.confirm(1, image), false);
});

test('최종 엔딩: 인자 1 의 확인만 한 번 소비하고 그림 실패는 무장을 보존한다', () => {
    const ending = new FinalCampaignEnding();
    assert.equal(ending.confirm(1, () => assert.fail('무장 전에는 그림을 읽지 않는다')), false);
    ending.arm(context, 'BadTeamDead');
    assert.equal(ending.confirm(0, () => assert.fail('ABORT 확인 창 요청(0)은 소비하지 않는다')), false);
    assert.throws(() => ending.confirm(1, () => { throw new Error('파일 없음'); }), /파일 없음/u);
    assert.throws(() => ending.confirm(1, () => ({ width: 2, height: 2, indices: new Uint8Array(3) })), /크기 오류/u);
    assert.equal(ending.armed, true); assert.equal(ending.active, false);
    assert.equal(ending.confirm(1, image), true); assert.equal(ending.active, true); assert.equal(ending.shown, true); assert.equal(ending.armed, false);
    // 같은 미션에서는 다시 무장하거나 다시 부르지 않는다.
    ending.arm(context, 'BadTeamDead'); assert.equal(ending.armed, false); assert.equal(ending.confirm(1, image), false);
});

test('최종 엔딩: 확인 때 눌려 있던 입력의 반복/뗌은 소비하고 새 누름만 끝낸다', () => {
    const ending = new FinalCampaignEnding();
    ending.arm(context, 'BadTeamDead');
    assert.equal(ending.input('enter', true), false, '비활성 상태는 눌림만 추적한다'); assert.equal(ending.confirm(1, image), true);
    assert.equal(ending.input('enter', true), false, '눌려 있던 Enter 의 반복'); assert.equal(ending.input('enter', false), false, '뗌'); assert.equal(ending.active, true);
    assert.equal(ending.input('escape', true, true), false, 'Alt/Ctrl 조합'); assert.equal(ending.input('escape', false), false);
    assert.equal(ending.input('KeyA', true), false, '종료 입력이 아니다');
    assert.equal(ending.input('enter', true), true); assert.equal(ending.active, false); assert.equal(ending.shown, true);
    // 왼쪽·오른쪽·Esc·Space 도 새 누름으로 끝낸다.
    for (const key of ['left', 'right', 'escape', 'space']) {
        const next = new FinalCampaignEnding(); next.arm(context, 'BadTeamDead'); next.confirm(1, image);
        assert.equal(next.input(key, true), true, key);
    }
    // 포커스를 잃어 뗌이 없었어도 다시 누르면 새 누름이다.
    const lost = new FinalCampaignEnding(); lost.input('space', true); lost.arm(context, 'BadTeamDead'); lost.confirm(1, image); lost.releaseAll();
    assert.equal(lost.input('space', true), true);
});

test('최종 엔딩: 4:3·16:10·16:9 화면 전체를 최근접으로 채우고 reset 이 그림과 잠금을 반납한다', () => {
    const ending = new FinalCampaignEnding(); ending.arm(context, 'BadTeamDead'); ending.confirm(1, image);
    // 각 화면비의 네 모서리는 원본의 같은 모서리를 가리킨다.
    for (const [width, height] of [[8, 6], [16, 10], [16, 9]]) {
        const target = ending.fit(width, height, new Uint8Array(width * height));
        assert.deepEqual([target[0], target[width - 1], target[(height - 1) * width], target[height * width - 1]], [1, 2, 3, 4], `${width}x${height}`);
    }
    assert.throws(() => ending.fit(8, 6, new Uint8Array(47)), /표시 수명\/화면 크기/u);
    ending.reset(); assert.deepEqual([ending.armed, ending.active, ending.shown], [false, false, false]);
    assert.throws(() => ending.fit(8, 6, new Uint8Array(48)), /표시 수명/u);
});

test('최종 엔딩 그림: 공개 자산의 원본 victory.gif 가 640×480 첫 프레임이다', () => {
    const victory = decodeBackgroundGif(new Uint8Array(fs.readFileSync(new URL(`../www/data/${FINAL_ENDING_IMAGE}`, import.meta.url))));
    assert.deepEqual([victory.width, victory.height, victory.indices.length], [640, 480, 307200]);
});
