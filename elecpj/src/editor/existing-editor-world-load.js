// 같은 편집 Session의 Building/Motion·Player/CoreData/Territory·일반 World·후속 Deck 단계를 조립한다.
import { loadSessionFortCoreData } from './fort-core-data-load.js';
import { recoverSessionFortTerritory } from './fort-territory-recover.js';
import { readSessionFortDeck } from './session-fort-deck.js';

// 생성은 월드를 읽지 않는다. alternate는 checkpoint가 확정한 현재 값을 읽는 함수다.
export function makeExistingEditorWorldLoad(owner, install, alternate = () => 0) {
    const state = { started: false, ready: false }; // World 성공과 전체 loaded 완료를 구별하고 실패 재시도를 막는다.
    return {
        state,
        load: () => {
            if (!install.configured || !install.bound || install.children?.meta?.pool !== owner.core.pool || owner.runtime?.pool !== owner.core.pool || owner.loaded || state.started || owner.core.bridgeState.mission) throw new Error('기존 편집 World의 같은 실제 Pool/모드/조립/한 번 설치 계약');
            state.started = true; owner.connectBuilding(); owner.connectMotion();
            owner.runtime.loadExistingFort(() => {
                owner.player.create(owner.playerState.battleOwner | 0);
                loadSessionFortCoreData(owner, owner.playerState.templateOwner);
                recoverSessionFortTerritory(owner);
            }, alternate() | 0);
            state.ready = true;
        },
        deck: (slot = owner.playerState.templateOwner) => { if (!state.ready || owner.loaded) throw new Error('기존 편집 Deck의 World 뒤/전체 완료 전 계약'); readSessionFortDeck(owner, slot); },
    };
}
