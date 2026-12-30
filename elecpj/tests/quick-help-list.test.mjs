// 같은 실제 Help 창/파서/파일을 원본 목록 HTML3행 및 일반 입력128행과 대조한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { createRequire } from 'node:module';
import { createQuickHelpList } from '../src/platform/quick-help-list.js';
import { createHelpListWriter } from '../src/platform/help-list-file.js';
import { pieceListInput, pieceListBody } from '../src/platform/piece-list-command.js';
import { createEditorExtensions } from '../src/platform/editor-runtime.js';
import { InputQueue } from '../../webpj/www/core/input-queue.js';
import { HelpWindow } from '../../webpj/www/ui/help-window.js';
import { buildQuickHelpInfoHtml } from '../../webpj/www/ui/quick-help-info.js';
import { prepareDialogContent } from '../../webpj/www/ui/html-text.js';
import { buildMenuResources } from '../../webpj/www/assets/menu-assets.js';
import { DATA_ROOT, readDataMap } from '../../webpj/tests/helpers.mjs';

// 실제 주 메뉴 자원은 공유하고 파일/Help 수명은 사례마다 독립시킨다.
const { HelpListFile, HELP_LIST_NAME } = createRequire(import.meta.url)('../main/help-list-file.js');
const manifest = JSON.parse(fs.readFileSync(path.join(DATA_ROOT, 'manifest.json'), 'utf8'));
const files = readDataMap(manifest.files.filter(entry => entry.bundle === 'menu').map(entry => entry.path)), resources = buildMenuResources(files);
// 번역, 치환, 설정 조회 자리에 넘기는 입력을 그대로 돌려주는 함수이다.
const identity = value => value;
// 고정한 타입·설명·HP 값으로 빠른 도움말 정보 HTML을 만든다.
const info = () => buildQuickHelpInfoHtml({ type: () => ({ theme: 1, flags1: 0x10, flags2: 0, classification: 'Class Label', mana: '', range: 23.75, damage: 3.25, cost: 17.75 }),
    description: () => 'Unit Label', hitPoints: () => 101, translate: identity, substitute: identity, config: identity });

// 같은 지역 writer와 원래 Help의 직접 Show만 연결하며 파일 기대값은 계산하지 않는다.
function scene(t, source, names = ['Unused', 'Alpha\0ignored']) {
    const parent = fs.realpathSync(os.tmpdir()), root = fs.mkdtempSync(path.join(parent, 'netstorm-help-parent-')), disk = new HelpListFile(root);
    t.after(() => { disk.dispose(); const actual = fs.realpathSync(root); assert.equal(path.dirname(actual), parent); assert.ok(path.basename(actual).startsWith('netstorm-help-parent-')); fs.rmSync(actual, { recursive: true, force: true }); });
    const help = new HelpWindow({ resources, helpText: source, substitute: identity, screen: { width: 1024, height: 768 } }); let cleanup = 0, told = 0;
    const context = { construct: () => createHelpListWriter({ pieceList: disk }), typeCount: () => names.length, flags2: type => type === 0 ? 0 : 1, typeName: type => names[type], cleanup: () => { cleanup += 1; }, tell: section => { assert.equal(section, 'pieceDump'); assert.equal(help.closed, true); assert.equal(disk.existingPath(), path.join(root, 'Cache', HELP_LIST_NAME)); told += 1; } };
    const window = { openEmpty: () => { help.open(''); return help; }, attachStream: (current, stream) => { assert.equal(current, help); current.outputStream = stream; }, detachStream: current => { current.outputStream = null; },
        abandonStream: current => { current.outputStream = () => { throw new Error('반납된 지역 스트림'); }; }, show: (current, type, topic) => { assert.equal(type, 1); current.show(topic, info); }, kill: current => current.closeWindow() };
    return { context, window, help, disk, output: path.join(root, 'Cache', HELP_LIST_NAME), counts: () => ({ cleanup, told }) };
}

// 독립 원본 관측의 평문/동적정보/CRLF·링크 바이트를 실제 OS 파일과 비교한다.
const rows = fs.readFileSync(new URL('../../cpppj/tests/fixtures/quick-help-list-html-x86.tsv', import.meta.url), 'utf8').split(/\r?\n/u).filter(line => line && !line.startsWith('#')).map(line => line.split('\t'));
// 원본 관측 행마다 실제 창과 파일로 목록 HTML을 만들어 바이트를 비교하는 시험을 등록한다.
for (const [index, row] of rows.entries()) {
    test(`목록 실제 창/파서/파일: 원본 HTML ${index}의 바이트와 정상 반납`, t => {
        const s = scene(t, Buffer.from(row[0], 'hex').toString('latin1')); assert.equal(createQuickHelpList(s.context, s.window), true);
        assert.deepEqual(fs.readFileSync(s.output), Buffer.concat([Buffer.from('<html>'), Buffer.from(row[1], 'hex'), Buffer.from('\n<p></html>')]));
        assert.deepEqual(s.counts(), { cleanup: 2, told: 1 }); assert.deepEqual(s.help.history, ['']); assert.equal(s.help.outputStream, null);
    });
}

