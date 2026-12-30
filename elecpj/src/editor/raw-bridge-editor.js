// 편집기의 전체/개별 다리 품질·Ctrl 순환을 같은 PATCH 풀/프레임/게임 난수에 적용한다. 화면 갱신은 실제 호출자가 제공한다.
import { bridgeCrackedFrame, bridgeNormalFrame } from '../../../webpj/www/core/bridge-decay.js';

// 선택한 원문 효과만 도달한 위치에서 요구한다. 앞서 쓴 수명 BYTE를 되돌리지 않는다.
function need(hook) { if (typeof hook !== 'function') throw new Error('편집 다리의 실제 효과 미연결'); return hook; }
// 현재 슬롯의 비정렬 프레임 DWORD를 signed 값으로 읽는다.
function frame(raw) { return new DataView(raw.buffer, raw.byteOffset + 36, 4).getInt32(0, true); }

// 생성은 풀/난수를 변경하지 않는다. bridgeType/crackLife는 같은 장기 전역의 현재값 getter다.
export class RawBridgeEditor {
    // 같은 실제 풀·두 전역·게임 난수와 원문 NotifySurface/+88/TYPE 조회 장치다.
    #pool; #bridgeType; #crackLife; #random; #hooks;
    // PATCH 10.78만 받으며 선택되지 않은 하위 효과는 생성 시 요구하지 않는다.
    constructor(pool, bridgeType, crackLife, random, hooks = {}) {
        if (pool?.edition !== 'patch1078') throw new TypeError('편집 다리 명령은 10.78 풀만 지원');
        this.#pool = pool; this.#bridgeType = bridgeType; this.#crackLife = crackLife; this.#random = random; this.#hooks = hooks;
    }
    // iterator1의 선행 증가·free만 건너뛰기·초기 end와 현재 물리 끝의 차이를 보존한다.
    setAll(quality) {
        const pool = this.#pool, end = pool.capacity; let index = 2;
        // 최초 증가도 원문과 같이 free만 제외한다.
        while (index < end && index < pool.capacity && (pool.physical(index)[11] & 1)) index++;
        // callback 뒤 현재 풀/TYPE를 다시 읽으며 최초 end 뒤에는 free 건너뛰기를 추가하지 않는다.
        while (index < pool.capacity) {
            if (pool.physical(index)[10] === need(this.#bridgeType)()) this.#change(index, quality);
            index++;
            // 보관한 iterator 끝 전에서만 원문 free 필터를 적용한다.
            while (index < end && index < pool.capacity && (pool.physical(index)[11] & 1)) index++;
        }
    }
    // 비편집 관문은 SID 접근보다 먼저다. free/dead/owner 필터를 추가하지 않는다.
    setOne(editor, sid, quality) {
        if (!editor) return;
        if (this.#pool.physical(sid)[10] === need(this.#bridgeType)()) this.#change(sid, quality);
    }
    // 수명 쓰기→진단→현재 TYPE 표→프레임 선택→직접 DWORD→실제 표시 갱신 순서다.
    #change(sid, quality) {
        if (!Number.isInteger(quality) || quality < 0 || quality > 0xffffffff) throw new RangeError('편집 다리 품질의 DWORD 범위');
        if (quality > 2) return false;
        let raw = this.#pool.physical(sid);
        const life = quality === 0 ? ((need(this.#crackLife)() * 8 - 8) & 0x78) : 0;
        raw[12] = (raw[12] & 0x87) | life; need(this.#hooks.notifySurface)(sid);
        const current = this.#pool.physical(sid), codes = need(this.#hooks.frames)(current[10]), value = frame(current); let selected = -1;
        if (quality === 0) selected = bridgeCrackedFrame(codes, value, true);
        else if (quality === 1) selected = bridgeNormalFrame(codes, value);
        else {
            if (value < 0 || value >= codes.length) throw new RangeError('편집 다리의 현재 프레임 범위');
            const candidates = []; // 같은 방향/P/Hard의 실제 표 순서 첫256개만 사용한다.
            // 후보가256개가 되어도 나머지 원문 표를 같은 순서로 방문한다.
            for (let index = 0; index < codes.length; index++) if (codes[index].side === codes[value].side && codes[index].variant === 0x50 && (codes[index].flags & 0x40) && candidates.length < 256) candidates.push(index);
            if (candidates.length) selected = candidates[this.#random.next(candidates.length)];
        }
        if (selected === -1) return false;
        raw = this.#pool.physical(sid); new DataView(raw.buffer, raw.byteOffset + 36, 4).setInt32(0, selected, true);
        need(this.#hooks.refresh)(sid); return true;
    }
    // 각20/40 판정에서 flags2와 TYPE를 재조회하되 프레임은 frames getter 전에 보관한다.
    cycle(sid) {
        this.#pool.physical(sid); // sid0도 물리 범위 안이면 마지막 Hard 하위에 전달한다.
        // 다리 객체의 현재 프레임에 지정 플래그가 있는지 판정하는 함수이다.
        const marked = (mask) => {
            if (!sid || !(need(this.#hooks.flags2)(sid) & 4)) return false;
            const raw = this.#pool.physical(sid), value = frame(raw) >>> 0, codes = need(this.#hooks.frames)(raw[10]);
            if (value >= codes.length) throw new RangeError('편집 다리 순환의 현재 프레임 범위');
            return (codes[value].flags & mask) !== 0;
        };
        if (marked(0x20)) { this.#change(sid, 1); return; }
        if (marked(0x40)) { if (!this.#change(sid, 0)) this.#change(sid, 1); return; }
        this.#change(sid, 2);
    }
}
