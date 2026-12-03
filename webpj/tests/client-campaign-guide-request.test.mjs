// 실제 Guide/Script/요청 큐의 소유권을 검사한다. Client 외곽은 명시 계약이며 World/플레이 검증으로 세지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { readData } from './helpers.mjs';
import { ARCHIVE_PATH, GameData, SETUP_PATH } from '../www/assets/game-data.js';
import { ClientCampaignGuide } from '../www/core/client-campaign-guide.js';
import { captureMissionFortZone } from '../www/core/mission-fort-request.js';
import { makeLocalMissionZone } from '../www/core/local-mission-transport.js';

// 대본/기본 설정의 보호 파일은 한 번 읽고 Guide마다 독립 Config를 만든다.
const files = new Map([[ARCHIVE_PATH, readData(ARCHIVE_PATH)], [SETUP_PATH, readData(SETUP_PATH)]]);
// 생성/반납의 Client 경계만 제공한다. 새 요청 소유자·큐·Script는 실제 제품 객체다.
function scene() {
    const data = GameData.build({ files, language: 'english' }), records = new Uint8Array(1620), authority = {}; // 아홉 Player brain은 초기 NULL이다.
    data.configuration.assign('DataDir="d"\ncurrentLanguage="english"\nmissionSpec="{DataDir}\\{local.1}.{currentLanguage}"\nfortSpec="{DataDir}\\{local.1}.fort"\n[END]\n');
    const game = { authority: () => authority, borrowed: () => false, denySalvage: 0, denyAscend: 0 }, storage = { authority, links: { mission: false } }; // World를 빌리지 않는 반납 경계다.
    return new ClientCampaignGuide(data, game, { records: () => records }, storage);
}
// 작성 callback의 입력만 선택한다. Zone의 실제 예약/소유 복제와 Guide의 게시/지연 큐를 그대로 사용한다.
function prepare(request) { request.fort = 'Chosen'; request.next[0] = 7; request.sequence = 19; captureMissionFortZone(request, makeLocalMissionZone()); }

test('현재 Guide는 준비한 요청만 소유/예약하고 미소비 이미지와 지연 중복을 거부한다', () => {
    const guide = scene(); let calls = 0; // 선택되지 않은 writer 호출 수를 관측한다.
    try {
        assert.throws(() => guide.queueFortRequest(() => calls++), /수명 계약/u); assert.equal(calls, 0);
        guide.begin('TheWarBegins'); const first = guide.queueFortRequest((request) => { calls++; prepare(request); }); // 실제 Script/Runtime을 생성한 뒤 처음 소유한다.
        assert.equal(guide.fortRequest(), first); assert.equal(first.zone.length, 86); assert.equal(first.consumed, false); assert.equal(first.next[0], 7); assert.equal(first.sequence, 19);
        assert.throws(() => guide.queueFortRequest(() => calls++), /수명 계약/u); assert.equal(calls, 1);
        assert.deepEqual(guide.pending().take(), { command: 'LoadMissionFort', argument: 'Chosen' });
        assert.throws(() => guide.queueFortRequest(() => calls++), /수명 계약/u); assert.equal(calls, 1);
        first.consumed = true; const zone = first.zone.slice(), second = guide.queueFortRequest(prepare); // Session 소비 표식만 외곽 경계에서 선택한다.
        assert.notEqual(first, second); assert.equal(guide.fortRequest(), second); assert.deepEqual(first.zone, zone); assert.notEqual(first.zone, second.zone);
        guide.close(); assert.equal(guide.fortRequest(), null); assert.equal(guide.pending().pending(), false);
    } finally { guide.dispose(); }
});

test('현재 Guide 작성 실패는 이전 소비된 요청과 실제 외부 접두를 보존하고 새 큐를 만들지 않는다', () => {
    const guide = scene(), prefix = []; // 작성기가 중단하기 전 효과만 보존한다.
    try {
        guide.begin('TheWarBegins'); const first = guide.queueFortRequest(prepare); guide.pending().take(); first.consumed = true;
        assert.throws(() => guide.queueFortRequest((request) => { prefix.push(request); captureMissionFortZone(request, makeLocalMissionZone()); throw new Error('prepare-stop'); }), /prepare-stop/u);
        assert.equal(prefix.length, 1); assert.notEqual(prefix[0], first); assert.equal(prefix[0].zone.length, 86); assert.equal(guide.fortRequest(), first); assert.equal(guide.pending().pending(), false);
        assert.throws(() => guide.queueFortRequest(null), /작성 장치/u); assert.equal(guide.fortRequest(), first);
        guide.queueFortRequest(prepare); assert.equal(guide.pending().pending(), true);
    } finally { guide.dispose(); }
});

test('현재 Guide의 다른 지연 명령과 반납 뒤 호출은 요청 작성 전에 거부된다', () => {
    const guide = scene(); let calls = 0; // 요청 작성을 앞당기지 않는 관문이다.
    guide.begin('TheWarBegins'); guide.pending().post({ command: 'Tell', argument: 'Other' });
    assert.throws(() => guide.queueFortRequest(() => calls++), /수명 계약/u); assert.equal(calls, 0); assert.deepEqual(guide.pending().take(), { command: 'Tell', argument: 'Other' });
    guide.dispose(); assert.throws(() => guide.queueFortRequest(() => calls++), /반납한/u); assert.equal(calls, 0);
});
