// 실제 글꼴/팔레트/Gump 문자·돌 버튼·장식으로 이름 창 입력/출력/확정/반납을 검사한다. 창을 열지 않는다.
import assert from 'node:assert/strict';
import test from 'node:test';
import { ClientFortNameDialog } from '../../webpj/www/editor/client-fort-name-dialog.js';
import { netstormEditorClientScene } from './netstorm-editor-client-support.mjs';
import { ClientGumpBackground } from '../../webpj/www/ui/client-gump-background.js';
import { ClientGumpDecoration, createClientDecorationState } from '../../webpj/www/ui/client-gump-decoration.js';
import { ClientTextGump } from '../../webpj/www/ui/client-text-gump.js';
import { GumpDrawState, GumpPixelTarget, setGumpDrawClip } from '../../webpj/www/render/gump-draw.js';
import { InputCode } from '../../webpj/www/core/input-queue.js';

// 게임 상태를 실행하지 않고 실제 앱이 만든 같은 Root/자산/글꼴/화면에 이름 창 외부 I/O 장치만 연결한다.
function scene(t, options = {}) {
    const native = netstormEditorClientScene(t), { app } = native, root = app._clientGump, game = app._gameAssets, screen = app._clientPaletteScreen, trace = [];
    const base = () => 0, background = new ClientGumpBackground(root, game, () => 35, () => screen.shadeMaps(), () => screen.colors(), base), backgroundType = game.find('fortGump').block + 70;
    const decoration = new ClientGumpDecoration(root, game, background, createClientDecorationState(backgroundType), base, (rect) => app._clientRenderer.invalidate(rect, 0));
    const text = new ClientTextGump(root, app._resources.fonts, base), header = new Uint8Array(20), view = new DataView(header.buffer); view.setUint32(0, 1, true); view.setUint32(8, 1, true);
    let clipboard = '', failure = Boolean(options.failure); // 문자/파일 장치의 외부 상태만 관측하며 게임 계산을 대신하지 않는다.
    const devices = { now: () => app._gameClock.wallSeconds(), poll: (code) => app._clientInputPoll.poll(code), sound: (name) => trace.push(['sound', name]), baseHandle: base,
        translate: (value) => { if (options.failTitle && value === 'New Save-Game Name?') throw new Error('실제 제목 장치 실패'); return app._resources.translate(value); }, changed: () => {}, currentName: () => 'Seed',
        alnum: (value) => /[A-Za-z0-9]/u.test(String.fromCharCode(value)), path: (name) => 'd/' + name + '.fort', exists: (path) => Boolean(options.existing && path === 'd/Existing.fort'),
        header: () => header, setName: (name) => { if (failure) throw new Error('실제 파일 쓰기 실패'); trace.push(['set', name, view.getUint32(8, true)]); }, readFort: (name) => trace.push(['read', name]), tell: (section) => trace.push(['tell', section]),
        reportError: (message) => trace.push(['error', message]), clipboardRead: () => clipboard, clipboardWrite: (value) => { clipboard = value; } };
    const dialog = new ClientFortNameDialog(root, game, app._resources.fonts, screen, { text, decoration, background, backgroundType }, devices);
    return { ...native, root, dialog, trace, header, allowWrite: () => { failure = false; } };
}

// 같은 실제 표시 노드들을 깊이 순서로 원본8비트 출력기에 제출한다. 출력 계산은 제품 본문이 수행한다.
function draw(s) {
    const width = 1280, height = 720, pixels = new Uint8Array(width * height).fill(90), state = new GumpDrawState(), target = new GumpPixelTarget(pixels, width, height, state);
    setGumpDrawClip(state, { left: 0, top: 0, right: width, bottom: height });
    // 숨긴 스크롤바의 자식은 자체 visible이어도 제출하지 않는다. 같은 실제 부모 체인의 표시 수명을 읽는다.
    const visible = (token) => {
        // 노드와 모든 부모가 보이고 삭제 예약이 없는지 확인한다.
        for (let current = token; current; current = s.root.node(current).parent) if (!(s.root.node(current).flags & 1) || (s.root.node(current).flags & 0x10000)) return false;
        return true;
    };
    const tokens = s.root.createState().entries.filter((token) => token && visible(token)).sort((a, b) => s.root.node(b).depth - s.root.node(a).depth);
    for (const token of tokens) s.root.draw(token, state, target); // 같은 실제 클립·문자/배경·돌 버튼 출력 장치를 사용한다.
    return pixels;
}

