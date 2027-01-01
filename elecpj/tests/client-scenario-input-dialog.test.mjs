// 실제 Client 문자 저장소/슬라이더/돌 버튼/팔레트로 Scenario 입력·거부·확정·반납을 검사한다.
import assert from 'node:assert/strict';
import test from 'node:test';
import { ClientFortNameDialog } from '../../webpj/www/editor/client-fort-name-dialog.js';
import { netstormEditorClientScene } from './netstorm-editor-client-support.mjs';
import { ClientGumpBackground } from '../../webpj/www/ui/client-gump-background.js';
import { ClientGumpDecoration, createClientDecorationState } from '../../webpj/www/ui/client-gump-decoration.js';
import { ClientTextGump } from '../../webpj/www/ui/client-text-gump.js';
import { displayTextCodec } from '../../webpj/www/assets/display-text.js';
import { InputCode } from '../../webpj/www/core/input-queue.js';
import { GumpDrawState, GumpPixelTarget, setGumpDrawClip } from '../../webpj/www/render/gump-draw.js';

// 현재 앱이 만든 동일 Root/글꼴/자산에 실제 UI 장치와 관측 콜백만 제공한다.
function scene(t) {
    const native = netstormEditorClientScene(t), { app } = native, root = app._clientGump, game = app._gameAssets, screen = app._clientPaletteScreen, trace = [];
    const base = () => 0, background = new ClientGumpBackground(root, game, () => 35, () => screen.shadeMaps(), () => screen.colors(), base), backgroundType = game.find('fortGump').block + 70;
    const decoration = new ClientGumpDecoration(root, game, background, createClientDecorationState(backgroundType), base, (rect) => app._clientRenderer.invalidate(rect, 0)), text = new ClientTextGump(root, app._resources.fonts, base);
    let accepted = false, clipboard = ''; // 실제 UI 경계에 해당하는 외부 수락 여부/클립보드 문자열이다.
    const dialog = new ClientFortNameDialog(root, game, app._resources.fonts, screen, { text, decoration, background, backgroundType, scenario: true }, {
        now: () => app._gameClock.wallSeconds(), poll: (code) => app._clientInputPoll.poll(code), sound: () => {}, baseHandle: base, translate: (value) => value, changed: () => {},
        accept: (bytes) => { trace.push(['accept', bytes]); return accepted; }, cancel: () => trace.push(['cancel']),
        clipboardRead: (output) => { output.fill(0); output.set(Uint8Array.from(clipboard, (letter) => letter.charCodeAt(0)).subarray(0, output.length - 1)); }, clipboardWrite: (bytes) => { clipboard = String.fromCharCode(...bytes); },
    });
    return { ...native, root, trace, dialog, allow: () => { accepted = true; }, clipboard: (value) => { clipboard = value; } };
}
// 같은 실제 마우스 누름/뗌을 돌 버튼의 현재 bounds에 전달한다.
function click(s, token) { const box = s.root.collection().bounds(token), x = (box.left + box.right) >> 1, y = (box.top + box.bottom) >> 1; s.root.input().route(InputCode.leftButton, x, y); s.root.input().route((InputCode.leftButton | InputCode.release) >>> 0, x, y); }
// 실제 가상 Draw로 출력하여 입력/배경/버튼의 현재 표면 장치가 연결됐는지 확인한다.
function draw(s) {
    const width = 1280, height = 720, pixels = new Uint8Array(width * height).fill(90), state = new GumpDrawState(), target = new GumpPixelTarget(pixels, width, height, state); setGumpDrawClip(state, { left: 0, top: 0, right: width, bottom: height });
    const visible = (token) => { for (let current = token; current; current = s.root.node(current).parent) if (!(s.root.node(current).flags & 1) || (s.root.node(current).flags & 0x10000)) return false; return true; }; // 숨긴 Slider의 자식은 제출하지 않는다.
    const tokens = s.root.createState().entries.filter((token) => token && visible(token)).sort((a, b) => s.root.node(b).depth - s.root.node(a).depth);
    for (const token of tokens) s.root.draw(token, state, target); // 같은 실제8비트 Client 출력기를 사용한다.
    return pixels;
}

