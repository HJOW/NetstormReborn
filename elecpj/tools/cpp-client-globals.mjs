// 관측 실행본의 Client 장기 지형/SP TSV와 같은 항목을 실제 JS 저장소에서 읽는다.
import { ClientGameplayGlobals } from '../../webpj/www/core/client-gameplay-globals.js';
import { ScrambledSpStore } from '../../webpj/www/core/sp-store.js';

// 행별 값 수와 원문 정수 범위다. NULL 캐시는 terrainVariants의 별도 길이 규칙으로 검사한다.
const SCHEMA = Object.freeze([
    ['terrainStamp', 5, [-2147483648, 4294967295]],
    ['terrainVariants', null, [-2147483648, 2147483647]],
    ['terrainBitmap', 2, [0, 4294967295]],
    ['terrainClassified', 255, [0, 255]],
    ['spPhysical', 4, [-2147483648, 4294967295]],
    ['spPermutation', 32, [-32768, 32767]],
    ['spPools', 288, [0, 4294967295]],
]);

// 판번호·순서·폭·정수 범위를 검사한다. 손상 자료를 정상 배열이나 빈 캐시로 바꾸지 않는다.
export function parseCppClientGlobals(text) {
    if (typeof text !== 'string' || !text.endsWith('\n') || text.includes('\r')) throw new Error('Client 전역 TSV 줄 형식 오류');
    const rows = text.slice(0, -1).split('\n').map(line => line.split('\t')); // 마지막 LF만 제거해 빈 중간 행도 검증한다.
    if (rows.length !== SCHEMA.length + 1 || rows[0].join('\t') !== 'netstorm_client_globals\t1') throw new Error('Client 전역 TSV 판번호/행 수 오류');
    const result = {}; // 검증된 독립 숫자 배열만 반환한다.
    // 고정 스키마 순서를 따라 중복·누락·미지 행과 잘못된 폭을 모두 거부한다.
    for (const [index, [name, width, [minimum, maximum]]] of SCHEMA.entries()) {
        const [key, ...values] = rows[index + 1]; // 현재 행의 원문 토큰이다.
        if (key !== name || (width !== null && values.length !== width)) throw new Error('Client 전역 TSV 행/폭 오류: ' + name);
        if (values.some(value => !/^(?:0|-?[1-9][0-9]*)$/u.test(value) || !Number.isSafeInteger(Number(value)) || Number(value) < minimum || Number(value) > maximum)) throw new Error('Client 전역 TSV 정수 범위 오류: ' + name);
        result[name] = values.map(Number);
    }
    const variants = result.terrainVariants, physical = result.spPhysical; // NULL 여부와 원문 bool만 제한한다.
    if (!((variants[0] === 0 && variants.length === 1) || (variants[0] === 1 && variants.length === 100))) throw new Error('Client 전역 TSV 캐시 길이 오류');
    if (![physical[0], physical[3]].every(value => value === 0 || value === 1) || physical[1] < 0 || physical[2] > 2147483647
        || result.terrainStamp.slice(0, 3).some(value => value < 0) || result.terrainStamp[3] > 2147483647 || result.terrainStamp[4] < 0 || result.terrainStamp[4] > 255) throw new Error('Client 전역 TSV 필드 범위 오류');
    return result;
}

// 같은 실제 Client 전역을 조회한다. SP Get·난수·시각·캐시 생성기는 호출하지 않는다.
export function dumpCppComparableClientGlobals(gameplay, sp) {
    if (!(gameplay instanceof ClientGameplayGlobals) || !(sp instanceof ScrambledSpStore)) throw new TypeError('실제 Client 지형/SP 소유자 누락');
    const stamp = gameplay.terrainStamp(), bitmap = gameplay.terrainBitmaps(); // 생성자에서 확보한 같은 장기 객체다.
    const rows = [
        ['netstorm_client_globals', 1],
        ['terrainStamp', stamp.islandType, stamp.edgeType, stamp.fringeType, stamp.noRegion, stamp.fringePrefixFlags],
        ['terrainVariants', stamp.variants === null ? 0 : 1, ...(stamp.variants ?? [])],
        ['terrainBitmap', bitmap.initialized, bitmap.fringeType],
        ['terrainClassified', ...bitmap.classified],
        ['spPhysical', Number(sp.initialized), sp.offset, sp.trackingOffset, Number(sp.firstPoolReady)],
        ['spPermutation', ...sp.permutation()],
        ['spPools', ...sp.pools()],
    ]; // 모든 실제 물리 원소를 생략·해시화 없이 보존한다.
    const text = rows.map(row => row.join('\t')).join('\n') + '\n'; // C++ 관측기와 같은 십진 TSV다.
    parseCppClientGlobals(text); // 잘못된 JS 상태를 비교 가능한 정상 덤프로 발행하지 않는다.
    return text;
}
