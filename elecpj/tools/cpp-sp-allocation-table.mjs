// 최초 SP 할당의 실제 입력과 직후 물리를 검증해 같은 실행 재생에 제공한다.
// 사용: parseCppSpAllocation(원문, 같은 실행의 시각 기록 바이트).
import { parseCppTimeTape } from './cpp-time-tape.mjs';

// 시각을 새로 소비하지 않고 이미 기록된 지정 위치 이전의 마지막 Unix 초를 찾는다.
function unixBefore(segments, offset) {
    let consumed = 0, last = null;
    for (const row of segments) { // 압축된 반복을 펼치지 않고 원래 호출 순서를 보존한다.
        const width = row.second ? 2 : 1, take = Math.min(offset - consumed, row.count * width);
        if (take <= 0) break;
        if (row.first.kind === 2) last = row.first.value;
        if (take >= 2 && row.second?.kind === 2) last = row.second.value;
        if (take > 2 && take % 2 && row.first.kind === 2) last = row.first.value;
        consumed += take;
    }
    if (consumed !== offset || last === null) throw new Error('SP 할당 이전 시각 기록 누락');
    return last;
}

// 32개의 36바이트 원문, 같은 실행의 시각 위치와 실제 초기 배열을 교차 검증한다.
export function parseCppSpAllocation(text, timeBytes) {
    if (typeof text !== 'string') throw new TypeError('SP 할당 관측 원문이 필요합니다.');
    const lines = text.replaceAll('\r\n', '\n').split('\n');
    if (lines.pop() !== '' || lines.shift() !== 'netstorm_sp_allocation\t1' || lines.pop() !== 'end\t32\t1' || lines.length !== 35) throw new Error('SP 할당 머리·마감·행 수 오류');
    const time = parseCppTimeTape(timeBytes), allocations = [];
    let offset = null;
    for (let index = 0; index < 32; index++) { // 최초 실제 할당 순서와 크기를 확인한다.
        const cells = lines[index].split('\t');
        if (cells.length !== 4 || cells[0] !== 'allocation' || cells[1] !== String(index) || !/^(0|[1-9][0-9]*)$/u.test(cells[2]) || !/^[0-9a-f]{72}$/u.test(cells[3])) throw new Error('SP 할당 행 형식 오류');
        const current = Number(cells[2]);
        if (!Number.isSafeInteger(current) || current > time.calls || (offset !== null && offset !== current)) throw new Error('SP 할당 시각 위치 오류');
        offset = current; allocations.push(Buffer.from(cells[3], 'hex'));
    }
    const initial = lines[32].split('\t'), permutation = lines[33].split('\t'), pools = lines[34].split('\t');
    if (initial.length !== 9 || initial[0] !== 'initial' || initial[1] !== String(offset) || initial[2] !== '1' || initial[5] !== '1' || initial.slice(3).some(value => !/^(0|[1-9][0-9]*)$/u.test(value) || Number(value) > 0xffffffff)) throw new Error('SP 초기 물리 형식 오류');
    if (permutation.length !== 33 || permutation[0] !== 'permutation' || permutation.slice(1).some((value, index) => value !== String(index))) throw new Error('SP 초기 순열 오류');
    if (pools.length !== 289 || pools[0] !== 'pools') throw new Error('SP 초기 배열 크기 오류');
    const words = pools.slice(1).map((value, index) => { // 결과를 할당 입력으로 역산하지 않고 실제 입력과 직후 물리를 확인한다.
        if (!/^(0|[1-9][0-9]*)$/u.test(value) || Number(value) > 0xffffffff || Number(value) !== allocations[Math.floor(index / 9)].readUInt32LE((index % 9) * 4)) throw new Error('SP 초기 배열과 실제 할당 입력 불일치');
        return Number(value);
    });
    const values = initial.slice(1).map(Number);
    if (values[2] >= 100 || values[2] !== values[3]) throw new Error('SP 초기 offset 오류');
    return { allocations, words, offset: values[2], tracking: values[3], game: values[5], crt: values[6], mode: values[7], timeOffset: offset, unixSeconds: unixBefore(time.segments, offset) };
}
