// 일반 Fort의 네 하위를 같은 실제 Session의 Template·Player·SP·장부·변환표로 연결한다.
import { FortMoneyState, RawFortMoneyLoad } from '../../../webpj/www/core/raw-fort-money-load.js';
import { RawFortMetaLoad } from '../../../webpj/www/core/raw-fort-meta-load.js';
import { loadFortContents } from '../../../webpj/www/core/raw-fort-contents-load.js';
import { makeCampaignFortContentsReader } from '../../../webpj/www/core/raw-campaign-session-streams.js';

// 원문 SessionMissing은 선택된 진단에서 앞선 쓰기를 남기고 중단한다.
function assertion(kind) { throw new Error('Session Fort child 원문 진단:' + kind); }
// 선택한 슬롯의 현재 manager만 읽는다. 다른 child의 현재 owner로 치환하지 않는다.
function manager(owner, slot) { if (!Number.isInteger(slot) || slot < 0 || slot >= 9) throw new RangeError('Session Fort child의 실제 Template9 범위'); const bytes = owner.templateStorage.headers(); return new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).getUint32(slot * 20, true); }
// UI 장치는 원문이 호출하는 위치에서만 요구한다.
function effect(device, label) { if (typeof device !== 'function') throw new Error('Session Fort child 실제 장치 미연결:' + label); return device(); }

// Runtime이 소유하는 같은 Objects를 받으며 World/loaded·현재 파일 선택은 앞당기지 않는다.
export function makeSessionFortWorldChildren(owner, objects) {
    if (objects?.pool !== owner.core.pool || !owner.services.fortBadges || !owner.services.fortTypeConversion || owner.services.fortTypeConversion !== owner.fortTypeConversion) throw new Error('Session Fort child의 같은 Pool/Client 장부·변환표 계약');
    const moneyState = new FortMoneyState(), metaState = {}, state = { slot: 0, technology: null }; // 두 로더보다 오래 사는 선택 당시 슬롯·Technology 반환 수명이다.
    const depth = { get value() { return owner.objectState.loadingDepth; }, set value(value) { owner.objectState.loadingDepth = value; } }; // 두 하위가 같은 Template 중첩 깊이를 빌린다.
    const conversion = owner.fortTypeConversion, storage = owner.templateStorage; // Client 소유자의 수명 참조이며 current DWORD는 소비 때마다 다시 읽는다.
    const money = new RawFortMoneyLoad(owner.rewardState, owner.core.bookkeeping, owner.players, depth, moneyState, owner.sp, {
        assertion, loadingDepthChanged: (value) => owner.world.setLoadingDepth(value), refreshSp: () => effect(owner.services.refreshSp, 'SP 표시'),
    });
    const meta = new RawFortMetaLoad(owner.core.pool, owner.services.fortBadges.records(), depth, metaState, {
        assertion, loadingDepthChanged: (value) => owner.world.setLoadingDepth(value),
        technologyParent: () => { const parent = owner.player.currentTechnology(); if (parent > 65535 || parent >= owner.core.pool.capacity) throw new RangeError('Session Fort child 현재 기술 부모 SID 범위'); return parent; },
        prepareTypeNames: () => { owner.prepareFortTypeNames(state.slot); metaState.hasTypeConversion = conversion.current().value !== 0; },
        contents: (parent, stream, flags, relaxed) => {
            const reader = makeCampaignFortContentsReader(owner, (token, operation) => { if (token !== 1) throw new RangeError('Session Fort child Technology 반환 토큰'); storage.accessSection(state.technology, operation); });
            loadFortContents(parent, 1, flags, relaxed ? 1 : 0, { get conversion() { return conversion.current().value; }, checking: () => owner.state.gunState.checking >>> 0 }, reader);
            metaState.hasTypeConversion = conversion.current().value !== 0;
        },
        releaseTypeConversion: () => { const current = conversion.current(); if (current.value) conversion.release(current.value); current.value = 0; metaState.hasTypeConversion = false; },
        refreshTechnologyUi: () => effect(owner.services.fortTechnologyUi, '기술/랭크'),
    });
    return {
        money, meta, stateOwner: state,
        loadObjects: (slot) => owner.readFortObjectStreams(objects, slot),
        selectMoney: (fort, slot) => { moneyState.templatePresent = manager(owner, slot) !== 0; moneyState.economyBlocked = owner.contentSavedGame; moneyState.clientActive = owner.playerState.playerKnown !== 0; moneyState.difficulty = owner.battleOptions[0x0e]; },
        moneyStream: (fort, slot) => storage.selectMoney(slot),
        selectMeta: (fort, slot) => { metaState.templatePresent = manager(owner, slot) !== 0; state.slot = slot; metaState.templateSlot = slot | 0; metaState.localOwner = owner.playerState.templateOwner | 0; metaState.hasTypeConversion = conversion.current().value !== 0; },
        metaStream: (fort, technology) => { if (!technology) return storage.selectBadges(state.slot); const stream = storage.selectTechnology(state.slot); state.technology = storage.currentWriteStream(state.slot); return stream; },
    };
}
