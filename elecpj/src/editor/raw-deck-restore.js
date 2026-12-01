// 편집 Fort 덱의 Open·네 필드 복원·전체 덱 생성을 같은352BYTE와 공유 게임 난수에 적용한다.
import { RawDeckDraw, PRODUCTION_DECK_BYTES } from '../../../webpj/www/core/raw-deck-draw.js';

// Deck.cpp의 실제 진단 줄이며 복귀하면 callback이 바꾼 현재 메모리에서 계속한다.
export const DeckRestoreAssertion = Object.freeze({ TypeTruncated: 0x2d, ChanceTruncated: 0x2e, PowerTruncated: 0x2f, RemainingTruncated: 0x30, FullDuplicate: 0x64, FullCapacity: 0x66, RestoredDuplicate: 0x6f, RestoredCapacity: 0x71 });
// 현재 개수·찬스 합·남은 선택 횟수 DWORD의 물리 위치다.
const COUNT = 332, CHANCE = 336, REMAINING = 340;

// 실제 할당만 검사하며66개 초과 진단을 사전 거부로 바꾸지 않는다.
function check(deck) { if (!(deck instanceof Uint8Array) || deck.length !== PRODUCTION_DECK_BYTES) throw new RangeError('Deck 복원의 실제352BYTE 누락'); }
// 선택된 하위 장치만 요구하고 앞선 BYTE/전역 쓰기는 보존한다.
function need(hooks, name, ...args) { if (typeof hooks?.[name] !== 'function') throw new Error('Deck 복원 장치 미연결: ' + name); return hooks[name](...args); }
// 현재 DWORD를 정렬과 무관하게 읽으며 범위 밖0을 합성하지 않는다.
function read(deck, offset) { return new DataView(deck.buffer, deck.byteOffset, deck.byteLength).getUint32(offset, true); }
// 현재 지정 DWORD만 쓰며 이웃 항목과 seed/open은 보존한다.
function put(deck, offset, value) { new DataView(deck.buffer, deck.byteOffset, deck.byteLength).setUint32(offset, value, true); }
// 중복 순회의 실제 BYTE 주소에서만 물리 한계를 거부한다.
function byte(deck, offset) { if (offset >= deck.length) throw new RangeError('Deck 복원 항목 실제물리범위'); return deck[offset]; }

// 두 추가 부모의 공통 몸체다. 인자DWORD는 고정하며 현재 count/집계는 각 원문 위치에서 다시 읽는다.
function append(deck, type, chance, power, remaining, restored, hooks) {
    check(deck); let index = 0;
    if ((read(deck, COUNT) | 0) > 0) {
        do { // 진단 뒤에도 같은 이동한 항목 주소와 현재 signed count로 순회한다.
            if (byte(deck, index * 5) === type) need(hooks, 'assertion', restored ? DeckRestoreAssertion.RestoredDuplicate : DeckRestoreAssertion.FullDuplicate);
            index++;
        } while (index < (read(deck, COUNT) | 0));
    }
    if ((read(deck, COUNT) | 0) >= 66) need(hooks, 'assertion', restored ? DeckRestoreAssertion.RestoredCapacity : DeckRestoreAssertion.FullCapacity);
    const count = read(deck, COUNT) | 0, offset = count * 5;
    if (count < 0 || offset + 5 > deck.length) throw new RangeError('Deck 복원 다음Entry 실제물리범위');
    deck[offset + 2] = power; deck[offset] = type; deck[offset + 1] = chance; deck[offset + 3] = remaining; deck[offset + 4] = 0;
    if (deck[offset] !== type) need(hooks, 'assertion', DeckRestoreAssertion.TypeTruncated);
    if (deck[offset + 1] !== chance) need(hooks, 'assertion', DeckRestoreAssertion.ChanceTruncated);
    if ((((deck[offset + 2] << 24) >> 24) >>> 0) !== power) need(hooks, 'assertion', DeckRestoreAssertion.PowerTruncated);
    if (deck[offset + 3] !== remaining) need(hooks, 'assertion', DeckRestoreAssertion.RemainingTruncated);
    const sum = (read(deck, CHANCE) + chance) >>> 0, next = (read(deck, COUNT) + 1) >>> 0;
    put(deck, CHANCE, sum); put(deck, COUNT, next);
}

// 기존 원본 Open 몸체를 재사용하며 비영 seed는 공유 난수를 소비하지 않는다.
export function openRestoredDeck(deck, random, seed) { check(deck); new RawDeckDraw(deck, random).open(seed >>> 0); }
// 저장 네DWORD를 미리BYTE로 자르지 않고 원본 진단과 부분 쓰기를 보존한다.
export function appendRestoredDeckEntry(deck, type, chance, power, remaining, hooks = {}) { append(deck, type >>> 0, chance >>> 0, power >>> 0, remaining >>> 0, true, hooks); }

// globals의 typeCount/nuggetType/geyserType은 현재값 getter를 지원한다. TYPE 두 조회와 난수 소비 순서를 보존한다.
export function loadFullDeck(deck, random, globals, hooks = {}) {
    check(deck); put(deck, COUNT, 0); put(deck, CHANCE, 0); put(deck, REMAINING, 0); let index = 0;
    if ((globals.typeCount | 0) <= 0) return;
    do { // 최초 양수 판정 뒤 count가 변해도 현재 한TYPE 처리는 끝낸다.
        const type = index >>> 0, first = need(hooks, 'type', type); let include = true;
        if (first.group === 10) { const second = need(hooks, 'type', type); if (!(second.flags2 & 0x100) && type !== (globals.nuggetType >>> 0) && type !== (globals.geyserType >>> 0)) include = false; }
        if (include) append(deck, type, random.next(5) >>> 0, 1, 255, false, hooks);
        index = (index + 1) | 0;
    } while (index < (globals.typeCount | 0));
}

// 세 전역은 같은 실제 {value} 참조다. 모드1→현재owner 덱→전체본문→생산dirty1이며 실패 뒤 store는 생략한다.
export function getFullDeckCommand(fullDeck, templateOwner, productionDirty, deck, random, globals, hooks = {}) {
    fullDeck.value = 1;
    const current = need({ deck }, 'deck', templateOwner.value);
    loadFullDeck(current, random, globals, hooks); productionDirty.value = 1;
}
