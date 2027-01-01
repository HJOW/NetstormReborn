// 웹 창에 쓰는 유닛 그림과 유닛 고르기 판이다. 그림은 게임 자료의 도움말·창 프레임을 그대로 쓴다.
// 사용:
//   const pictures = new UnitPictures(document, app._gameAssets); pictures.url('sunArcher') → data URL 또는 null.
//   listUnits(app._gameAssets) → [{ name, label, theme, kind }]. kind는 unit·spell·workshop이고 label은 번역 전의 영어 이름이다.
//   unitBoard(panel, { units, translate, pictures, state, toggle, groupActions }) → 원소별로 묶은 판 요소다. state(unit)은 'on'·'off'·'banned'·''와 disabled를 준다.
// (2027-01-01 WB04-E3095, WB-PANEL-2)
import { buildTypeRecords, TypeFlag2 } from '../assets/type-flags.js';

const NO_GROUP = 10; // TYPE의 group 속성이 없을 때의 값이다. 이 값이 아니면 원본의 "all"에 드는 유닛이다.
// 원소 번호 순서와 문구 이름이다. 게임의 네 원소를 썬·윈드·레인·썬더로 보인다.
const THEMES = Object.freeze([[3, 'Sun'], [0, 'Wind'], [1, 'Rain'], [2, 'Thunder']]);

// 색 번호 그림을 RGBA로 바꿔 PNG 주소로 만든다. 같은 유닛은 한 번만 만든다.
export class UnitPictures {
    // 캔버스를 만들 문서, 게임 자료, 유닛 이름마다 만든 주소다.
    #document; #assets; #urls = new Map();
    // 자료가 아직 없으면 null을 넘긴다. 그러면 그림 없이 이름만 보인다.
    constructor(document, assets) { this.#document = document; this.#assets = assets ?? null; }
    // 해독한 그림을 그린 캔버스의 주소다. 불투명도가 0인 곳은 비운다.
    #encode(image, alpha = true) {
        const { rgb } = this.#assets.palette, canvas = this.#document.createElement('canvas'); canvas.width = image.width; canvas.height = image.height;
        const context = canvas.getContext('2d'), pixels = context.createImageData(image.width, image.height);
        for (let at = 0; at < image.indices.length; at += 1) { const color = image.indices[at] * 3; pixels.data.set([rgb[color], rgb[color + 1], rgb[color + 2], alpha ? image.opacity[at] : 255], at * 4); } // 색과 투명도는 따로 저장돼 있다.
        context.putImageData(pixels, 0, 0); return canvas.toDataURL('image/png');
    }
    // 유닛의 그림 주소다. 도움말 그림, 창 그림, 기본 그림 순서로 쓸 수 있는 첫 프레임을 고른다. 주문은 도움말 그림이 모두 같아 icon을 참으로 주면 창 그림부터 본다. 그림이 없으면 null이다.
    url(name, icon = false) {
        if (!this.#assets) return null; const key = name.toLowerCase(); if (this.#urls.has(key)) return this.#urls.get(key);
        let url = null;
        try {
            const { typeTable, shapes } = this.#assets, type = typeTable.find(name), view = type >= 0 ? typeTable.view(type) : null, definition = view && typeTable.definitions[view.block];
            const frame = definition ? [icon ? view.gumpFrame : definition.helpFrame, icon ? definition.helpFrame : view.gumpFrame, view.defaultFrame].find((value) => value >= 0 && !shapes.frame(view.block, value).special) : undefined; if (frame !== undefined) url = this.#encode(shapes.decode(view.block, frame));
        } catch (error) { console.warn('유닛 그림을 만들지 못했습니다: ' + name, error); } // 그림이 없어도 이름으로 고를 수 있다.
        this.#urls.set(key, url); return url;
    }
    // 게임 안내 창의 돌 질감이다. 창의 배경으로 쓴다.
    texture(image) { try { return this.#assets && image ? this.#encode(image, false) : null; } catch { return null; } }
}

// 시나리오에서 고를 수 있는 유닛·주문·워크샾의 목록이다. 사제와 배경 물체는 뺀다.
export function listUnits(assets) {
    const result = [];
    buildTypeRecords(assets.typeTable.definitions).forEach((record) => { // 자료의 번호 순서를 지킨다.
        if (!record?.name || !record.description?.trim()) return; const name = record.name, lower = name.toLowerCase();
        const kind = lower === 'outpost' || record.group !== NO_GROUP && lower !== 'priest' ? 'unit' : record.flags2 & TypeFlag2.bomb ? 'spell' : record.flags2 & TypeFlag2.factory ? 'workshop' : null; if (!kind) return;
        result.push({ name, label: record.description, theme: record.theme, kind, common: record.group !== NO_GROUP });
    });
    return result;
}

// 유닛 한 칸이다. 켜짐 상태는 색·표시와 aria-pressed로 함께 알린다.
function tile(panel, unit, { translate, pictures, state, toggle }) {
    const current = state(unit), name = translate(unit.label), url = pictures.url(unit.name, unit.kind === 'spell');
    return panel.button(null, () => toggle(unit), { class: 'nsp-unit', label: name, title: `${name} (${unit.name})`, pressed: current.pressed, disabled: current.disabled, data: { key: 'unit-' + unit.name, unit: unit.name, state: current.look } }, url ? panel.element('img', { src: url, alt: '', draggable: 'false' }) : null, panel.element('span', { text: name }));
}
// 원소별로 묶은 판이다. heads(원소 이름, 그 묶음)은 묶음 제목 옆에 놓을 단추들이다.
export function unitBoard(panel, { units, heads = null, ...rest }) {
    return THEMES.map(([theme, title]) => { // 비어 있는 묶음은 만들지 않는다.
        const members = units.filter((unit) => unit.theme === theme); if (!members.length) return null;
        return panel.element('div', { class: 'nsp-theme' }, panel.element('div', { class: 'nsp-row' }, panel.element('h3', { text: panel.say(title) }), heads?.(title, members) ?? null), panel.element('div', { class: 'nsp-units', role: 'group', 'aria-label': panel.say(title) }, members.map((unit) => tile(panel, unit, rest))));
    }).filter(Boolean);
}
// 원소로 나누지 않는 묶음이다. 주문처럼 모두 같은 종류일 때 쓴다.
export function unitRow(panel, { units, ...rest }) { return panel.element('div', { class: 'nsp-units' }, units.map((unit) => tile(panel, unit, rest))); }
