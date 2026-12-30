// 현재 생산 항목의 실제 내용물과 이미지 적중으로 C++ 자동 입력의 좌표를 조회한다.
import { InventoryItemNode } from '../../webpj/www/ui/inventory-gump.js';
import { ImageGumpNode } from '../../webpj/www/ui/image-gump.js';

// 표시된 항목의 중심을 먼저 확인하고 투명하면 원본 순서로 내부 화소를 찾는다.
export function findCppLanProductionPoint(root, pool, image, type) {
    if (!root?.createState || !root?.node || !root?.collection || !pool?.slot || !image?.hit || !Number.isInteger(type)) throw new TypeError('생산 좌표의 실제 Gump·내용물·이미지 필요');
    const tokens = Array.from(root.createState().entries).filter(Boolean).sort((a, b) => a - b);
    for (const token of tokens) { // 등록된 항목의 토큰 순서와 표시·삭제 상태를 따른다.
        const node = root.node(token); if (!(node instanceof InventoryItemNode) || !(node.flags & 1) || (node.flags & 0x10000)) continue;
        const raw = pool.slot(node.content); if ((raw[18] | (raw[19] << 8)) !== type) continue;
        const bounds = root.collection().bounds(token), width = bounds.right - bounds.left, height = bounds.bottom - bounds.top;
        const hit = (x, y) => { // 같은 자식 이미지의 불투명 화소만 검사한다.
            // 자식 Gump 가운데 이미지 노드의 불투명 화소에 좌표가 닿는지 확인한다.
            for (let child = node.child; child; child = root.node(child).next) if (root.node(child) instanceof ImageGumpNode && image.hit(child, x, y)) return true;
            return false;
        };
        const x = Math.trunc(width / 2), y = Math.trunc(height / 2);
        if (hit(x, y)) return { x: bounds.left + x, y: bounds.top + y };
        for (let row = 1; row < height; row++) for (let column = 1; column < width; column++) { // 투명한 가운데를 피해 원본의 행·열 순서로 찾는다.
            if (hit(column, row)) return { x: bounds.left + column, y: bounds.top + row };
        }
    }
    return null;
}
