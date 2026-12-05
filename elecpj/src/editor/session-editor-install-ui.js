// 실제 checkpoint 뒤 커서/배치 준비·후처리와 State 정상 확정 뒤의 최종 공개를 분리한다.
import { applyExistingEditorAfterCheckpoint } from './existing-editor-after-checkpoint.js';
import { registerSessionEditorPackets } from './session-editor-packets.js';
import { withCampaignUiInstallation } from '../../../webpj/www/core/raw-campaign-ui-installation.js';
import { isExistingFortEntry } from './existing-fort-entry.js';
import { hasPreparedSessionFortGameplayPlacement } from './session-fort-gameplay-placement.js'; // 일반 Fort의 실제 초기 배치만 후반 UI가 이어 사용한다.

// 다섯 블록의 인접 stale DWORD까지 같은 실제36칸을 비교한다.
function same(first, second, start = 0) { return first.length === second.length && first.every((value, index) => index < start || value === second[index]); }

// 실제 외곽 Session이 게시된 뒤 생성한다. DOM/UI 장치는 prepare callback과 effects로 호출자가 공급한다.
export function makeSessionEditorInstallUi(owner, checkpoint) {
    const session = owner.gameplayGlobals.requireSession(), state = { started: false, prepared: false, installing: false, tailReady: false, committed: false }; // 준비·동기 scope·State ret/공개를 구별한다.
    let globals = null, request = null, previousPhase = null; // 같은 Client State 소유자와 진입 당시36DWORD 증빙만 보관한다.
    // 반납된 Session이나 다음 세대의 같은 Client 전역을 재사용하지 않는다.
    const live = () => { if (owner.gameplayGlobals.requireSession() !== session || session.world() !== owner.world || !checkpoint.owns(owner)) throw new Error('편집 UI의 같은 실제 외곽 Session 수명 계약'); };
    live();
    return {
        state,
        prepare: (current, input, effects, prepareUi) => {
            live(); const blocks = current.state();
            const preparedPlacement = hasPreparedSessionFortGameplayPlacement(owner); // 외부가 넣은 객체와 같은 실제 초기 배치를 구별한다.
            if (owner.localStateGlobals !== current || owner.loaded || !checkpoint.state.ready || !checkpoint.world.state.ready || checkpoint.state.running || state.started || owner.cursor || (owner.gameplayPipeline && !preparedPlacement) || owner.buildingMover || !isExistingFortEntry(blocks.current[0], owner.services.adoptMainMenuFort) || blocks.immediate[0] || typeof prepareUi !== 'function') throw new Error('편집 UI의 같은 State/정상 checkpoint/한 번 준비 계약');
            state.started = true; globals = current; request = blocks.current.slice(); previousPhase = blocks.phase.slice();
            owner.connectDevastation(); owner.connectCarrierDrop(); owner.connectPriestPrayer(); owner.connectBuilder(); if (!preparedPlacement) owner.connectGameplayPlacement(); owner.connectCursor(); state.prepared = true;
            state.installing = true;
            try {
                withCampaignUiInstallation(owner, () => {
                    const result = prepareUi(); if (result && typeof result.then === 'function') throw new Error('편집 UI 준비는 동기 호출만 허용한다');
                    applyExistingEditorAfterCheckpoint(current, input, effects); state.tailReady = true;
                });
            } finally { state.installing = false; } // 실제 UI/파일/객체/State 효과는 남기고 동기 scope만 닫는다.
        },
        commit: (current) => {
            live(); const blocks = current.state();
            if (globals !== current || owner.localStateGlobals !== current || owner.loaded || state.committed || !checkpoint.state.ready || !checkpoint.world.state.ready || checkpoint.state.running || !state.prepared || state.installing || !state.tailReady || !owner.cursor || !owner.gameplayPipeline || !owner.buildingMover) throw new Error('편집 최종 공개의 같은 checkpoint/UI/tail 수명 계약');
            if (!isExistingFortEntry(request[0], owner.services.adoptMainMenuFort) || blocks.current[0] || blocks.immediate[0] || blocks.next[0] !== (request[0] === 6 ? 0 : 4) || !same(blocks.phase, request) || !same(blocks.old, previousPhase) || !same(blocks.current, request, 1)) throw new Error('편집 최종 공개의 실제 State 공통 확정/편집 다음4·일반 복귀 다음0 계약');
            if (owner.packetTransport) registerSessionEditorPackets(owner);
            owner.loaded = true; state.committed = true; // 임시 loaded 우회 없이 실제 UI/tail과 State ret 확인 뒤 이 한 곳에서 공개한다.
        },
    };
}
