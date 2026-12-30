// 개발자 목록이 사용할 선택적 Help 스트림을 독립 PE 관측과 실제 창에서 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { renderHelpTopic } from '../www/ui/help-topic.js';
import { buildQuickHelpInfoHtml } from '../www/ui/quick-help-info.js';
import { createHelpWindow } from '../www/ui/help-window.js';
import { GameData } from '../www/assets/game-data.js';
import { buildMenuResources } from '../www/assets/menu-assets.js';
import { DATA_ROOT, readDataMap } from './helpers.mjs';

// 독립 원본이 관측한 Rain TYPE의 현재 입력이며 기대 스트림은 fixture에서만 읽는다.
const identity = value => value;
// Rain 타입의 입력 정보로 빠른 도움말 HTML을 만든다.
const info = () => buildQuickHelpInfoHtml({
    type: () => ({ theme: 1, flags1: 0x10, flags2: 0, classification: 'Class Label', mana: '', range: 23.75, damage: 3.25, cost: 17.75 }),
    description: () => 'Unit Label', hitPoints: () => 101, translate: identity, substitute: identity, config: identity,
});
// CPP 목록 통합 검사와 같은 세 원본 행을 바이트 변환만 하여 읽는다.
const rows = fs.readFileSync(new URL('../../cpppj/tests/fixtures/quick-help-list-html-x86.tsv', import.meta.url), 'utf8').split(/\r?\n/u).filter(line => line && !line.startsWith('#')).map(line => line.split('\t'));
assert.equal(rows.length, 3);

for (const [index, row] of rows.entries()) { // 평문/동적 정보/CRLF와 링크의 기대 바이트를 각각 독립 대조한다.
    test(`Help HTML 스트림: 원본 관측 ${index}의 출력 순서와 원시 바이트`, () => {
        const helpText = Buffer.from(row[0], 'hex').toString('latin1'), writes = [];
        const options = { helpText, topic: 'AlphaType', substitute: identity, info };
        const result = renderHelpTopic({ ...options, stream: value => writes.push(value) });
        assert.equal(Buffer.from(writes.join(''), 'latin1').toString('hex'), row[1] + '0a'); // 실제 Help 파일 로더가 추가한 마지막 LF도 기록한다.
        assert.equal(result.styleText, renderHelpTopic(options).styleText);
        assert.ok(writes.some(value => value.length === 1));
        if (index === 1) assert.equal(writes.filter(value => value.startsWith('<h2>')).length, 1);
    });
}

test('Help HTML 스트림: 첫 NUL을 넘지 않고 표시/치환 전 원문을 기록한다', () => {
    const writes = [];
    const result = renderHelpTopic({ helpText: '<a name="unit">A\r\n{key}\0SECRET</a>', topic: 'unit', substitute: value => value.replace('{key}', 'VALUE'), stream: value => writes.push(value) });
    assert.equal(writes.join(''), 'A\r\n{key}'); assert.ok(result.styleText.includes('VALUE')); assert.ok(!writes.join('').includes('SECRET'));
});

test('Help HTML 스트림: 실제 쓰기 실패를 숨기거나 뒤의 출력을 계속하지 않는다', () => {
    let calls = 0, prefix = '';
    assert.throws(() => renderHelpTopic({ helpText: '<a name="unit">First<b>Bold</b></a>', topic: 'unit', substitute: identity,
        stream: value => { calls += 1; if (calls === 4) throw new Error('실제 writer 실패'); prefix += value; } }), /실제 writer 실패/u);
    assert.equal(calls, 4); assert.equal(prefix, 'Fir');
    assert.throws(() => renderHelpTopic({ helpText: '', topic: '', substitute: identity, stream: {} }), /실제 스트림/u);
});

test('Help 직접 Show: 같은 실제 창의 기록/링크를 보존하며 선택적 스트림만 반납한다', () => {
    const manifest = JSON.parse(fs.readFileSync(path.join(DATA_ROOT, 'manifest.json'), 'utf8'));
    const files = readDataMap(manifest.files.filter(entry => entry.bundle === 'menu').map(entry => entry.path));
    const gameData = GameData.build({ files, language: 'english', options: {} }), resources = buildMenuResources(files);
    const window = createHelpWindow({ gameData, resources, topic: 'F1Help', screen: { width: 1024, height: 768 } }).window;
    assert.ok(window); const history = window.history.slice(), writes = [];
    window.outputStream = value => writes.push(value); window.show('sunArcherType');
    assert.deepEqual(window.history, history); assert.ok(writes.join('').includes('Sun Disc Thrower')); assert.equal(window.topic, 'sunArcherType');
    window.outputStream = null; const length = writes.length; window.open('F1Help'); assert.equal(writes.length, length);
    assert.equal(window.closed, false); window.closeWindow(); assert.equal(window.closed, true);
});