test('Scenario 실제 한 줄 입력은256BYTE를 넘겨도 원문 전체를 전달하고 거부 뒤 재시도한다', (t) => {
    const s = scene(t), baseline = s.root.createState().entries.filter(Boolean).length, initial = 'X'.repeat(300);
    try {
        const token = s.dialog.openScenario({ title: 'myTech', initial, maximum: 512, multiline: false }), node = s.root.node(token);
        assert.equal(s.root.lifetimeState().currentDialog, token); assert.equal(s.root.node(node.entry).maxLength, 512); assert.equal(s.dialog.text(), initial);
        const pixels = draw(s), bounds = s.root.collection().bounds(token); assert.ok(pixels.some((value) => value !== 90));
        for (let y = 0; y < 720; y++) for (let x = 0; x < bounds.left - 1; x++) assert.equal(pixels[y * 1280 + x], 90, '입력창 왼쪽으로 트랙이 새지 않아야 합니다'); // 실제 Draw의 외부 영역을 검사한다.
        s.root.input().route(13, 0, 0); assert.deepEqual(s.trace.at(-1), ['accept', initial]); assert.equal(s.dialog.current(), token); assert.equal(s.dialog.text(), initial);
        s.allow(); s.root.input().route(13, 0, 0); assert.equal(s.dialog.current(), 0); s.root.lifetime().cleanup(); assert.equal(s.root.node(token), null);
    } finally { s.dialog.close(); }
    assert.equal(s.root.createState().entries.filter(Boolean).length, baseline); assert.equal(s.root.lifetimeState().currentDialog, 0);
});

test('Scenario 실제 다중 줄 Enter는 개행만 하고 OK·Cancel은 같은 버튼/클립보드를 사용한다', (t) => {
    const s = scene(t), baseline = s.root.createState().entries.filter(Boolean).length;
    try {
        const token = s.dialog.openScenario({ title: 'Briefing [A.]', initial: 'old', maximum: 1000, multiline: true }), node = s.root.node(token); s.allow();
        s.root.input().route((InputCode.control | 8) >>> 0, 0, 0); // SetText 초기값의 끝 커서는 원문과 같으므로 실제 전체 지우기 키로 먼저 비운다.
        s.root.input().route(65, 0, 0); s.root.input().route(13, 0, 0); s.root.input().route(66, 0, 0); assert.equal(s.dialog.text(), 'A\nB'); assert.equal(s.trace.length, 0); assert.equal(s.dialog.current(), token);
        click(s, node.ok); assert.deepEqual(s.trace.at(-1), ['accept', 'A\nB']); assert.equal(s.dialog.current(), 0); s.root.lifetime().cleanup();
        const second = s.dialog.openScenario({ title: 'ai2Name', initial: '', maximum: 30, multiline: false }), next = s.root.node(second), encoded = String.fromCharCode(...displayTextCodec.encode('한글 clipboard'));
        s.clipboard(encoded); s.root.input().route((InputCode.shift | 0x2d0000) >>> 0, 0, 0); assert.equal(s.dialog.text(), encoded); click(s, next.cancel); assert.deepEqual(s.trace.at(-1), ['cancel']); assert.equal(s.dialog.current(), 0);
    } finally { s.dialog.close(); }
    assert.equal(s.root.createState().entries.filter(Boolean).length, baseline);
});

test('Scenario 실제 부분 생성/초기 표시 실패는 모달·문자·슬라이더를 모두 반납한다', (t) => {
    const s = scene(t), baseline = s.root.createState().entries.filter(Boolean).length;
    assert.throws(() => s.dialog.openScenario({ title: 'title', initial: '😀', maximum: 240, multiline: false }), /BMP/u); assert.equal(s.dialog.current(), 0); assert.equal(s.root.lifetimeState().currentDialog, 0); assert.equal(s.root.createState().entries.filter(Boolean).length, baseline);
    assert.throws(() => s.dialog.openScenario({ title: 'title', initial: '', maximum: 1, multiline: false }), /상한/u); assert.equal(s.root.createState().entries.filter(Boolean).length, baseline); s.dialog.close();
});
