// 원본 가로 메뉴 부모와 세로 자식 열을 기존 MenuList 부품으로 조립한다. 웹 기본 단일 목록은 바꾸지 않는다.
import { MenuList } from '../../../webpj/www/ui/menu-list.js';
import { VerticalSlider, SliderStep } from '../../../webpj/www/ui/slider.js';
import { clipRect } from '../../../webpj/www/render/indexed-surface.js';

// MenuGumpLayout 가로 부모의 좌우4픽셀·위아래1픽셀이다.
const HORIZONTAL_MARGIN = 4;
const VERTICAL_MARGIN = 1;

// TellWindow가 요구하는 그리기/포인터/좌표 계약을 여러 원본 메뉴 열에 제공한다.
export class MenuColumns {
    // 실제 세로 열·가로 부모 배경과 같은 크기 슬롯의 폭이다.
    columns = []; #background; #slotWidth = 0; #naturalSlotWidth = 0; #contentHeight = 0;
    // 작은 화면에서는 글자를 축소하지 않고 같은50행을 원본 스크롤바로 이동한다.
    slider = null;
    // Tell이 사용하는 시각/효과음 장치를 스크롤바에도 전달한다.
    #now; #onSound;
    // Tell 부모가 배치하는 논리 좌표와 배율이다.
    x = 0; y = 0; scale = 1;
    // 배율 전/후 전체 크기다. 현재 Tell은 원본처럼 배율1로 사용한다.
    baseWidth = 0; baseHeight = 0; width = 0; height = 0;
    // column 표식은 새 열이며 일반/체크/구분선은 원래 MenuList가 처리한다.
    constructor({ fonts, colors, items, now = () => 0, onSound = null }) {
        this.#now = now; this.#onSound = onSound;
        this.#background = new MenuList({ fonts, colors }); let column = null;
        for (const item of items) { // 열마다 원본40개 상한을 지켜50행 페이지도 누락 없이 표시한다.
            if (!column || item.kind === 'column') { column = new MenuList({ fonts, colors }); this.columns.push(column); }
            if (item.kind === 'column') continue;
            if (item.kind === 'checked') column.addChecked(item.label, item.command, Boolean(item.checked), item.enabled !== false);
            else if (item.kind === 'separator') column.addSeparator(); else column.addText(item.label, item.command, item.enabled !== false);
        }
        this.#slotWidth = this.#naturalSlotWidth = Math.max(0, ...this.columns.map((entry) => entry.baseWidth)) + HORIZONTAL_MARGIN * 2;
        this.baseWidth = this.width = this.#slotWidth * this.columns.length;
        this.baseHeight = this.height = this.#contentHeight = Math.max(0, ...this.columns.map((entry) => entry.baseHeight)) + VERTICAL_MARGIN * 2;
    }
    // Tell 본문/단추를 제외한 실제 여유에 맞춘다. 이름/행은 보존하고 그리기 영역만 제한한다.
    fitAvailable({ width, height }) {
        this.baseHeight = this.height = Math.min(this.#contentHeight, Math.max(40, Math.trunc(height)));
        this.slider = this.baseHeight < this.#contentHeight ? new VerticalSlider({ height: this.baseHeight, now: this.#now, onSound: this.#onSound, onStep: (code) => { this.wheel(code === SliderStep.UP ? -1 : 1); return true; } }) : null;
        if (this.slider) { this.slider.setRange(0, this.#contentHeight); this.slider.setPage(this.baseHeight); }
        this.#slotWidth = Math.min(this.#naturalSlotWidth, Math.max(1, Math.trunc((width - (this.slider?.baseWidth ?? 0)) / this.columns.length)));
        this.baseWidth = this.width = this.#slotWidth * this.columns.length + (this.slider?.baseWidth ?? 0);
    }
    // WebMCP/일반 검사에는 기존 단일 메뉴처럼 행 사본 배열을 제공한다. 내부 열의 소유권은 노출하지 않는다.
    get items() { return this.columns.flatMap((column) => column.items); }
    // 부모 위치 변경 뒤 모든 열의 실제 화면 좌표를 현재 값으로 맞춘다.
    #place() {
        this.width = Math.fround(this.baseWidth * this.scale); this.height = Math.fround(this.baseHeight * this.scale);
        for (let index = 0; index < this.columns.length; index++) { // 공통 슬롯 폭을 적용하고 자식의 자연 폭은 보존한다.
            const column = this.columns[index]; column.x = Math.fround(this.x + (this.#slotWidth * index + HORIZONTAL_MARGIN) * this.scale); column.y = Math.fround(this.y + (VERTICAL_MARGIN - (this.slider?.position ?? 0)) * this.scale); column.scale = this.scale; column.width = Math.fround(Math.min(column.baseWidth, this.#slotWidth - HORIZONTAL_MARGIN * 2) * this.scale); column.height = Math.fround(column.baseHeight * this.scale);
        }
        this.slider?.attach(this.x + this.width - this.slider.baseWidth, this.y);
    }
    // 원본 부모 배경을 먼저 그리고 각 자식 열을 위에 그린다.
    draw(surface, resources) {
        this.#place(); Object.assign(this.#background, { x: this.x, y: this.y, scale: this.scale, baseWidth: this.baseWidth, baseHeight: this.baseHeight, width: this.width, height: this.height }); this.#background.draw(surface, resources);
        const clipped = Object.create(surface); // 같은 픽셀 버퍼를 빌리고 메뉴 밖의 본문/단추는 클립으로 보호한다.
        Object.defineProperty(clipped, 'bounds', { value: clipRect(surface.bounds, { left: this.x, top: this.y, right: this.x + this.width - (this.slider?.baseWidth ?? 0), bottom: this.y + this.height }) });
        for (const column of this.columns) column.draw(clipped, resources); // 원본 열 생성 순서를 유지한다.
        this.slider?.draw(surface, resources);
    }
    // 화면에 놓인 열과 보이는 세로 범위를 돌려준다. MCP 창 조회가 스크롤로 가려진 행을 빼는 데 쓴다. (2026-12-29 EL-MCP-2)
    visibleColumns() { this.#place(); return this.columns.map((list) => ({ list, top: this.y, bottom: this.y + this.height })); }
    // 같은 라벨의 첫 활성 행을 원본 열 순서로 찾는다.
    controlPoint(label) { this.#place(); for (const column of this.columns) { const point = column.controlPoint(label); if (point && point.y >= this.y && point.y < this.y + this.height) return point; } return null; }
    // 모든 열이 자기 강조를 갱신해 다른 열의 이전 강조도 지운다.
    pointerMove(x, y) { this.#place(); let changed = this.slider?.pointerMove(x, y) ?? false; for (const column of this.columns) changed = (y >= this.y && y < this.y + this.height ? column.pointerMove(x, y) : column.pointerLeave()) || changed; return changed; }
    // 전체 메뉴를 떠나면 각 열의 강조를 반납한다.
    pointerLeave() { let changed = false; for (const column of this.columns) changed = column.pointerLeave() || changed; return changed; }
    // 실제 포인터가 들어간 열의 원본 명령만 돌려준다.
    pointerDown(x, y) { this.pointerMove(x, y); if (this.slider?.pointerDown(x, y) || y < this.y || y >= this.y + this.height) return null; for (const column of this.columns) { const command = column.pointerDown(x, y); if (command) return command; } return null; }
    // 스크롤바의 누름·끌기 종료를 기존 부품에 전달한다.
    pointerUp(x, y) { return this.slider?.pointerUp(x, y) ?? false; }
    // 포커스 상실 시 스크롤바의 붙잡기도 반납한다.
    cancel() { return this.slider?.cancel() ?? false; }
    // 누른 화살표의 반복 갱신은 기존 부품에 맡긴다.
    update() { return this.slider?.update() ?? false; }
    // 목록의 원래 행 높이/글꼴을 유지하며 휠 한 번에45픽셀 이동한다.
    wheel(deltaY) { if (!this.slider || !deltaY) return false; this.slider.setPosition(this.slider.position + (deltaY > 0 ? 45 : -45)); this.pointerLeave(); return true; }
}
