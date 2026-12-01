// 원본004bc950의 같은 CRT 소비·초기화·재시도·실패 DWORD를 보존한다. 별도 난수 상태를 만들지 않는다.

// 원본의 버림 횟수·재시도·후보 비트 수·최종 마스크·허용 최솟값이다.
const WARMUP = 100, ATTEMPTS = 16, BITS = 32, MASK = 0x07ffffff, MINIMUM = 64;
// 재시도 소진의 원본 level9 로그 본문이다. 파일/콘솔 장치가 그대로 기록한다.
const EXPIRED = 'Expired retry count in generateSubId()\n';

// 선택된 실제 장치에서만 실패하며 앞선 플래그/CRT 효과를 되돌리지 않는다.
function need(hooks, name, ...args) { if (typeof hooks[name] !== 'function') throw new Error('Subscriber ID 실제 장치 미연결: ' + name); return hooks[name](...args); }

// globals.initialized는 Client의 현재 DWORD getter/setter다. 이미 고른 최초 시드 경로는 callback 뒤에도 끝까지 수행한다.
export function generateSubscriberId(globals, hooks) {
    if (!globals.initialized) {
        const seconds = need(hooks, 'time32') >>> 0, ticks = need(hooks, 'clock') >>> 0;
        need(hooks, 'seed', (seconds ^ ticks) >>> 0); globals.initialized = (globals.initialized + 1) >>> 0;
    }
    for (let discarded = 0; discarded < WARMUP; discarded++) need(hooks, 'next'); // 함수마다100회만 소비하며 재시도마다 반복하지 않는다.
    let result = 0xffffffff;
    for (let attempt = 0; attempt < ATTEMPTS; attempt++) { // 후보마다 독립32비트를 높은 비트부터 채운다.
        let candidate = 0;
        for (let remaining = BITS; remaining; remaining--) { // signed idiv100 나머지를 비교하며 rand를15비트로 제한하지 않는다.
            const value = need(hooks, 'next') | 0; if (value % 100 < 50) candidate |= 1 << (remaining - 1);
        }
        candidate &= MASK;
        if (candidate > MINIMUM) { result = candidate; if (result !== 0xffffffff) return result; break; }
    }
    need(hooks, 'expired', 9, EXPIRED); return result;
}

// 호출자보다 오래 사는 실제 CrtRandom을 그대로 빌린다. 시각/로그 장치는 보존한다.
export function bindSubscriberIdCrtRandom(crt, hooks) { return { ...hooks, seed: (value) => crt.setState(value), next: () => crt.next() | 0 }; }
