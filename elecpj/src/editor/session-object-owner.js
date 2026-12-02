// 같은 설치 Session의 가상 owner 변경과 원문 Player Core 추적을 재사용한다. 선택/품질을 대신 계산하지 않는다.
import { followEditorObjectOwner } from '../../../webpj/www/core/object-owner-commands.js';

// 선택된 실제 Session 가상 +74를 실행한다. 직접 BYTE 쓰기나 임의 지역/생산 동기화로 대체하지 않는다.
export function setSessionObjectOwner(owner, sid, target) {
    if (!owner?.loaded) throw new Error('설치 전 실제 가상 소유자 변경');
    owner.ownership.setOwner(sid, target);
}

// 원문0059a8b0과 같은 Kencloud 재그리기를 쓰며 현재 metamap/Player를 Core 선택 시점에 조회한다.
export function followSessionObjectOwner(owner, sid) {
    if (!owner?.loaded) throw new Error('설치 전 편집 객체 소유자 추적');
    followEditorObjectOwner(owner.core.pool, sid, owner.worldRedraw, (target, slot) => owner.coreDataGlobals.select(owner.gameplayGlobals.player, owner.core.ownerMode.challenge ? 1 : 0, target, slot));
}
