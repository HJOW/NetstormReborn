// 기존Fort와메타가공유하는CoreData 읽기·최소병합·seed/무결성검사를같은실제저장소로실행한다.

// 선택된 실제 장치만 요구하고 선행10BYTE/pos/active/seed 쓰기를 보존한다.
function need(context, name, ...args) { if (typeof context?.[name] !== 'function') throw new Error('CoreData 읽기 장치 미연결: ' + name); return context[name](...args); }
// 지정폭의현재unsigned값만 실제물리에서 읽는다.
function read(bytes, at, width = 4) { if (!(bytes instanceof Uint8Array) || at > bytes.length || width > bytes.length - at) throw new RangeError('CoreData 읽기의 실제물리범위'); const view = new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength); return width === 4 ? view.getUint32(at, true) : width === 2 ? view.getUint16(at, true) : view.getUint8(at); }
// pos DWORD 또는선택BYTE/WORD만 쓰며이웃값을보존한다.
function put(bytes, at, value, width = 4) { if (!(bytes instanceof Uint8Array) || at > bytes.length || width > bytes.length - at) throw new RangeError('CoreData 쓰기의 실제물리범위'); const view = new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength); if (width === 4) view.setUint32(at, value, true); else if (width === 2) view.setUint16(at, value, true); else view.setUint8(at, value); }
// 현재 Client 깊이를먼저쓰고선택형소비자에같은값을전한다.
function depth(context, value) { context.loadingDepth = value >>> 0; if (context.depthChanged) context.depthChanged(value >>> 0); }

// context는현재missionPost/editor/metamap/player/core/loadingDepth와seed()->{value}, assertion/refreshRank/invalidData를빌린다.
export function loadFortCoreData(storage, slot, minimum, context) {
    if (context.missionPost || context.editor) return;
    depth(context, (context.loadingDepth + 1) >>> 0);
    try {
        if (!Number.isInteger(slot) || slot < 0 || slot >= 9) throw new RangeError('Fort CoreData의 실제9슬롯 범위');
        if (!read(storage.headers(), slot * 20)) need(context, 'assertion', 'tm', '\\Ns\\O\\Template.cpp', 0x47f);
        const stream = storage.selectSection(slot, 'CoreData', 1);
        storage.accessSection(stream, (fields, memory) => {
            if (!read(fields, 0) || !read(fields, 8)) return;
            if ((slot >= 1 && slot <= 8 ? slot : 0) !== context.player.battleOwner) need(context, 'assertion', 'getPlayerId() == myPlayerId()', '\\Ns\\O\\Template.cpp', 0x484);
            context.core.active = 1;
            // metamap과현재Core 포인터를각원문조회때다시읽는다.
            const currentCore = () => context.core.read(context.player, context.metamap ? 1 : 0, { assertion: (line) => need(context, 'assertion', '_myCoreData == &lastKnownCoreData', '\\Ns\\O\\Player.cpp', line) });
            const target = currentCore(), source = need(memory, 'buffer', read(fields, 0)), position = read(fields, 4);
            if (!(target instanceof Uint8Array) || target.length < 10 || position > source.length || 10 > source.length - position) throw new RangeError('Fort CoreData10BYTE의 실제물리범위');
            target.set(source.subarray(position, position + 10), 0); put(fields, 4, (read(fields, 4) + 10) >>> 0);
            if ((read(fields, 4) | 0) > (read(fields, 8) | 0)) need(context, 'assertion', 'pos<=end', 'c:\\ns\\o\\memstream.h', 0x2e);
            if (minimum) {
                // cache/현재값비교·선택·쓰기의각포인터를별도로다시조회한다.
                const merge = (at, width) => { const cached = read(context.core.cached(), at, width), current = read(currentCore(), at, width), selected = current < cached ? read(currentCore(), at, width) : read(context.core.cached(), at, width); put(currentCore(), at, selected, width); };
                merge(4, 1); merge(0, 2); merge(2, 2);
            }
            need(context, 'refreshRank');
            // 현재data/pos에서한폭을읽고pos를쓴뒤WORD/DWORD의논리끝만진단한다.
            const readWord = (width) => {
                const bytes = need(memory, 'buffer', read(fields, 0)), at = read(fields, 4), value = read(bytes, at, width); put(fields, 4, (read(fields, 4) + width) >>> 0);
                if (width > 1 && (read(fields, 4) | 0) > (read(fields, 8) | 0)) need(context, 'assertion', 'pos<=end', 'c:\\ns\\o\\memstream.h', 0x2e); return value;
            };
            if ((read(fields, 4) | 0) < (read(fields, 8) | 0)) { const word = readWord(2), seed = need(context, 'seed'); seed.value = ((seed.value & 0xffff0000) | word) >>> 0; }
            for (let group = 0; group < 3; group++) { // 랭크BYTE·승리WORD·패배WORD 세블록은남은논리길이가있을때만선택한다.
                if ((read(fields, 4) | 0) >= (read(fields, 8) | 0)) break;
                const data = currentCore(); if (!(data instanceof Uint8Array) || data.length < 5) throw new RangeError('Fort CoreData 무결성현재포인터폭');
                const expected = group === 0 ? read(data, 4, 1) : read(data, (group - 1) * 2, 2);
                for (let bit = 0; bit < 32; bit++) { // 앞8BYTE·다음8WORD·나머지16DWORD에서해당비트만비교한다.
                    const encoded = readWord(bit < 8 ? 1 : bit < 16 ? 2 : 4), mask = 1 << bit;
                    if ((encoded & mask) !== (expected & mask)) { const current = currentCore(); if (!(current instanceof Uint8Array) || current.length < 5) throw new RangeError('Fort CoreData 불일치현재포인터폭'); current[4] = 1; need(context, 'invalidData'); }
                }
            }
        });
    } catch (error) { depth(context, (context.loadingDepth - 1) >>> 0); throw error; }
    depth(context, (context.loadingDepth - 1) >>> 0);
}

// Session 내부caller의같은Core/Client seed/중첩깊이와장치에연결하며Editor/post 자연관문도원문부모가판정한다.
export function loadSessionFortCoreData(owner, slot, minimum = false) {
    const context = {
        get missionPost() { return owner.globals.missionPost; }, get editor() { return owner.globals.editor; }, get metamap() { return owner.core.ownerMode.challenge; }, player: owner.playerState, core: owner.coreDataGlobals,
        get loadingDepth() { return owner.objectState.loadingDepth; }, set loadingDepth(value) { owner.objectState.loadingDepth = value; },
        seed: () => { const random = owner.services.randomGlobals; if (!random) throw new Error('Fort CoreData 현재Client seed 미연결'); return { get value() { return random.fortCoreSeed; }, set value(value) { random.fortCoreSeed = value >>> 0; } }; },
        depthChanged: (value) => owner.world.setLoadingDepth(value), assertion: (expression, path, line) => { throw new Error(`Fort CoreData 원문진단:${path}:${line}:${expression}`); },
        refreshRank: owner.services.fortTechnologyUi, invalidData: () => { owner.gameplayGlobals.patchDiagnostic().value = owner.priestState.regen.patch.readSample(); },
    };
    loadFortCoreData(owner.templateStorage, slot, minimum, context);
}
