// 터치용 회전 버튼(E2933)의 표시 조건과 DOM 버튼 동작을 검사한다.
import assert from 'node:assert/strict';
import test from 'node:test';
import { canonTypeRotates } from '../www/core/raw-canon-type.js';
import { RotateButton, ROTATE_BUTTON_LABELS } from '../www/ui/rotate-button.js';

// 타입 전역 8개(섬 조각·다리·섬·받침·썬더 캐논·레인 캐논·윈드 아처·방향 유닛)의 시험용 번호다.
const PATTERN_TYPES = [107, 82, 94, 157, 131, 129, 140, 142];

// DOM 없이 버튼이 쓰는 최소 요소만 흉내 낸다.
function fakeRoot() {
    const events = {}, element = { style: {}, attributes: {}, removed: false,
        setAttribute(name, value) { this.attributes[name] = value; },
        addEventListener(name, listener) { events[name] = listener; },
        removeEventListener(name) { delete events[name]; },
        remove() { this.removed = true; },
    };
    return { root: { ownerDocument: { createElement: () => element }, appendChild() {} }, element, events };
}

test('회전 버튼은 패턴을 가진 다리·방향 유닛 타입에서만 필요하다', () => {
    // 패턴을 가진 타입은 회전 가능으로 판정하는지 확인한다.
    for (const type of PATTERN_TYPES) assert.equal(canonTypeRotates(type, PATTERN_TYPES), true);
    // 패턴이 없는 타입은 회전 버튼이 필요 없는지 확인한다.
    for (const type of [70, 116, 154, 160]) assert.equal(canonTypeRotates(type, PATTERN_TYPES), false);
});

test('회전 버튼은 처음에 숨고 우측 하단에 놓이며 한 번 누를 때마다 한 번 처리한다', () => {
    const { root, element, events } = fakeRoot();
    let clicks = 0;
    const button = new RotateButton(root, { language: 'korean', onClick: () => { clicks += 1; } });
    assert.equal(element.style.display, 'none');
    assert.match(element.textContent, /회전/);
    button.layout({ left: 10, top: 20, cssWidth: 1024, cssHeight: 768 });
    assert.equal(element.style.left, `${10 + 1024 - 72 - 16}px`);
    assert.equal(element.style.top, `${20 + 768 - 72 - 40}px`);
    button.setVisible(true); assert.equal(element.style.display, 'block'); assert.equal(button.visible, true);
    events.click({ preventDefault() {} }); events.click({ preventDefault() {} });
    assert.equal(clicks, 2);
    button.setVisible(false); assert.equal(element.style.display, 'none');
    button.destroy(); assert.equal(element.removed, true); assert.equal(events.click, undefined);
});

test('표에 없는 언어는 영어 문구를 쓴다', () => {
    const { root, element } = fakeRoot();
    new RotateButton(root, { language: 'unknown', onClick() {} });
    assert.equal(element.title, ROTATE_BUTTON_LABELS.english);
});
