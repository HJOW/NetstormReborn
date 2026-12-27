// 터치 화면처럼 우클릭을 쓰기 어려운 환경에서, 다리 조각이나 회전 가능한 유닛을 집고 있을 때만 Canvas 우측 하단에 보이는 둥근 "회전" 버튼이다. webpj·elecpj 전용이다.
// 스타일은 JS 에서만 정한다(CSS 파일 없음). 버튼은 Canvas 위 DOM 요소라 버튼 위의 포인터는 게임 입력(배치)이 되지 않는다.
// 사용: const button = new RotateButton(root, { language: 'korean', onClick }); button.layout(layout); button.setVisible(true); button.destroy().
// (2026-12-22 E2933, 사용자 요청: 터치 화면의 다리·유닛 회전 수단)

import { UI_FONT_FAMILY } from '../assets/korean-font-config.js';

// 버튼 지름과 Canvas 오른쪽/아래 모서리에서의 간격(CSS 픽셀)이다. 손가락으로 누르기 쉬운 크기로 둔다.
const SIZE = 72;
const MARGIN = 16;
// 화면 맨 아래 한 줄의 게임 안내 문구를 가리지 않도록 아래쪽 간격은 더 크게 둔다.
const BOTTOM_MARGIN = 40;

// 언어별 버튼 문구다. 표에 없는 언어는 영어를 쓴다.
export const ROTATE_BUTTON_LABELS = Object.freeze({
    english: 'Rotate', korean: '회전', japanese: '回転', german: 'Drehen', french: 'Pivoter', spanish: 'Girar',
});

// 한 개의 DOM 버튼을 소유하고 Canvas 배치에 맞춰 위치와 표시 여부를 갱신한다.
export class RotateButton {
    // 만든 버튼, 클릭 처리기, 현재 표시 여부이다.
    #button; #listener; #visible = false;
    // 호스트 문서에서 버튼을 만들어 루트 끝에 붙인다. 처음에는 숨겨 둔다.
    // fontFamily 는 이미 적재한 언어 글꼴이며 생략하면 기본 UI 글꼴을 쓴다.
    constructor(root, { language = 'english', onClick, fontFamily = UI_FONT_FAMILY }) {
        if (!root?.ownerDocument || typeof onClick !== 'function') throw new TypeError('회전 버튼의 루트·클릭 처리기 필요');
        const label = ROTATE_BUTTON_LABELS[language] ?? ROTATE_BUTTON_LABELS.english, button = root.ownerDocument.createElement('button');
        button.type = 'button'; button.textContent = `⟳\n${label}`; button.title = label; button.setAttribute('aria-label', label);
        button.setAttribute('data-netstorm', 'rotate-button'); button.tabIndex = -1;
        Object.assign(button.style, { position: 'absolute', zIndex: '10', display: 'none', margin: '0', padding: '0', width: `${SIZE}px`, height: `${SIZE}px`, borderRadius: '50%',
            border: '2px solid #c9b88a', background: 'rgba(40, 36, 30, 0.88)', color: '#f0e6c8', font: `16px/20px ${fontFamily}`, whiteSpace: 'pre', textAlign: 'center',
            cursor: 'pointer', userSelect: 'none', touchAction: 'manipulation', webkitTapHighlightColor: 'transparent' });
        this.#listener = (event) => { event.preventDefault(); onClick(event); };
        button.addEventListener('click', this.#listener);
        // 누른 포인터가 Canvas 의 배치 입력으로 새지 않게 한다.
        button.addEventListener('pointerdown', (event) => event.stopPropagation());
        root.appendChild(button); this.#button = button;
    }
    // 버튼 요소다(검사용).
    get element() { return this.#button; }
    // 현재 보이는지 여부다.
    get visible() { return this.#visible; }
    // Canvas 의 현재 CSS 배치(root 안 좌표)의 오른쪽 아래 모서리에서 안쪽으로 정해진 간격만큼 떨어진 곳에 둔다.
    layout(layout) {
        if (!layout) return;
        const style = this.#button.style;
        style.left = `${Math.max(0, layout.left + layout.cssWidth - SIZE - MARGIN)}px`;
        style.top = `${Math.max(0, layout.top + layout.cssHeight - SIZE - BOTTOM_MARGIN)}px`;
    }
    // 매 프레임 호출해도 되도록 상태가 바뀔 때만 DOM 을 고친다.
    setVisible(visible) {
        if (this.#visible === Boolean(visible)) return;
        this.#visible = Boolean(visible); this.#button.style.display = this.#visible ? 'block' : 'none';
    }
    // 버튼을 문서에서 제거한다.
    destroy() { this.#button.removeEventListener('click', this.#listener); this.#button.remove(); this.#visible = false; }
}
