// 메시지 본문을 게임의 안내 창 해석기로 그려 캔버스로 준다. 게임 화면·입력·현재 안내 창은 바꾸지 않는다.
// 사용: const canvas = tellPreview(document, { gameData, resources }, 본문); 창이 생기지 않는 본문이면 null이다.
// (2027-01-01 WB04-E3095, WB-PANEL-4)
import { buildRgbaLookup } from '../assets/palette.js';
import { IndexedSurface } from '../render/indexed-surface.js';
import { convertIndexedToRgba } from '../render/presenter.js';
import { createTellWindow } from './tell-window.js';

const SCREEN = Object.freeze({ width: 640, height: 480 }); // 원본의 가장 작은 화면이다. 안내 창은 이보다 크지 않다.

// 본문 하나를 그린다. 본문의 스크립트 명령은 실행하지 않는다.
export function tellPreview(document, { gameData, resources }, body) {
    if (!body.trim()) return null;
    const { window } = createTellWindow({ gameData, resources, name: 'ScenarioPreview', rawBody: body, screen: SCREEN, onUnsupported: () => {} }); if (!window) return null;
    try {
        const surface = new IndexedSurface(SCREEN.width, SCREEN.height), canvas = document.createElement('canvas'), bounds = window.bounds(); window.draw(surface);
        const left = Math.max(0, bounds.left), top = Math.max(0, bounds.top); canvas.width = Math.min(SCREEN.width, bounds.right) - left; canvas.height = Math.min(SCREEN.height, bounds.bottom) - top; if (canvas.width <= 0 || canvas.height <= 0) return null;
        const pixels = new ImageData(SCREEN.width, SCREEN.height); convertIndexedToRgba(surface.pixels, buildRgbaLookup(resources.palette.rgb), new Uint32Array(pixels.data.buffer));
        canvas.getContext('2d').putImageData(pixels, -left, -top); return canvas;
    } finally { window.close(); }
}
