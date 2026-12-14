// 현재 다리 미리보기와 월드의 실제 허용 상태로 C++ 자동 입력의 배치점을 찾는다.
import { CanonDecoder } from '../../webpj/www/assets/territory.js';
import { BRIDGE_PATTERNS } from '../../webpj/www/assets/canon-type-patterns.js';

// 목표에서 새 다리 칸까지의 거리와 동률일 때 기준점 거리를 원본 순서로 최소화한다.
export function findCppLanBridgeReachPoint({ cursor, drop, world, frames, bridgeType, camera, width, height, targetX, targetY }) {
    if (!cursor?.placement || typeof cursor.update !== 'function' || !drop || typeof world?.find !== 'function' || !Array.isArray(frames) || !camera || !Number.isInteger(targetX) || !Number.isInteger(targetY) || targetX < 1 || targetX > 255 || targetY < 1 || targetY > 255) throw new TypeError('다리 배치점의 현재 월드·대상 필요');
    const placement = cursor.placement;
    if (drop.lockDepth || !drop.preview || drop.type !== bridgeType || placement.imageWidth <= 0 || placement.imageHeight <= 0) return null;
    if (!BRIDGE_PATTERNS[drop.argument] || !frames[bridgeType]) throw new RangeError('다리 패턴 또는 프레임 범위 오류');
    let nearest = null, bestReach = Infinity, bestOrigin = Infinity;
    for (let x = Math.max(1, targetX - 24); x <= Math.min(255, targetX + 24); x++) { // 원본과 같이 x 우선으로 현재 화면 후보를 검사한다.
        for (let y = Math.max(1, targetY - 24); y <= Math.min(255, targetY + 24); y++) { // 현재 커서 배치 판정으로 허용 여부를 읽는다.
            const mouse = { x: x * 16 - camera.x - placement.hotspotX + Math.trunc(placement.imageWidth / 2), y: y * 11 - camera.y - placement.hotspotY + Math.trunc(placement.imageHeight / 2) };
            if (mouse.x < 80 || mouse.x >= width || mouse.y < 28 || mouse.y >= height) continue;
            cursor.update(mouse.x, mouse.y); if (!drop.legal) continue;
            const table = frames[bridgeType], decoder = new CanonDecoder(table.codes ?? table, BRIDGE_PATTERNS[drop.argument], drop.direction | 0, drop.x, drop.y);
            let reach = Infinity;
            for (; decoder.valid; decoder.advance()) { // 이미 다리가 놓인 칸은 목표에 가까워지는 새 칸으로 세지 않는다.
                if (!world.find(decoder.x, decoder.y, bridgeType)) { const dx = decoder.x - targetX, dy = decoder.y - targetY; reach = Math.min(reach, dx * dx + dy * dy); }
            }
            const dx = drop.x - targetX, dy = drop.y - targetY, origin = dx * dx + dy * dy;
            if (Number.isFinite(reach) && (reach < bestReach || (reach === bestReach && origin < bestOrigin))) { nearest = mouse; bestReach = reach; bestOrigin = origin; }
        }
    }
    if (nearest) cursor.update(nearest.x, nearest.y); // 실제 클릭 전 원본처럼 선택된 위치의 미리보기를 복원한다.
    return nearest;
}
