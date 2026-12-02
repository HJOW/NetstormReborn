// 같은 실제 편집 World의 Select/특수 진단 뒤 owner/Core 추적과 Ctrl 다리 순환을 원문 부모에 연결한다.
import { finishEditorPrimarySelection, followEditorObjectOwner } from '../../../webpj/www/core/object-owner-commands.js';
import { makeSessionBridgeEditor } from './session-bridge-editor.js';

// 선택 후 현재 Client/Session 물리를 조회한다. Select 반환값이나 최초 owner를 후처리의 현재 선택으로 대체하지 않는다.
export function finishNetstormEditorPrimarySelection(app, owner, control) {
    if (!owner?.loaded || owner.gameplayGlobals !== app._clientGameplay || app._campaignWorld?.session().world() !== owner.world) throw new Error('편집 좌클릭의 같은 실제 설치 World/Client 수명 누락');
    const gameplay = owner.gameplayGlobals, core = owner.core;
    finishEditorPrimarySelection(control, {
        editor: () => gameplay.world.editor, selected: () => gameplay.selection.selected, localOwner: () => gameplay.player.battleOwner,
        readOwner: (sid) => core.pool.physical(sid)[34],
        flags2: (sid) => { const type = core.types[core.pool.physical(sid)[10]]; if (!type) throw new RangeError('편집 좌클릭의 현재 TYPE 범위'); return type.flags2; },
        assignOwner: (sid, target) => owner.ownership.setOwner(sid, target), cycleBridge: (sid) => makeSessionBridgeEditor(owner).cycle(sid),
        follow: (sid) => followEditorObjectOwner(core.pool, sid, owner.worldRedraw, (target, slot) => owner.coreDataGlobals.select(gameplay.player, core.ownerMode.challenge ? 1 : 0, target, slot)),
    });
}
