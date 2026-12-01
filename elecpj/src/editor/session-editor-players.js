// 편집 Player 초기화와 마지막 맵 정리를 같은 실제 Session/Pool/Finder/표면에 연결한다.
import { RawSquidFinder } from '../../../webpj/www/core/raw-squid-finder.js';
import { finishEditorWorld } from './editor-world-finish.js';
import { initializeEditorPlayers } from './editor-players.js';

// 선택한 외부 번역/서식 장치만 해당 원문 위치에서 요구한다.
function need(hooks, key, ...args) { if (typeof hooks?.[key] !== 'function') throw new Error('Session 편집 Player 장치 미연결:' + key); return hooks[key](...args); }
// 실제 captured slot과 현재 Pool의 동일성을 확인해 host 주소 대신 원점0의50BYTE 오프셋을 사용한다.
function capturedSid(owner, form) { const pool = owner.core.pool, sid = form.address / 50; if (!Number.isInteger(sid) || sid < 0 || sid >= pool.capacity || pool.physical(sid).buffer !== form.bytes.buffer || pool.physical(sid).byteOffset !== form.bytes.byteOffset) throw new Error('편집 캡처 form의 같은 실제 Pool 할당 계약'); return sid; }
// pool.bytes()/slot()은 진단 사본이므로 physical(0)의 실제 연속 할당에서 전체50BYTE 슬롯 뷰를 빌린다.
function poolView(pool) { const first = pool.physical(0); if (first.length !== 50) throw new Error('편집 월드의 실제10.78 슬롯 폭'); return new Uint8Array(first.buffer, first.byteOffset, pool.capacity * 50); }

// 실제 Finder를 끝까지 소비하며 noIsland의 Unpop과 Release·마지막 Graph를 원문 부모가 지시한다.
export function finishSessionEditorWorld(owner) {
    const core = owner.core, finder = new RawSquidFinder(core.pool, core.hash, core.types);
    finishEditorWorld({
        pool: () => ({ bytes: poolView(core.pool), address: 0, capacity: core.pool.capacity }), noIslandType: () => owner.objectState.noIslandType, islandType: () => owner.objectState.islandType, boardSize: () => 256,
        begin: (form, left, top, right, bottom) => { finder.begin({ left, top, right, bottom }, 0); return { current: () => finder.state.current, next: () => finder.next() }; },
        surfaces: () => { const words = core.hash.view(0); return new Uint8Array(words.buffer, words.byteOffset, words.byteLength); }, spots: () => core.spots,
        unpop: (form, flags) => owner.world.unpop(capturedSid(owner, form), flags), release: (sid) => { if (!Number.isInteger(sid) || sid < 0 || sid >= core.pool.capacity) throw new RangeError('편집 Release의 실제 SID 범위'); core.pool.release(sid); }, graph: (mode) => core.graph.rebuild(mode !== 0),
    });
}

// World 정상 복귀 뒤 같은 실제 Player/Create/ContainedCreate를 사용하고 외부 빈 finish로 대체하지 않는다.
export function installSessionEditorPlayers(owner, worldState, ui = {}) {
    if (!worldState.ready || !owner.runtime || owner.runtime.pool !== owner.core.pool || !owner.globals.editor) throw new Error('편집 Player의 같은 실제 World 준비 계약');
    const effects = { ...owner.services.editorPlayerUi, ...ui }; // 값형 UI 함수 사본과 장기 게임 owner를 구별한다.
    initializeEditorPlayers({
        players: () => owner.players, handle: () => owner.handle, translate: (key) => need(effects, 'translate', key), format: (...args) => need(effects, 'format', ...args),
        technology: (selected) => owner.player.create(selected | 0), typeCount: () => owner.core.types.length | 0,
        typeAt: (type) => { if (type < 0 || type >= owner.core.types.length) throw new RangeError('편집 Player 현재 TYPE 범위'); return owner.core.types[type]; },
        createContained: (parent, type, argument, flags, attach, quality) => owner.contained.create(parent, type, argument, flags, attach, quality), finish: () => finishSessionEditorWorld(owner),
    });
}
