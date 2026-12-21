// 실제 Client의 생산 Deck 블록(Player+68의 352바이트)을 C++ 독립 관측 형식으로 읽고 검증한다.
// 사용: dumpCppProductionDeck(storage) → 텍스트, parseCppProductionDeck(텍스트) → 블록 행.
// (2026-12-22 WB EL-9-75: 전체 Session 덤프에 없는 Deck을 같은 입력 재생에 넣기 위해 추가)

// Deck 블록 하나의 바이트 수다(원문 352바이트).
const DECK_BYTES = 352;

// 정규 unsigned 십진수와 명시된 최대값만 허용한다.
function unsigned(value, max) {
    return typeof value === 'string' && /^(?:0|[1-9][0-9]*)$/u.test(value) && value.length <= 10 && Number(value) <= max;
}

// 헤더·블록 수·토큰 오름차순·352바이트 hex를 모두 검증하고 `block` 행 배열을 돌려준다.
export function parseCppProductionDeck(text) {
    if (typeof text !== 'string' || !text.endsWith('\n') || text.includes('\r')) throw new Error('생산 Deck 원문 개행 오류');
    const rows = text.slice(0, -1).split('\n').map(row => row.split('\t'));
    if (rows.length < 2 || rows[0].join('\t') !== 'netstorm_production_deck\t1' || rows[1].length !== 2 || rows[1][0] !== 'blocks' || !unsigned(rows[1][1], 4096)) throw new Error('생산 Deck 판번호/블록 수 오류');
    if (rows.length !== 2 + Number(rows[1][1])) throw new Error('생산 Deck 블록 행 수 오류');
    let previous = -1;
    for (const row of rows.slice(2)) {
        if (row.length !== 3 || row[0] !== 'block' || !unsigned(row[1], 0xffffffff) || Number(row[1]) <= previous || !new RegExp(`^(?:[0-9a-f]{2}){${DECK_BYTES}}$`, 'u').test(row[2])) throw new Error('생산 Deck 블록 물리 오류');
        previous = Number(row[1]);
    }
    return rows.slice(2);
}

// 저장소의 살아 있는 모든 Deck 블록을 토큰 오름차순으로 복사 없이 읽는다. 토큰은 첫 주소에서 352씩 증가해 할당되므로 후보를 순서대로 조회하며(저장소 소유자를 바꾸지 않는다), Player 기록이 가리키지 않는 블록도 C++처럼 포함한다.
export function dumpCppProductionDeck(storage, firstToken = 0x30000000, candidates = 512) {
    if (typeof storage?.bytes !== 'function' || typeof storage?.has !== 'function') throw new TypeError('생산 Deck 관측의 실제 저장소 필요');
    const tokens = [];
    for (let index = 0; index < candidates; index += 1) { const token = firstToken + index * DECK_BYTES; if (storage.has(token)) tokens.push(token); }
    const rows = [['netstorm_production_deck', 1], ['blocks', tokens.length]];
    for (const token of tokens) {
        const bytes = storage.bytes(token);
        if (bytes.length !== DECK_BYTES) throw new RangeError('생산 Deck 블록 크기 오류');
        rows.push(['block', token, Buffer.from(bytes).toString('hex')]);
    }
    const text = rows.map(row => row.join('\t')).join('\n') + '\n';
    parseCppProductionDeck(text); return text;
}

// Deck 블록의 항목 폭·최대 항목 수와 개수/가중합 등 고정 필드의 시작 위치다(원문: 5바이트 항목 66개, +0x14c 개수 DWORD부터 +0x160까지).
const ENTRY_BYTES = 5, MAX_ENTRIES = 66, COUNT_AT = 0x14c, FIELDS_END = 0x160;

// 블록에서 의미가 있는 바이트(현재 개수만큼의 항목과 +0x14c~+0x15f 고정 필드)만 true로 표시한다. 나머지는 할당 직후의 힙 잔여 바이트이며 호출자가 쓰기 전에는 읽히지 않는다.
function liveMask(expectedHex) {
    const count = Buffer.from(expectedHex.slice(COUNT_AT * 2, COUNT_AT * 2 + 8), 'hex').readInt32LE(0);
    if (count < 0 || count > MAX_ENTRIES) throw new RangeError('생산 Deck 개수 범위 오류');
    const mask = new Array(DECK_BYTES).fill(false);
    for (let offset = 0; offset < count * ENTRY_BYTES; offset += 1) mask[offset] = true;
    for (let offset = COUNT_AT; offset < FIELDS_END; offset += 1) mask[offset] = true;
    return mask;
}

// 같은 요청의 C++ 원문과 현재 JS 저장소를 블록·바이트 단위로 비교한다. 의미 있는 바이트(`liveMask`)의 차이는 count/examples로, 할당 직후 힙 잔여 구간의 차이는 숨기지 않고 residue로 따로 센다.
export function compareCppProductionDeckObservations(app, client, label) {
    if (label !== 'begin' && label !== 'settled') throw new RangeError('생산 Deck 관측 시점 오류');
    if (client.productionDeck == null) return null; // 관측하지 않은 이전 기록은 합성하지 않는다.
    const expectedText = client.productionDeck[label]?.text;
    if (typeof expectedText !== 'string') throw new TypeError('생산 Deck 관측 원문 누락');
    const players = app?._clientPlayers;
    if (!players?.productionDeckMemory) throw new TypeError('실제 Deck 소유자 누락');
    const observe = () => dumpCppProductionDeck(players.productionDeckMemory()); // 실제 소유자를 읽기만 한다.
    const actualText = observe(); if (observe() !== actualText) throw new Error('생산 Deck 반복 관측 변경');
    const expected = parseCppProductionDeck(expectedText), actual = parseCppProductionDeck(actualText), examples = [];
    let count = Math.abs(expected.length - actual.length), residue = 0;
    if (count) examples.push({ field: 'blocks', expected: expected.length, actual: actual.length });
    for (let block = 0; block < Math.min(expected.length, actual.length); block += 1) {
        if (expected[block][1] !== actual[block][1]) { count += 1; if (examples.length < 32) examples.push({ block, field: 'token', expected: expected[block][1], actual: actual[block][1] }); }
        const mask = liveMask(expected[block][2]);
        for (let offset = 0; offset < DECK_BYTES; offset += 1) { // 352바이트를 모두 비교한다.
            const wanted = expected[block][2].slice(offset * 2, offset * 2 + 2), got = actual[block][2].slice(offset * 2, offset * 2 + 2);
            if (wanted === got) continue;
            if (!mask[offset]) { residue += 1; continue; }
            count += 1; if (examples.length < 32) examples.push({ block, offset, expected: wanted, actual: got });
        }
    }
    return { count, examples, residue };
}
