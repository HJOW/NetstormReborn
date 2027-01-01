// 독립 편집 Session의 첫 객체 전 모드와 지연 Template/일반 Runtime 조립 정책이다.
import { makeSessionFortWorldChildren } from './session-fort-world-children.js';
import { bindSessionEditorTerrainDeletion } from './session-editor-terrain-deletion.js';
import { isExistingFortEntry } from './existing-fort-entry.js';

// 서비스를 worldInstall에 전달하고 같은 반환 state를 후속 checkpoint에서 빌린다. adoptPrepared는 실제 prefix를 검증하고 재실행하지 않는다.
export function makeExistingEditorWorldInstall({ adoptPrepared = false } = {}) {
    const state = { configured: false, bound: false, deferredFort: null, children: null }; // 파일 설치 전에는 manager나 loaded를 공개하지 않는 조립 상태다.
    let current = null; // 다른 Session으로 확장 장치를 재사용하지 못하도록 실제 owner 수명을 약하게 빌린다.
    // 같은 현재 owner만 후속 Template/child 단계에 전달한다.
    const check = (owner) => { if (!state.configured || current?.deref() !== owner) throw new Error('편집 설치의 같은 실제 Session 모드 준비 계약'); };
    return {
        state,
        configureOwner: (owner) => {
            if (state.configured) throw new Error('편집 설치 모드의 한 번 준비 계약'); state.configured = true; current = new WeakRef(owner);
            if (owner.loaded || owner.runtime || owner.services.localLogin || Boolean(owner.services.adoptPreparedWorld) !== adoptPrepared) throw new Error('편집 설치의 첫 객체 전/비로그인·준비 대여 계약');
            const ordinary = Boolean(owner.services.adoptMainMenuFort); // Native State3 continuation/일반 복귀6은 같은 비편집 앞단을 대여한다.
            if (ordinary && (!adoptPrepared || !isExistingFortEntry(owner.localStateGlobals.state().current[0], true))) throw new Error('State3/일반 복귀의 같은 준비된 Fort/State1·2·6 계약');
            if (adoptPrepared) {
                const mode = owner.core.ownerMode, player = owner.playerState; // 같은 실제 prefix 모드와 Player 선택은 그대로 보존한다.
                if (!mode.fort || mode.battle || mode.challenge || owner.core.bridgeState.battle || (ordinary ? (owner.globals.editor !== 0 || owner.globals.missionPost) : (owner.globals.editor !== 1 || !owner.globals.missionPost)) || !player.fortMode || player.playerKnown !== 1 || player.battleOwner !== 1 || player.templateOwner !== 1) throw new Error('준비된 Editor의 실제 prefix 모드/Player 불일치');
            } else {
                owner.world.configureInstallModes(true, false, false, true); owner.core.bridgeState.mission = false;
                owner.globals.editor = 1; owner.globals.missionPost = true; owner.playerState.fortMode = true; owner.fullDeck = 1;
            }
            owner.state.assetState.fortMode = true; owner.state.assetState.inBattle = false; owner.state.regularState.fortMode = true;
            Object.assign(owner.objectState, { special: true, mission: false, fort: true, chaffMode: true });
            Object.assign(owner.finishState, { chaffMode: true, special: true, fort: true });
            Object.assign(owner.rewardState, { fixedSpA: true, fixedSpB: true, halfHealthMode: false, aiMirrorDisabled: false });
            owner.priestState.regen.modeBlocked = true;
            if (owner.globals.editor === 1) bindSessionEditorTerrainDeletion(owner); // 편집 명령이 있는 같은 첫 Runtime에만 편집 지형의 가상 수명을 연결한다.
            if (!adoptPrepared && owner.services.coreDataGlobals) owner.coreDataGlobals.select(owner.playerState, 0, 1, 1);
        },
        prepareTemplate: (owner, fort) => { check(owner); if (state.bound) throw new Error('편집 지연 Template의 반복 준비'); state.bound = true; state.deferredFort = fort; },
        existingFort: (owner, objects) => { check(owner); if (!state.bound || state.children) throw new Error('편집 Runtime child의 준비 순서/반복 계약'); const children = makeSessionFortWorldChildren(owner, objects); state.children = children; return children; },
    };
}
