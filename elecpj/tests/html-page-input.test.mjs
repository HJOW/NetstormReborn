// 서버 페이지 $Input 입력 모달의 대기·확정·반납 순서를 확인한다. 사용: node --test elecpj/tests/html-page-input.test.mjs (2026-12-25 E3019)
import test from 'node:test';
import assert from 'node:assert/strict';
import { HtmlPageInput } from '../src/editor/html-page-input.js';
import { extractDirectives } from '../../webpj/www/ui/html-text.js';

// 입력 큐와 모달만 흉내 내는 앱이다. dialogs에 연 모달을 순서대로 남긴다.
function makeApp() {
    const queue = [], log = [], dialogs = [], routed = [];
    const app = { _campaignWorld: {}, _clientNativeInputEnabled: false, _canvas: null, _layout: { visible: true }, _openTell: section => log.push('tell:' + section),
        _clientInputQueue: { peek: () => queue[0] ?? null, pop: () => queue.shift() }, _clientGump: { input: () => ({ route: code => routed.push(code) }) } };
    // 열린 모달 하나다. finish가 원문 확정처럼 Tell 뒤 창을 닫는다.
    const create = (_app, tell) => { const dialog = { token: 0, closed: false, openHtml(...args) { this.args = args; this.token = 7; return 7; }, current() { return this.token; }, close() { this.closed = true; this.token = 0; }, finish(section) { if (section) tell(section); this.token = 0; } }; dialogs.push(dialog); return dialog; };
    return { app, queue, log, dialogs, routed, input: new HtmlPageInput(app, create) };
}

test('$Input 지시문은 안내·형식·후속 섹션을 훅에 넘기고 훅이 없으면 미지원으로 남는다', () => {
    const rows = []; const page = extractDirectives('$Input=Enter Your Guild Name,1,REGGUILD1\n', { input: (...args) => rows.push(args) });
    assert.deepEqual(rows, [['Enter Your Guild Name', '1', 'REGGUILD1\n']]); assert.equal(page.text, '');
    const unsupported = []; extractDirectives('$Input=A,1,B\n', { onUnsupported: what => unsupported.push(what) }); assert.deepEqual(unsupported, ['지시문 input']);
});

test('다음 프레임에 열고, 확정하면 모달을 반납한 뒤 후속 섹션을 연다', () => {
    const { app, queue, log, dialogs, routed, input } = makeApp(); assert.equal(input.frame(), false);
    input.queue(' Guild name ', '1', 'REGGUILD1\n'); assert.equal(input.current(), 0); assert.equal(input.frame(), true); assert.equal(input.current(), 7);
    assert.deepEqual(dialogs[0].args, [1, 'Guild name', 'REGGUILD1']); assert.equal(app._clientNativeInputEnabled, true);
    queue.push({ code: 5 }, { code: 6 }); assert.equal(input.frame(), true); assert.deepEqual(routed, [5, 6]);
    dialogs[0].finish('REGGUILD1(Storm)'); assert.deepEqual(log, []); assert.equal(input.frame(), true);
    assert.deepEqual(log, ['tell:REGGUILD1(Storm)']); assert.equal(dialogs[0].closed, true); assert.equal(app._clientNativeInputEnabled, false); assert.equal(input.frame(), false);
});

test('취소는 후속 섹션을 열지 않고 World가 바뀌면 입력을 버린다', () => {
    const { app, log, dialogs, input } = makeApp(); input.queue('A', '0', 'B'); input.frame(); assert.equal(dialogs[0].args[0], 0); dialogs[0].finish(null); input.frame(); assert.deepEqual(log, []);
    input.queue('A', '1', 'B'); input.frame(); app._campaignWorld = {}; assert.equal(input.frame(), false); assert.equal(dialogs[1].closed, true); assert.equal(app._clientNativeInputEnabled, false);
    input.queue('A', '1', 'B'); app._campaignWorld = null; assert.equal(input.frame(), false); assert.equal(dialogs.length, 2);
});
