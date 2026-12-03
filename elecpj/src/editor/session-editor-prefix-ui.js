// CPP WithExistingEditorPrefixUi의 실제 파일 전 HUD 수명이다. 최종 UI/loaded와 별도로 한 번만 실행한다.
import { withCampaignProductionInstallation } from '../../../webpj/www/core/raw-campaign-ui-installation.js';
import { isExistingFortEntry } from './existing-fort-entry.js';

// 같은 checkpoint를 여러 외곽 UI에서 다시 시작하지 못하도록 실제 수명만 약하게 보관한다.
const STARTED = new WeakSet();

// 실제 State1/2 또는 명시 비편집6·준비 대여·파일 전의 같은 owner만 허용한다. 실패해도 앞선 HUD 효과와 시작 표식은 보존한다.
export function withSessionEditorPrefixUi(owner, checkpoint, prepare) {
    const local = owner.localStateGlobals, state = local.state(), session = owner.gameplayGlobals.requireSession();
    if (!checkpoint.owns(owner) || checkpoint.state.started || owner.loaded || !owner.services.adoptPreparedWorld || !isExistingFortEntry(state.current[0], owner.services.adoptMainMenuFort) || session.world() !== owner.world || STARTED.has(checkpoint) || typeof prepare !== 'function') throw new Error('편집 파일 전 UI의 같은 State1/2·명시 비편집6·준비 대여·한 번 HUD 계약');
    STARTED.add(checkpoint);
    return withCampaignProductionInstallation(owner, prepare);
}