test('실제 이름 모달의 글자 입력/Enter는 mode0 ReadFort를 호출하고 같은 문자/버튼을 반납한다', (t) => {
    const s = scene(t), baseline = s.root.createState().entries.filter(Boolean).length;
    try {
        const token = s.dialog.open(0), node = s.root.node(token); assert.equal(s.root.lifetimeState().currentDialog, token); assert.equal(s.dialog.text(), 'Seed'); assert.equal(s.root.node(node.entry).maxLength, 40);
        assert.ok(draw(s).some((value) => value !== 90));
        for (const letter of 'Ui New') s.root.input().route(letter.charCodeAt(0), 0, 0); // 실제 TextEntry가 처음 전체 선택한 문자열을 교체한다.
        assert.equal(s.dialog.text(), 'Ui New'); s.root.input().route(13, 0, 0); assert.deepEqual(s.trace.filter((item) => item[0] === 'read'), [['read', 'Ui New']]); assert.equal(s.dialog.current(), 0);
        s.root.lifetime().cleanup(); assert.equal(s.root.node(token), null); assert.equal(s.root.lifetimeState().currentDialog, 0);
    } finally { s.dialog.close(); }
    assert.equal(s.root.createState().entries.filter(Boolean).length, baseline);
});

test('실제 중복/빈 이름·취소 불가는 같은 모달을 유지하고 실제 Cancel 마우스는 허용된 창만 닫는다', (t) => {
    const s = scene(t, { existing: true });
    try {
        const token = s.dialog.open(0, 0, 'Existing'), node = s.root.node(token); s.root.input().route(13, 0, 0); assert.deepEqual(s.trace.at(-1), ['tell', 'NameRequired']); assert.equal(s.dialog.current(), token);
        s.root.handle(token, 0x0200002c, s.root.node(node.cancel).serial, 0); assert.equal(s.dialog.current(), token);
        node.canCancel = 1; const box = s.root.collection().bounds(node.cancel), x = Math.trunc((box.left + box.right) / 2), y = Math.trunc((box.top + box.bottom) / 2);
        s.root.input().route(InputCode.leftButton, x, y); s.root.input().route(InputCode.leftButton | InputCode.release, x, y); assert.equal(s.dialog.current(), 0); s.root.lifetime().cleanup();
        const empty = s.dialog.open(0, 1, ''); s.root.input().route(13, 0, 0); assert.equal(s.dialog.current(), empty); assert.equal(s.dialog.text(), '');
    } finally { s.dialog.close(); }
});

test('실제 파일 실패는 readonly 접두와 이름 모달을 유지하고 같은 버퍼로 재시도한다', (t) => {
    const s = scene(t, { failure: true });
    try {
        const token = s.dialog.open(1, 1, 'Saved'); s.root.input().route(13, 0, 0); assert.deepEqual(s.trace.at(-1), ['error', '실제 파일 쓰기 실패']); assert.equal(new DataView(s.header.buffer).getUint32(8, true), 0); assert.equal(s.dialog.current(), token); assert.equal(s.dialog.text(), 'Saved');
        s.allowWrite(); s.root.input().route(13, 0, 0); assert.deepEqual(s.trace.at(-1), ['set', 'Saved', 0]); assert.equal(s.dialog.current(), 0);
    } finally { s.dialog.close(); }
});

test('실제 부분 생성의 제목 실패는 원래 Root를 보존하고 소유 문자/배경을 반납한다', (t) => {
    const s = scene(t, { failTitle: true }), baseline = s.root.createState().entries.filter(Boolean).length;
    assert.throws(() => s.dialog.open(0), /실제 제목 장치 실패/); assert.equal(s.dialog.current(), 0); assert.equal(s.root.createState().entries.filter(Boolean).length, baseline); assert.equal(s.root.lifetimeState().currentDialog, 0); s.dialog.close();
});
