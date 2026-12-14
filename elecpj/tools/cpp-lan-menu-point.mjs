// C++ 자동 입력과 같이 현재 표시 중인 메뉴 항목의 클릭 좌표만 조회한다.
import { MenuGumpNode } from '../../webpj/www/ui/menu-gump.js';

// 파싱된 실제 문자열 조각을 순서대로 읽고 손상된 체인은 거부한다.
function itemText(item, fragments) {
    if (!item.styled) return String.fromCharCode(...item.label.subarray(0, item.label.indexOf(0) < 0 ? item.label.length : item.label.indexOf(0)));
    if (!(fragments instanceof Map)) throw new TypeError('메뉴의 실제 StyleText 조각 표 필요');
    const seen = new Set(); let value = '';
    for (let token = item.styled; token; ) { // 현재 조각의 다음 연결을 읽으며 항목 상태를 변경하지 않는다.
        if (seen.has(token)) throw new Error('메뉴 StyleText 조각 순환'); seen.add(token);
        const fragment = fragments.get(token); if (!fragment) throw new Error('메뉴 StyleText 조각 누락');
        const end = fragment.text.indexOf(0), bytes = fragment.text.subarray(0, end < 0 ? fragment.text.length : end);
        value += String.fromCharCode(...bytes); token = fragment.next;
    }
    return value;
}

// 같은 등록표와 모든 부모의 표시/삭제 상태를 확인해 첫 일치의 항목 중앙을 반환한다.
export function findCppLanMenuPoint(root, fragments, selector) {
    if (!root?.createState || !root?.node || !root?.collection || !selector || (typeof selector.label !== 'string' && (!Number.isInteger(selector.command) || !Number.isInteger(selector.parameter)))) throw new TypeError('메뉴 좌표의 실제 Gump/선택 조건 필요');
    for (const token of root.createState().entries) { // 원래 등록 순서와 현재 메뉴를 사용한다.
        const node = token && root.node(token); if (!(node instanceof MenuGumpNode)) continue;
        let visible = true; const seen = new Set();
        for (let parent = token; parent; ) { // 숨겨진 하위 메뉴나 삭제 예약된 부모를 클릭하지 않는다.
            if (seen.has(parent)) throw new Error('메뉴 부모 순환'); seen.add(parent);
            const current = root.node(parent); if (!current || !(current.flags & 1) || (current.flags & 0x10000)) { visible = false; break; }
            parent = current.parent;
        }
        if (!visible) continue;
        for (let index = 0; index < node.itemCount; index++) { // 실제 항목 수 안에서만 조회한다.
            const item = node.items[index]; if (!item) throw new RangeError('메뉴 항목 수 범위 오류');
            const match = typeof selector.label === 'string' ? itemText(item, fragments) === selector.label : item.command === selector.command && item.parameter === selector.parameter;
            if (!match) continue;
            const point = root.collection().position(token);
            if (node.menuFlags & 0x40000) return { x: point.x + Math.trunc(Math.fround(Math.fround(index + 0.5) * node.itemWidth)), y: point.y + Math.trunc(node.height / 2) };
            return { x: point.x + Math.trunc(node.width / 2), y: point.y + Math.trunc(Math.fround(node.offsets[index] + Math.fround(node.heights[index] / 2))) };
        }
    }
    return null;
}
