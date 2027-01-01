// CPP ShowScenarioInput의 기하/생성 순서와 같은 실제 공유 버튼 부모의 확정/취소를 확인한다.
import assert from 'node:assert/strict';
import test from 'node:test';
import { ScenarioInputDialog } from '../../webpj/www/editor/scenario-input-dialog.js';
import { SaveFortNameDialogNode } from '../../webpj/www/ui/save-fort-name-dialog.js';
import { GumpCreateNode } from '../../webpj/www/ui/gump-create.js';

// 외부 할당/출력 장치의 관측만 제공하며 실제 부모 기하/버튼/Handle은 제품 모듈을 실행한다.
function scene(width, height) {
    const nodes = new Map(), trace = [], state = { screenWidth: width, screenHeight: height, entries: [90] }; let next = 100, accepted = false;
    const hooks = {
        allocate: (bytes) => { const token = next++, node = bytes === 0x128 ? new SaveFortNameDialogNode() : new GumpCreateNode(); node.serial = token + 1000; nodes.set(token, node); trace.push(['allocate', bytes]); return token; },
        node: (token) => nodes.get(token), base: (token) => nodes.get(token), entry: (token) => nodes.get(token),
        decoration: (token, w, h) => Object.assign(nodes.get(token), { baseWidth: w, baseHeight: h, width: w, height: h, scale: 1 }),
        textEntry: (token, w, h, text) => Object.assign(nodes.get(token), { baseWidth: w, baseHeight: h, text }),
        background: (token, w, h) => Object.assign(nodes.get(token), { baseWidth: w, baseHeight: h }), inputTitle: (token, w, text) => Object.assign(nodes.get(token), { baseWidth: w, text }),
        translate: (text) => text, stone: (token, text) => Object.assign(nodes.get(token), { text, baseWidth: 70, baseHeight: 18 }), fitStone: () => {}, push: () => {},
        attach: (token, x, y, parent) => { Object.assign(nodes.get(token), { x, y, parent }); }, depth: (token, value) => { nodes.get(token).depth = value; }, modal: (token) => trace.push(['modal', token]),
        accept: () => Number(accepted), cancel: () => 1, kill: (token) => trace.push(['kill', token]), baseHandle: () => 7,
    };
    return { nodes, hooks, state, trace, dialog: new ScenarioInputDialog(state, hooks), accept: () => { accepted = true; } };
}

test('Scenario 입력 부모는 화면 clamp/단일·다중 줄 기하·상한과 실제 두 버튼을 유지한다', () => {
    for (const [screenWidth, screenHeight, multiline, width, height] of [[1280, 720, false, 620, 120], [640, 480, true, 600, 360], [200, 200, true, 240, 160]]) { // C++ clamp의 위/아래 경계와 일반 화면이다.
        const s = scene(screenWidth, screenHeight), token = s.dialog.showInput('Briefing [A.]', 1000, multiline), root = s.nodes.get(token), entry = s.nodes.get(root.entry);
        assert.deepEqual(s.trace.filter((row) => row[0] === 'allocate').map((row) => row[1]), [0x128, 0x110, 0xb8, 0xa4, 0x170, 0x170]);
        assert.deepEqual([root.vtable, root.command, root.fortMode, root.canCancel, root.baseWidth, root.baseHeight, root.x, root.y], [0x00517d00, 68, 1, 1, width, height, (screenWidth - width) / 2, (screenHeight - height) / 2]);
        assert.deepEqual([entry.baseWidth, entry.baseHeight, entry.x, entry.y, entry.maxLength, entry.multiline, entry.showVertical, entry.showHorizontal], [width - 36, multiline ? height - 98 : 18, 18, 42, 1000, Number(multiline), Number(multiline), 1]);
        assert.equal(s.nodes.get(root.ok).y, height - 34); assert.equal(s.nodes.get(root.cancel).y, height - 34); assert.equal(s.nodes.get(root.title).text, 'Briefing [A.]');
        s.dialog.handle(token, 0x02000038, 0, 0); assert.notEqual(s.trace.at(-1)[0], 'kill'); s.accept(); s.dialog.handle(token, 0x02000038, 0, 0); assert.deepEqual(s.trace.at(-1), ['kill', token]);
    }
});

test('Scenario 입력 부모는 할당 전 잘못된 상한을 거부하고 생성 실패 접두를 보존한다', () => {
    const s = scene(640, 480); assert.throws(() => s.dialog.showInput('title', 1, false), /상한/u); assert.throws(() => s.dialog.showInput('title', 16385, false), /상한/u); assert.deepEqual(s.trace, []);
    const broken = new ScenarioInputDialog(s.state, { ...s.hooks, inputTitle: undefined }); assert.throws(() => broken.showInput('title', 512, false), /inputTitle/u); assert.equal(s.nodes.size, 4); assert.deepEqual(s.trace.map((row) => row[1]), [0x128, 0x110, 0xb8, 0xa4]);
});