test('목록 실패: 긴 TYPE 이름 앞의 파일 접두/지역 반납과 이미 수행한 Cleanup만 보존한다', t => {
    const s = scene(t, '<a name="AlphaType">A</a>', ['Unused', 'X'.repeat(252)]);
    assert.throws(() => createQuickHelpList(s.context, s.window), /256BYTE/u); assert.equal(fs.readFileSync(s.output, 'utf8'), '<html>');
    assert.deepEqual(s.counts(), { cleanup: 1, told: 0 }); assert.equal(s.help.closed, false); assert.throws(() => s.help.show('AlphaType'), /반납된/u);
    const token = s.disk.open(); s.disk.close(token); // 예외 뒤 실제 FILE이 남지 않아 새 대여가 가능하다.
});

test('목록 부재: Help 열기 실패에는 파일/TYPE 장치를 요구하지 않는다', () => {
    assert.equal(createQuickHelpList({}, { openEmpty: () => null }), false);
});

test('목록 일반 입력: 독립 원본128행의 Guide/Gump·뗌/정지/Console/편집/미션 경계', () => {
    const input = fs.readFileSync(new URL('../../cpppj/tests/fixtures/quick-help-list-input-x86.tsv', import.meta.url), 'utf8').split(/\r?\n/u).filter(line => line && !line.startsWith('#'));
    assert.equal(input.length, 128);
    for (const line of input) { // 각 원문 입력은 다른 모드 값을 추가 관문으로 읽지 않아야 한다.
        const row = line.split('\t'); let trace = '';
        const app = { _clientGuide: { current: () => ({ runtime: { tutorial: { event: () => Number(row[5]) } } }) }, _clientGump: { input: () => ({ route: () => Number(row[6]) }) } };
        const run = pieceListInput(app, { code: Number(row[0]), x: Number(row[1]), y: Number(row[2]) }, () => { trace = 'create'; });
        assert.equal(typeof run, 'function'); run(); assert.equal(trace || '-', row[9]);
    }
});

test('목록 스크립트: 원문 이름/첫NUL을 같은 실제 일반 명령 큐로 보낸다', () => {
    const calls = [], extension = createEditorExtensions({ editorFiles: { root: () => '' }, savedState: { path: () => '' } });
    const app = { _clientInputQueue: { pushCommand: (...args) => calls.push(args) } };
    for (const name of ['CreateHelpList', 'cReAtEhElPlIsT\0ignored']) assert.equal(extension['editor.command'](app, { name }), true); // 임의 파일/TYPE/World를 생성하기 전 큐에만 싣는다.
    assert.deepEqual(calls, [[0x0200009c, 0, 0], [0x0200009c, 0, 0]]);
});

test('목록 메뉴 입력: World 없는 실제 큐 머리를 소비하고 앞의 다른 사건을 추월하지 않는다', () => {
    const extension = createEditorExtensions({ editorFiles: { root: () => '' }, savedState: { path: () => '' } }), queue = new InputQueue(), calls = [];
    const app = { _clientInputQueue: queue, _clientGump: { input: () => ({ route: code => { calls.push(code); return 1; } }) } };
    queue.pushCommand(0x0200009c, 0, 0); assert.equal(extension['input.frame'](app), true); assert.equal(queue.peek(), null); assert.deepEqual(calls, [0x0200009c]);
    queue.pushCommand(0x0200ffff, 0, 0); queue.pushCommand(0x0200009c, 0, 0); assert.equal(extension['input.frame'](app), false); assert.equal(queue.peek().code, 0x0200ffff);
});

test('목록 안내: 여섯 언어의 실제 Tell 본문/고정 열기 명령과 실패 닫기', () => {
    for (const language of ['english', 'korean', 'japanese', 'german', 'french', 'spanish']) { // 오류 원문/임의 OS 경로는 본문에 넣지 않는다.
        const body = pieceListBody(language), content = prepareDialogContent(body, { substitute: identity });
        assert.equal(content.empty, false); assert.ok(body.includes('cmd:OpenPieceList')); assert.ok(body.includes('Cache/NetStormPieceList.html'));
        const failed = prepareDialogContent(pieceListBody(language, true), { substitute: identity }); assert.equal(failed.empty, false); assert.equal(failed.directives.buttons.length, 1);
    }
});
