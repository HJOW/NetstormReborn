// 같은 Template의 Deck 반환stream·실제 덱·현재 변환표로 원본004bf190의 읽기 순서를 실행한다.

// 실제 Template.cpp 진단 줄이며 callback 복귀 뒤에도 고정slot/반환값은 유지한다.
export const FortDeckLoadAssertion = Object.freeze({ MissingTemplate: 0x4d6, MissingDeck: 0x4d8 });

// 선택된 실제 장치만 요구하며 앞선 Select/초기화/직접읽기의 부분효과를 보존한다.
function need(hooks, name, ...args) { if (typeof hooks?.[name] !== 'function') throw new Error('Fort Deck 읽기 장치 미연결: ' + name); return hooks[name](...args); }
// 같은 MemStream 필드의 현재 DWORD를 실제 물리범위에서 읽는다.
function read(bytes, offset) { return new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).getUint32(offset, true); }
// 현재 pos DWORD만 쓰고 data/end/capacity는 바꾸지 않는다.
function position(fields, value) { new DataView(fields.buffer, fields.byteOffset, fields.byteLength).setUint32(4, value, true); }
// 논리end를 검사하지 않고 실제 현재 버퍼의 물리끝에서만 거부한다.
function byte(bytes, offset) { if (!(bytes instanceof Uint8Array) || offset >= bytes.length) throw new RangeError('Fort Deck 직접BYTE의 실제물리범위'); return bytes[offset]; }
// 같은 현재 깊이에 먼저 쓰고 선택형 소비자에는 그 값을 전달한다.
function depth(globals, hooks, value) { globals.loadingDepth = value >>> 0; if (hooks.loadingDepthChanged) hooks.loadingDepthChanged(value >>> 0); }

// globals는 loadingDepth/conversion/fullDeck의 현재 getter/setter다. access는 같은16BYTE필드와 buffer(token) 장치를 동기로 빌린다.
export function loadFortDeck(slot, globals, hooks) {
    slot |= 0; depth(globals, hooks, (globals.loadingDepth + 1) >>> 0);
    if (!need(hooks, 'manager', slot)) need(hooks, 'assertion', FortDeckLoadAssertion.MissingTemplate);
    const owner = slot >= 1 && slot <= 8 ? slot >>> 0 : 0, deck = need(hooks, 'deck', owner);
    if (!deck) need(hooks, 'assertion', FortDeckLoadAssertion.MissingDeck);
    const manager = need(hooks, 'manager', slot), stream = need(hooks, 'select', manager, 'Deck', 1);
    need(hooks, 'clear', deck); need(hooks, 'open', deck, 0);
    if (globals.fullDeck) need(hooks, 'full', deck);
    else {
        let present = false; // Select 후 Clear/Open이 바꾼 같은 stream의 현재data/end를 확인한다.
        need(hooks, 'access', stream, (fields) => { present = read(fields, 0) !== 0 && read(fields, 8) !== 0; });
        if (present) {
            need(hooks, 'prepareTypeNames', slot); let count = 0;
            need(hooks, 'access', stream, (fields, memory) => { const at = read(fields, 4), bytes = need(memory, 'buffer', read(fields, 0)); count = byte(bytes, at); position(fields, (at + 1) >>> 0); });
            for (let index = 0; index < count; index++) { // 최초 countBYTE와 반환stream/덱을 유지하며 각 반복의 data/pos/변환표는 현재값이다.
                const entry = [0, 0, 0, 0]; // 네 입력은 BYTE를 DWORD로 영확장하며 power도 signed로 바꾸지 않는다.
                need(hooks, 'access', stream, (fields, memory) => {
                    const at = read(fields, 4), bytes = need(memory, 'buffer', read(fields, 0));
                    entry[0] = byte(bytes, at); position(fields, (at + 1) >>> 0);
                    if (entry[0] < 0xf6 && globals.conversion) entry[0] = byte(need(hooks, 'conversionBuffer', globals.conversion), entry[0]);
                    for (let field = 1; field < 4; field++) { // 한항목의 처음 data/pos로 나머지BYTE를 읽고 pos를 순서대로 쓴다.
                        entry[field] = byte(bytes, (at + field) >>> 0); position(fields, (at + field + 1) >>> 0);
                    }
                });
                if (entry[0]) need(hooks, 'append', deck, ...entry);
            }
            if (globals.conversion) need(hooks, 'releaseConversion', globals.conversion);
            globals.conversion = 0; need(hooks, 'refresh', owner);
        }
    }
    depth(globals, hooks, (globals.loadingDepth - 1) >>> 0);
}

// 본문 실패의 현재깊이를 별도 예외cleanup에서 한번만 감소시킨다. 정상종료에 중복적용하지 않는다.
export function unwindFortDeckLoad(globals, hooks) { depth(globals, hooks, (globals.loadingDepth - 1) >>> 0); }
