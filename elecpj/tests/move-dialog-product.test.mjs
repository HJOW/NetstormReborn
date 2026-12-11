// 실제 앱의 Tell과 Gump 모달에서 위치 명령이 같은 현재 창을 옮기는지 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { GumpBackgroundNode } from '../../webpj/www/ui/gump-background-create.js';
import { netstormEditorClientScene } from './netstorm-editor-client-support.mjs';

// 열린 실제 Tell의 본문·목록·버튼도 옮기며 위치 코드와 화면 기준을 보존한다.
test('MoveDialog는 실제 Tell과 자식 입력 영역을 화면 가장자리로 옮긴다', t => {
    const { app } = netstormEditorClientScene(t), menu = app._mainMenu;
    assert.equal(app._openTell('Credits'), true);
    const dialog = menu.dialog; assert.ok(dialog.menu); assert.ok(dialog.buttons.length);
    assert.equal(app._runScriptCommand({ name: 'MoveDialog', argument: 'br' }), true);
    assert.equal(dialog.x, Math.fround(menu.width - dialog.width)); assert.equal(dialog.y, Math.fround(menu.height - dialog.height));
    assert.equal(dialog.body.x, Math.fround(dialog.x + dialog.bodyLocal.x)); assert.equal(dialog.body.y, Math.fround(dialog.y + dialog.bodyLocal.y));
    assert.equal(dialog.menu.x, Math.fround(dialog.x + dialog.menuLocal.x)); assert.equal(dialog.menu.y, Math.fround(dialog.y + dialog.menuLocal.y));
    // 각 버튼의 실제 입력 위치가 부모와 함께 움직였는지 확인한다.
    for (const [index, button] of dialog.buttons.entries()) {
        assert.equal(button.x, Math.fround(dialog.x + dialog.buttonLocals[index].x));
        assert.equal(button.y, Math.fround(dialog.y + dialog.buttonLocals[index].y));
    }
    assert.equal(dialog.followsMapView, false);
    app._runScriptCommand({ name: 'MoveDialog', argument: 'btrl' }); assert.deepEqual([dialog.x, dialog.y], [0, 0]);
    app._runScriptCommand({ name: 'MoveDialog', argument: 'mc\0br' }); assert.deepEqual([dialog.x, dialog.y], [0, 0]);
});

// Tell이 없으면 실제 Gump 모달의 트리에서 같은 노드를 Push/Attach한다.
test('MoveDialog는 실제 Gump 모달을 같은 트리에 다시 붙인다', t => {
    const { app } = netstormEditorClientScene(t), root = app._clientGump, node = new GumpBackgroundNode();
    const token = root.allocateDerived(node, () => 0, (value, flags) => root.lifetime().deleteScalar(value, flags));
    root.factory().construct(token, 0, 120, 80, 0x101); root.attach(token, 20, 30); root.input().addDialog(token);
    assert.equal(app._runScriptCommand({ name: 'MoveDialog', argument: 'br' }), true);
    assert.equal(node.x, Math.fround(root.createState().screenWidth - node.width));
    assert.equal(node.y, Math.fround(root.createState().screenHeight - node.height));
    assert.equal(root.lifetimeState().currentDialog, token); assert.equal(node.parent, root.createState().entries[0]);
});
