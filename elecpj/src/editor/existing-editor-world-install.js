// 독립 편집 Session의 첫 객체 전 모드와 지연 Template/일반 Runtime 조립 정책이다.
import { makeSessionFortWorldChildren } from './session-fort-world-children.js';

// 서비스를 worldInstall에 전달하고 같은 반환 state를 후속 checkpoint에서 빌린다. 준비된 World 대여/제품 GUI는 후속이다.
export function makeExistingEditorWorldInstall() {
    const state = { configured: false, bound: false, deferredFort: null, children: null }; // 파일 설치 전에는 manager나 loaded를 공개하지 않는 조립 상태다.
    let current = null; // 다른 Session으로 확장 장치를 재사용하지 못하도록 실제 owner 수명을 약하게 빌린다.
    // 같은 현재 owner만 후속 Template/child 단계에 전달한다.
    const check = (owner) => { if (!state.configured || current?.deref() !== owner) throw new Error('편집 설치의 같은 실제 Session 모드 준비 계약'); };
    return {
        state,
        configureOwner: (owner) => {
            if (state.configured) throw new Error('편집 설치 모드의 한 번 준비 계약'); state.configured = true; current = new WeakRef(owner);
            if (owner.loaded || owner.runtime || owner.services.localLogin || owner.services.adoptPreparedWorld) throw new Error('독립 편집 설치의 첫 객체 전/비로그인 계약');
            owner.world.configureInstallModes(true, false, false, true); owner.core.bridgeState.mission = false;
            owner.globals.editor = 1; owner.globals.missionPost = true; owner.playerState.fortMode = true; owner.fullDeck = 1;
            owner.state.assetState.fortMode = true; owner.state.assetState.inBattle = false; owner.state.regularState.fortMode = true;
            Object.assign(owner.objectState, { special: true, mission: false, fort: true, chaffMode: true });
            Object.assign(owner.finishState, { chaffMode: true, special: true, fort: true });
            Object.assign(owner.rewardState, { fixedSpA: true, fixedSpB: true, halfHealthMode: false, aiMirrorDisabled: false });
            owner.priestState.regen.modeBlocked = true;
            if (owner.services.coreDataGlobals) owner.coreDataGlobals.select(owner.playerState, 0, 1, 1);
        },
        prepareTemplate: (owner, fort) => { check(owner); if (state.bound) throw new Error('편집 지연 Template의 반복 준비'); state.bound = true; state.deferredFort = fort; },
        existingFort: (owner, objects) => { check(owner); if (!state.bound || state.children) throw new Error('편집 Runtime child의 준비 순서/반복 계약'); const children = makeSessionFortWorldChildren(owner, objects); state.children = children; return children; },
    };
}
