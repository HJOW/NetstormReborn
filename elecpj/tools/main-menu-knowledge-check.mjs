// 실제 창의 메인 메뉴에서 도움말 ▸ 「지식」을 열어 확인하는 공용 함수다. 여러 실제 창 도구가 메인 메뉴로 돌아온 직후에 부른다.
// 사용: const result = await checkMainMenuKnowledge(page, 화면을_저장할_경로); 끝나면 메뉴는 부르기 전과 같다(열린 창 없음).
// (2026-12-30 WB04-E3072: EL-KNOW-1 의 편집기·LAN 복귀 확인에 쓰려고 추가)
/* global window */
import assert from 'node:assert/strict';

// 논리 좌표를 현재 캔버스의 화면 좌표로 바꿔 실제 마우스로 누른다.
async function clickAt(page, x, y) {
    const at = await page.evaluate(([left, top]) => { const app = window.netstorm, rect = app.canvas.getBoundingClientRect(); return { x: rect.left + left * rect.width / app._layout.logicalWidth, y: rect.top + top * rect.height / app._layout.logicalHeight }; }, [x, y]);
    await page.mouse.move(at.x, at.y); await page.mouse.click(at.x, at.y, { delay: 60 });
}
// 사각형을 돌려주는 식의 가운데를 누른다.
const middle = (rect) => [(rect.left + rect.right) / 2, (rect.top + rect.bottom) / 2];

// 도움말 메뉴를 열어 지식 행을 누르고 카드가 뜰 때까지 기다린다. 메뉴의 행 글자를 돌려준다.
async function openKnowledge(page) {
    await clickAt(page, ...middle(await page.evaluate(() => window.netstorm._mainMenu.buttons.find((button) => button.label === 'Help').bounds())));
    await page.waitForFunction(() => Boolean(window.netstorm._mainMenu.popup?.isOpen));
    const menu = await page.evaluate(() => { const list = window.netstorm._mainMenu.popup.levels[0].list, bounds = list.bounds(), rows = list.items.map((item) => item.label), index = rows.indexOf(window.netstorm._resources.translate('Knowledge')); return { rows, index, x: bounds.left + 20, y: list.y + list.offsets[index] + list.heights[index] / 2 }; });
    assert.equal(menu.index, 1, '지식 행은 일반 도움말 바로 아래: ' + menu.rows.join(' | ')); await clickAt(page, menu.x, menu.y);
    await page.waitForFunction(() => window.netstorm._mainMenu.dialog?.cards?.().length > 0); return menu.rows;
}

// 메뉴 순서, 모든 유닛 활성, 유닛 도움말과 뒤로 가기, 바깥 누름, ESC 를 차례로 확인한다.
export async function checkMainMenuKnowledge(page, picture = null) {
    const read = () => page.evaluate(() => window.netstorm._mainMenu.dialog.cards()), closed = () => page.waitForFunction(() => !window.netstorm._mainMenu.dialog);
    const rows = await openKnowledge(page), cards = await read(); if (picture) { await page.waitForTimeout(300); await page.screenshot({ path: picture }); }
    assert.equal(cards.length, 25); assert.ok(cards.every((card) => card.enabled), '모든 유닛 활성');
    await clickAt(page, ...middle(cards[3].bounds)); await page.waitForFunction(() => Boolean(window.netstorm._mainMenu.dialog?.backButton));
    await clickAt(page, ...middle(await page.evaluate(() => window.netstorm._mainMenu.dialog.backButton.bounds()))); await page.waitForFunction(() => Boolean(window.netstorm._mainMenu.dialog?.cards));
    assert.deepEqual(await read(), cards, '뒤로 가면 같은 지식 창');
    await clickAt(page, 12, await page.evaluate(() => window.netstorm._layout.logicalHeight - 12)); await closed();
    await openKnowledge(page); await page.keyboard.press('Escape'); await closed();
    return { rows, units: cards.length };
}
