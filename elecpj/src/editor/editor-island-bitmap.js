// 섬 미리보기의 실제 SHP0·Context/Growth/Bitmap을 조립한다. 결과는 행 우선 8비트 팔레트 인덱스다.
import { RawTerrainContext } from '../../../webpj/www/core/raw-terrain-context.js';
import { RawTerrainGrowth } from '../../../webpj/www/core/raw-terrain-growth.js';
import { RawTerrainBitmap } from '../../../webpj/www/core/raw-terrain-bitmap.js';
import { GameRandom } from '../../../webpj/www/core/random.js';
import { drawShape } from '../../../webpj/www/render/vfx-draw.js';

// 현재 TYPE의 첫 SHP 프레임을 원문 200×200 버퍼에 그린다. 투명 255와 bitmap의 빈 0은 구별한다.
export function readEditorIslandTexture(assets, type) {
    const asset = assets.types()[type - 70]; // 실제 로딩 순서의 TYPE만 사용하며 다른 프레임으로 대체하지 않는다.
    if (!Number.isInteger(type) || type < 70 || !asset) throw new RangeError('섬 bitmap 현재 texture TYPE 범위');
    const header = assets.shapes.squidMetrics(asset.block, 0), pixels = new Uint8Array(40000).fill(255); // 원문 texture의 고정 stride는 200이다.
    if (drawShape(pixels, 200, 200, assets.shapes, asset.block, 0, header.hotspotX, header.hotspotY, { left: 0, top: 0, right: 199, bottom: 199 }) !== 0) throw new Error('섬 bitmap의 실제 SHP0 출력 실패');
    return { width: header.width, height: header.height, pixels };
}

// 별도 context와 owner×4323 로컬 난수로 현재 청크를 그린다. Client의 최초 분류 캐시만 빌리고 공유 게임 난수는 소비하지 않는다.
export function buildEditorIslandBitmap(assets, chunks, owner, bounds, globals, state, green) {
    if (![bounds.left, bounds.top, bounds.right, bounds.bottom].every(Number.isInteger) || bounds.left < 0 || bounds.top < 0 || bounds.right > 16 || bounds.bottom > 16 || bounds.left > bounds.right || bounds.top > bounds.bottom) throw new RangeError('섬 bitmap의 유효 청크 bounds');
    const context = new RawTerrainContext('patch1078', owner, globals.noRegion, bounds, globals, () => { throw new Error('섬 bitmap 원문 context 진단'); }); // 월드의 context/문자 지도를 공유하지 않는다.
    new RawTerrainGrowth(context, chunks, globals).runNormal(); context.markEdges(0x78, 0x3d);
    const random = new GameRandom(Math.imul(owner, 0x10e3) >>> 0); // 호출마다 같은 owner에서 시작하는 원문 로컬 시드다.
    const island = { get value() { return globals.islandType; } }; // texture 조회 시점의 현재 지면 TYPE을 읽는다.
    return new RawTerrainBitmap(state, island, { green, texture: (type) => readEditorIslandTexture(assets, type) }).render(context.codes, (bounds.right - bounds.left) * 16, (bounds.bottom - bounds.top) * 16, random);
}
