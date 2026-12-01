// 기존 Fort의 덱 읽기를 같은 실제 Session owner의 Template·Player·Deck·변환표·난수에 연결한다.
import { nuggetTypeNow } from '../../../webpj/www/core/raw-carrier-arrival.js';
import { appendRestoredDeckEntry, loadFullDeck, openRestoredDeck } from './raw-deck-restore.js';
import { loadFortDeck, unwindFortDeckLoad } from './raw-fort-deck-load.js';

// 내부 Session caller가 대여한 실제 현재 manager만 읽으며 슬롯을 임의clamp하지 않는다.
function manager(storage, slot) { if (!Number.isInteger(slot) || slot < 0 || slot >= 9) throw new RangeError('Session Deck의 실제 Template9 슬롯'); const headers = storage.headers(); return new DataView(headers.buffer, headers.byteOffset, headers.byteLength).getUint32(slot * 20, true); }
// 원문의 SessionMissing 진단은 도달한 경계에서 실패하며 앞선 쓰기는 유지한다.
function assertion(line) { throw new Error('Session Deck의 실제 원문 진단:' + line); }

// 살아 있는 Session 내부owner만 동기로 빌린다. 전체 World/loaded나 제품 UI 공개는 이 부모가 변경하지 않는다.
export function readSessionFortDeck(owner, slot) {
    if (!Number.isInteger(slot) || slot < 0 || slot >= 9 || !owner?.services?.fortTypeConversion || owner.services.fortTypeConversion !== owner.fortTypeConversion) throw new Error('Session Deck의 실제 슬롯/공유 변환표 계약');
    const storage = owner.templateStorage, production = owner.productionDeck;
    if (!storage || !production || !owner.core || owner.headers !== storage.headers() || production.pool !== owner.core.pool || production.player !== owner.player || owner.production?.pool !== owner.core.pool || owner.players !== owner.playerRecords.records() || owner.player.records !== owner.players) throw new Error('Session Deck의 같은 Template/Pool/Player/생산 저장소 계약');
    const streams = []; // Select 반환 당시의 manager·노드·생성 수명을 동기읽기 동안 보관한다.
    const restore = { assertion, type: (type) => { if (type >= owner.core.types.length) throw new RangeError('Session FullDeck의 실제TYPE범위'); const record = owner.core.types[type]; return { group: record.group, flags2: record.flags2 }; } };
    const full = { get typeCount() { return owner.core.types.length | 0; }, get nuggetType() { return nuggetTypeNow(owner.state.motionState.carrier); }, get geyserType() { return owner.geyserType; } };
    const globals = {
        get loadingDepth() { return owner.objectState.loadingDepth; }, set loadingDepth(value) { owner.objectState.loadingDepth = value; },
        get conversion() { return owner.fortTypeConversion.current().value; }, set conversion(value) { owner.fortTypeConversion.current().value = value; }, get fullDeck() { return owner.fullDeck; },
    };
    const hooks = {
        manager: (selected) => manager(storage, selected), assertion, deck: (selected) => production.get(selected),
        select: (current, name, writable) => { if (current !== manager(storage, slot)) throw new Error('Session Deck의 현재manager 불일치'); streams.push(storage.selectSection(slot, name, writable)); return streams.length; },
        access: (token, operation) => { if (!Number.isInteger(token) || token < 1 || token > streams.length) throw new RangeError('Session Deck의 반환stream 범위'); storage.accessSection(streams[token - 1], operation); },
        clear: (deck) => production.clearEntries(deck), open: (deck, seed) => openRestoredDeck(production.bytes(deck), owner.random, seed),
        full: (deck) => loadFullDeck(production.bytes(deck), owner.random, full, restore),
        append: (deck, type, chance, power, remaining) => appendRestoredDeckEntry(production.bytes(deck), type, chance, power, remaining, restore),
        prepareTypeNames: (selected) => owner.prepareFortTypeNames(selected), conversionBuffer: (token) => owner.fortTypeConversion.bytes(token), releaseConversion: (token) => owner.fortTypeConversion.release(token),
        refresh: (selected) => owner.production.refresh(selected), loadingDepthChanged: (value) => owner.world.setLoadingDepth(value),
    };
    try { loadFortDeck(slot, globals, hooks); } catch (error) { unwindFortDeckLoad(globals, hooks); throw error; }
}
