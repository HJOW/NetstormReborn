// 메인 메뉴의 「지식」 창(ui/main-menu-knowledge.js)을 브라우저 없이 실제 자산과 앱으로 검사한다: 모든 유닛 활성, 도움말 왕복, 바깥 누름·ESC, 그리기와 원상 복구, 조회 도구, 원본 비교 모드.
// (2026-12-30 WB04-E3072: WB-KNOW-1·2)
import test from 'node:test';
import assert from 'node:assert/strict';
import { createHeadless } from '../tools/headless.mjs';
import { HelpWindow } from '../www/ui/help-window.js';
import { MainMenuKnowledge } from '../www/ui/main-menu-knowledge.js';
import { describeDialog, describeView } from '../www/platform/agent-view.js';

// 첫 안내를 끈 설정이다.
const SETTINGS = { WelcomeGiven: 1, tellTips: 0, autoDemo: 0 };
// 제품 메뉴로 시작한 앱과, 도움말 메뉴에서 지식을 여는 함수를 돌려준다.
async function start(options = {}) {
    const game = await createHeadless({ originalComparison: false, settings: SETTINGS, ...options }), menu = game.app.mainMenu; let frame = 1;
    const step = () => { game.frame(frame); frame += 1; };
    step();
    return { ...game, menu, step, open: () => { game.click('Help'); step(); game.click('Knowledge'); step(); return menu.dialog; } };
}
// 사각형 중앙을 클릭 위치 문자열로 바꾼다.
const middle = ({ left, top, right, bottom }) => `screen:${Math.trunc((left + right) / 2)},${Math.trunc((top + bottom) / 2)}`;

test('지식 창은 미션 없이 25종을 모두 활성으로 보이고 화면 안에 놓으며, 닫으면 메뉴 화면이 처음과 같다', async () => {
    // 화면 크기마다 지식 창을 열어 카드 배치와 닫은 뒤 복원을 확인한다.
    for (const screen of [{ width: 1024, height: 768 }, { width: 1280, height: 720 }]) {
        const game = await start({ screen }), before = Buffer.from(game.app._surface.pixels), tokens = [...game.app._clientGump.createState().entries];
        const dialog = game.open(); assert.ok(dialog instanceof MainMenuKnowledge); const cards = dialog.cards();
        assert.equal(cards.length, 25); assert.ok(cards.every((card) => card.enabled)); assert.equal(new Set(cards.map((card) => card.type)).size, 25);
        // 카드 25개가 모두 화면 안에 있는지 확인한다.
        for (const { bounds, name } of cards) assert.ok(bounds.left >= 0 && bounds.top >= 0 && bounds.right <= screen.width && bounds.bottom <= screen.height, name);
        assert.ok(!Buffer.from(game.app._surface.pixels).equals(before), '카드를 그렸다');
        assert.deepEqual([...game.app._clientGump.createState().entries], tokens, '미션과 공유하는 트리는 그대로다');
        game.click('screen:5,5'); game.step(); assert.equal(game.menu.dialog, null); assert.equal(dialog.closed, true); assert.equal(dialog.root(), null);
        assert.ok(Buffer.from(game.app._surface.pixels).equals(before), '닫은 뒤 화면');
    }
});

test('유닛 카드는 그 유닛의 도움말을 열고 뒤로 가면 지식 창으로 돌아온다. ESC 와 F1 도 동작한다', async () => {
    const game = await start(), cards = game.open().cards(), card = cards.find((entry) => entry.name === 'Sun Cannon'); assert.ok(card);
    game.click('Sun Cannon'); game.step(); assert.ok(game.menu.dialog instanceof HelpWindow); assert.equal(describeDialog(game.app).dialogs[0].kind, 'help'); assert.match(describeDialog(game.app).dialogs[0].text, /Sun Cannon/u);
    game.click(middle(game.menu.dialog.backButton.bounds())); game.step(); assert.ok(game.menu.dialog instanceof MainMenuKnowledge); assert.deepEqual(game.menu.dialog.cards(), cards);
    game.key('esc'); game.step(); assert.equal(game.menu.dialog, null);
    // 도움말에서 확인을 누르면 지식 창으로 돌아가지 않는다.
    game.open(); game.click('Sun Cannon'); game.step(); game.click(middle(game.menu.dialog.okButton.bounds())); game.step(); assert.equal(game.menu.dialog, null);
    game.open(); game.key('f1'); game.step(); assert.ok(game.menu.dialog instanceof HelpWindow);
    // 일반 도움말의 뒤로 가기는 지식 창을 열지 않는다.
    game.click(middle(game.menu.dialog.backButton.bounds())); game.step(); assert.equal(game.menu.dialog, null);
});

test('원소 머리를 눌러도 창이 유지되고, 뒤의 메뉴 버튼 자리를 눌러도 버튼은 실행되지 않는다', async () => {
    const game = await start(), spots = game.menu.buttons.map((button) => middle(button.bounds())), commands = []; const original = game.app._onMenuCommand.bind(game.app);
    const dialog = game.open(), heading = dialog.root().collection().bounds(dialog.tokens()[0]); game.click(middle(heading)); game.step(); assert.equal(game.menu.dialog, dialog); game.key('esc');
    game.app._onMenuCommand = (command, label, point) => { commands.push(label); return original(command, label, point); };
    // 각 위치를 클릭해도 메뉴 명령이 실행되지 않는지 확인한다.
    for (const spot of spots) { game.open(); commands.length = 0; game.click(spot); game.step(); assert.deepEqual(commands, []); game.menu.setDialog(null); }
   
});

test('조회 도구는 cpppj 와 같이 지식 창 하나와 카드 메뉴를 알리고, 닫는 자리를 누르면 닫힌다', async () => {
    const game = await start(); game.open();
    const dialog = describeDialog(game.app); assert.deepEqual(dialog.dialogs.map(({ kind, modal, buttons }) => [kind, modal, buttons.map((button) => [button.kind, button.key])]), [['knowledge', false, [['outside', 'close']]]]); assert.equal(dialog.pausesGame, false);
    if (typeof describeView === 'function') { const labels = describeView(game.app).menus.flatMap((menu) => menu.items.map((item) => item.label)); assert.ok(labels.includes('SUN') && labels.includes('Whirlibase'), labels.slice(0, 12).join()); }
    const { x, y } = dialog.dialogs[0].buttons[0]; game.click(`screen:${x},${y}`); game.step(); assert.equal(game.menu.dialog, null); assert.equal(describeDialog(game.app).open, false);
});

test('원본 비교 모드의 도움말 메뉴에는 지식 행이 없다', async () => {
    const game = await start({ originalComparison: true }); game.click('Help'); game.step();
    assert.deepEqual(game.menu.popup.levels[0].list.items.map((item) => item.label), ['General Help - ~iF1~.', 'Technical Help', 'Version']);
});
