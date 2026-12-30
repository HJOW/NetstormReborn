// 21차 캠페인 적의 겉모습을 실행 중에 일그러뜨리는 모듈이다: 색 섞기, 크기, 세로 늘임, 물결치는 좌우 흔들림. 그림 파일을 새로 만들지 않고 원래 프레임을 띠로 나눠 다시 그린다.
// 사용: const distortion = new KeepIslandDistortion(core, shapes, (sid) => 겉모습 자료 | null); display.bindDistortion(distortion);
//       그리기 쪽은 of(sid) 로 이번 프레임의 모양을 받고, 프레임마다 invalidate((rect) => renderer.invalidate(rect, 0), 카메라 픽셀, 적 SID 목록) 으로 지난 자리와 새 자리를 다시 그리게 한다.
// 겉모습 자료는 assets/keep-your-island/stages.json 의 tiers[].look 이다: { tint: [R,G,B], mix, scale, stretch, wobble(화소) }. 배율 그리기가 표시 층에도 알려지므로 향상된 에셋에서도 같은 모양이다.
// (2026-12-29 E3057: AGENTS.md 21차 캠페인 추가)
import { findPaletteColor } from '../assets/palette.js';

// 물결 한 띠의 높이(화소), 띠마다 어긋나는 위상, 초당 위상 변화이다.
export const DISTORTION_STRIP = 2;
const WAVE_ROW = 0.35;
const WAVE_SPEED = 5;
// 변환 그리기가 투명으로 다루는 색 번호와 그림이 시작되는 TYPE 번호, 배율 1 의 16.16 값이다.
const TRANSPARENT = 255;
const FIRST_SHAPE_TYPE = 70;
const UNIT = 0x10000;

// 팔레트의 모든 색 번호를 tint 쪽으로 mix 만큼 섞은 뒤 가장 가까운 색 번호로 바꾸는 표를 만든다. 결과가 투명 번호이면 원래 번호를 남긴다.
export function buildTintMap(logical, tint, mix) {
    return Uint8Array.from({ length: 256 }, (_value, index) => {
        const color = logical[index], blend = (channel, shift) => Math.round(((color >>> shift) & 255) * (1 - mix) + channel * mix);
        const found = findPaletteColor(logical, blend(tint[0], 0), blend(tint[1], 8), blend(tint[2], 16));
        return index === TRANSPARENT || found === TRANSPARENT ? index : found;
    });
}

// 크기와 흔들림이 없는 겉모습인지이다. (2026-12-29 E3068)
function isFlat(look) { return look.scale === 1 && look.stretch === 1 && look.wobble === 0; }

// 스테이지 하나의 적 모양을 계산한다. 월드보다 오래 쓰지 않는다.
export class KeepIslandDistortion {
    // 현재 월드 코어, 그림 저장소, 겉모습 조회, 논리 팔레트, 겉모습별 색표, 소유자 색표와 합친 표, 지난 프레임에 그린 사각형이다.
    #core; #shapes; #look; #logical = null; #tints = new Map(); #merged = new Map(); #rects = [];
    // 월드 코어, 그림 저장소, 겉모습 조회 함수를 받아 보관한다.
    constructor(core, shapes, look) { this.#core = core; this.#shapes = shapes; this.#look = look; }

    // 화면 팔레트가 바뀌면 섞은 색표를 새로 만든다.
    setPalette(logical) { this.#logical = logical; this.#tints.clear(); this.#merged.clear(); }

    // 이 객체의 이번 프레임 모양이다. 적이 아니면 null 이다. colors(기본 색표) 는 소유자 색 위에 섞은 색을 얹은 표를 돌려준다.
    of(sid) {
        const look = this.#look(sid); if (!look || !this.#logical) return null;
        const record = this.#core.types[this.#core.pool.slot(sid)[10]];
        // flat 이면 크기와 흔들림이 없어 원래 그리기에 색만 바꾼다(최상위 다리). (2026-12-29 E3068)
        return { flat: isFlat(look), scaleX: Math.round(look.scale * UNIT), scaleY: Math.round(look.scale * look.stretch * UNIT), hotspotX: record.hotspotX, hotspotY: record.hotspotY,
            sway: (row) => Math.round(look.wobble * Math.sin(this.#core.processState.now * WAVE_SPEED + sid + row * WAVE_ROW)), colors: (base) => this.#colors(look, base) };
    }

    // 원래 자리보다 넘칠 수 있는 화소 수이다. 수집기가 일부만 겹친 다시 그리기에서도 적을 빠뜨리지 않게 한다. 적이 아니면 0 이다.
    margin(sid) {
        const look = this.#look(sid); if (!look || isFlat(look)) return 0;
        const rect = this.#rect(sid, look, { x: 0, y: 0 }); return Math.max(rect.right - rect.left, rect.bottom - rect.top);
    }

    // 지난 프레임에 그린 자리와 이번에 그릴 자리를 모두 다시 그리게 한다.
    invalidate(send, camera, sids) {
        this.#rects.forEach(send); this.#rects = [];
        // 살아 있는 적마다 그림자까지 포함한 사각형을 계산한다.
        for (const sid of sids) { const look = this.#look(sid); if (!look) continue; const rect = this.#rect(sid, look, camera); this.#rects.push(rect); send(rect); }
    }

    // 본체와 그림자 프레임을 배율과 흔들림만큼 넓힌 화면 사각형이다.
    #rect(sid, look, camera) {
        const raw = this.#core.pool.slot(sid), view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength), type = raw[10], record = this.#core.types[type];
        const x = view.getInt16(22, true) - camera.x, y = view.getInt16(24, true) - camera.y, frame = view.getUint32(36, true), frames = this.#shapes.blocks[type - FIRST_SHAPE_TYPE].frames;
        const wide = look.scale, tall = look.scale * look.stretch, sway = Math.ceil(look.wobble) + 1, bounds = { left: x, top: y, right: x + 1, bottom: y + 1 };
        // 본체와 (있으면) 그림자 레이어의 프레임을 합친다.
        for (const index of [frame, frame + this.#core.shapes[type].frameCount]) {
            const rect = frames[index]?.rect; if (!rect || frames[index].special) continue;
            bounds.left = Math.min(bounds.left, Math.floor(x + (rect.left - record.hotspotX) * wide) - sway); bounds.right = Math.max(bounds.right, Math.ceil(x + (rect.right + 1 - record.hotspotX) * wide) + sway + 1);
            bounds.top = Math.min(bounds.top, Math.floor(y + (rect.top - record.hotspotY) * tall) - 1); bounds.bottom = Math.max(bounds.bottom, Math.ceil(y + (rect.bottom + 1 - record.hotspotY) * tall) + 2);
        }
        return bounds;
    }

    // 겉모습의 섞은 색표를 소유자 색표(없으면 null) 뒤에 이어 붙인 표이다. 같은 입력은 한 번만 만든다.
    #colors(look, base) {
        let tint = this.#tints.get(look); if (!tint) { tint = buildTintMap(this.#logical, look.tint, look.mix); this.#tints.set(look, tint); }
        if (!base) return tint;
        let merged = this.#merged.get(look); if (!merged) { merged = new Map(); this.#merged.set(look, merged); }
        if (!merged.has(base)) merged.set(base, Uint8Array.from({ length: 256 }, (_value, index) => tint[base[index]]));
        return merged.get(base);
    }
}
