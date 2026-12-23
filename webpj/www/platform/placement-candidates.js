// 덱에서 다리·유닛을 집은 상태에서 현재 마우스의 지도 위치 주변의 배치 가능 좌표를 찾는 조회다(AGENTS 4차, WB/EL-MCP-1).
// 사용: findPlacementCandidates(app, { radius, limit }) → { holding, type, typeName, center, candidates:[{ cellX, cellY, x, y, distance }] }.
//   x·y는 netstorm_input 의 논리 화면 좌표이며 그대로 클릭하면 그 칸에 놓인다. 조회는 커서의 순수 판정(probePlacement)만 쓰고
//   난수·시각·커서·재고·미리보기 객체를 바꾸지 않는다. WebMCP(webpj)와 elecpj 로컬 MCP가 같은 함수를 쓴다.
// 원본에 없는 11.01 분석 도구 기능이다. (2026-12-23 WB/EL-MCP-1에서 추가)

// 한 번에 살펴볼 칸 반경과 돌려줄 후보 수의 기본값·상한이다. 반경24는 1280폭 화면의 절반 남짓을 덮는다.
export const PLACEMENT_CANDIDATE_LIMITS = Object.freeze({ radius: 8, maxRadius: 24, limit: 40, maxLimit: 200 });

// 정수 선택 값을 기본값·범위로 검사한다.
function option(value, fallback, maximum, name) {
    if (value === undefined) return fallback;
    if (!Number.isInteger(value) || value < 1 || value > maximum) throw new RangeError(`${name}는 1~${maximum} 정수여야 합니다.`);
    return value;
}

// 현재 집은 다리·유닛의 주변 배치 가능 칸을 중심에서 가까운 순서로 돌려준다. 집은 것이 없으면 holding=false 와 빈 목록이다.
export function findPlacementCandidates(app, input = {}) {
    if (!input || typeof input !== 'object' || Array.isArray(input)) throw new TypeError('배치 좌표 조회 입력 객체가 필요합니다.');
    const radius = option(input.radius, PLACEMENT_CANDIDATE_LIMITS.radius, PLACEMENT_CANDIDATE_LIMITS.maxRadius, '반경');
    const limit = option(input.limit, PLACEMENT_CANDIDATE_LIMITS.limit, PLACEMENT_CANDIDATE_LIMITS.maxLimit, '후보 수');
    const world = app._campaignWorld, session = world?.session();
    if (!session || !session.loaded) return { holding: false, reason: 'noWorld', candidates: [] };
    const cursor = session.cursor(), drop = session.cursorDropSettings();
    if (drop.lockDepth || !drop.preview) return { holding: false, reason: 'notHolding', candidates: [] };
    const placement = cursor.placement, width = app._layout.logicalWidth, height = app._layout.logicalHeight;
    const type = drop.type >>> 0, typeName = session.core().types[type]?.name ?? null;
    const center = { cellX: Math.floor(drop.x + 0.5), cellY: Math.floor(drop.y + 0.5) };
    const cells = [];
    // 중심 둘레의 정사각 범위를 모은 뒤 거리순으로 판정한다(지도 1~255 칸만).
    for (let dy = -radius; dy <= radius; dy++) for (let dx = -radius; dx <= radius; dx++) {
        const cellX = center.cellX + dx, cellY = center.cellY + dy;
        if (cellX >= 1 && cellX <= 255 && cellY >= 1 && cellY <= 255) cells.push({ cellX, cellY, distance: dx * dx + dy * dy });
    }
    cells.sort((left, right) => left.distance - right.distance || left.cellY - right.cellY || left.cellX - right.cellX);
    const candidates = [], seen = new Set();
    // 칸의 중심에 미리보기 기준점이 오는 마우스 좌표를 계산하고 커서의 순수 판정으로 허용 여부를 읽는다.
    for (const cell of cells) {
        if (candidates.length >= limit) break;
        const x = cell.cellX * 16 - placement.screenOriginX() - placement.hotspotX + Math.trunc(placement.imageWidth / 2);
        const y = cell.cellY * 11 - placement.screenOriginY() - placement.hotspotY + Math.trunc(placement.imageHeight / 2);
        if (x < 0 || y < 0 || x >= width || y >= height) continue;
        const probe = cursor.probePlacement(x, y);
        if (!probe?.legal) continue;
        const key = probe.cellX + ',' + probe.cellY;
        if (seen.has(key)) continue;
        seen.add(key); candidates.push({ cellX: probe.cellX, cellY: probe.cellY, x, y, distance: Math.sqrt(cell.distance) });
    }
    return { holding: true, type, typeName, center, radius, candidates };
}
