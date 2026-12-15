// 같은 요청에서 수집한 Gameplay 전역을 원래 비트 폭으로 읽고 실제 JS 저장소와 비교하기 위한 관측기다.
import { CLIENT_GAMEPLAY_FIELDS, ClientGameplayGlobals } from '../../webpj/www/core/client-gameplay-globals.js';

// 포인터를 숫자로 비교하지 않는 고정 관측 순서·폭·상한이다.
const SCHEMA = Object.freeze([
    ['gameplayFields', 22, 0xffffffffn], ['gameplayAuthority', 2, 1n],
    ['gameplayManaRanges', 4, 0xffffffffn], ['gameplayBattleOptions', 87, 255n],
    ['gameplayPriestTaken', 9, 0xffffffffffffffffn],
]);

// 잘못된 열·폭·판번호·64비트 값을 0이나 JS의 손실 숫자로 대체하지 않는다.
export function parseCppGameplayGlobals(text) {
    if (typeof text !== 'string' || !text.endsWith('\n') || text.includes('\r')) throw new Error('Gameplay 관측 개행 형식 오류');
    const rows = text.slice(0, -1).split('\n').map(line => line.split('\t'));
    if (rows.shift()?.join('\t') !== 'netstorm_gameplay_globals\t1' || rows.length !== SCHEMA.length) throw new Error('Gameplay 관측 판번호/행 수 오류');
    const result = {}; // 손실 없이 검증한 십진 문자열만 보존한다.
    for (const [index, [name, count, maximum]] of SCHEMA.entries()) { // 행 순서와 모든 실제 원소를 검증한다.
        const [key, ...values] = rows[index];
        if (key !== name || values.length !== count || values.some(value => !/^(?:0|[1-9][0-9]*)$/u.test(value) || BigInt(value) > maximum)) throw new Error('Gameplay 관측 행/폭/비트 범위 오류: ' + name);
        result[name] = values;
    }
    return result;
}

// 실제 getter의 DWORD 또는 float 비트를 원래 폭에 맞게 조회한다.
function fieldBits(gameplay, field) {
    const box = gameplay[field.name](), value = field.kind === 'f32' ? box.bits : box.value;
    const minimum = field.kind === 'i32' ? -0x80000000 : 0, maximum = field.kind === 'i32' ? 0x7fffffff : 0xffffffff;
    if (!Number.isInteger(value) || value < minimum || value > maximum) throw new RangeError('Gameplay 실제 원시 필드 범위 오류: ' + field.name);
    return String(value >>> 0);
}

// 같은 현재 물리를 읽으며 시각·난수·SP·캐시 생성이나 게임 상태 변경을 실행하지 않는다.
export function dumpCppGameplayGlobals(gameplay) {
    if (!(gameplay instanceof ClientGameplayGlobals)) throw new TypeError('Gameplay 실제 Client 소유자 필요');
    const mana = gameplay.manaRanges(), deadlines = gameplay.priestTakenDeadlines(), options = gameplay.battleOptionsOwner(); // 현재 장기 배열을 그대로 읽는다.
    if (!(mana instanceof Float32Array) || mana.length !== 4 || !(deadlines instanceof Float64Array) || deadlines.length !== 9 || !(options instanceof Uint8Array) || options.length !== 87) throw new TypeError('Gameplay 실제 관측 배열 폭 오류');
    const manaBits = new DataView(mana.buffer, mana.byteOffset, mana.byteLength), deadlineBits = new DataView(deadlines.buffer, deadlines.byteOffset, deadlines.byteLength);
    const rows = [
        ['netstorm_gameplay_globals', 1], ['gameplayFields', ...CLIENT_GAMEPLAY_FIELDS.map(field => fieldBits(gameplay, field))],
        ['gameplayAuthority', Number(gameplay.authority().server), Number(gameplay.authority().boss)],
        ['gameplayManaRanges', ...Array.from({length: 4}, (_, index) => String(manaBits.getUint32(index * 4, true)))],
        ['gameplayBattleOptions', ...options],
        ['gameplayPriestTaken', ...Array.from({length: 9}, (_, index) => deadlineBits.getBigUint64(index * 8, true).toString())],
    ]; // double은 부동소수 문자열이나 안전 정수로 변환하지 않는다.
    const text = rows.map(row => row.join('\t')).join('\n') + '\n';
    parseCppGameplayGlobals(text); return text;
}
