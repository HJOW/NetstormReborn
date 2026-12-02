// 편집 전용 일반 지형의 가상 삭제를 같은 World의 기존 표면 수명에 연결한다.
// 근거: cpppj/client/AssetDeletionVtables.inc와 RawSurfaceAssetDeletion.cpp의 공통·섬·noIsland 네 VT다.
import { SQUID_DESTROY_EFFECT } from '../../../webpj/www/core/squid-destroy.js';

// 원문 생성자 표의 기본 자산·섬 받침·종유석·noIsland 가상 표다. 표시 TYPE는 수명 선택에 쓰지 않는다.
const TERRAIN_TABLES = new Set([0x501dd0, 0x506d98, 0x506e50, 0x506f08]);

// 첫 Runtime 결선 전에 호출한다. 이미 연결된 다른 파생 삭제·선택 장치는 그대로 다음 처리기로 넘긴다.
export function bindSessionEditorTerrainDeletion(owner) {
    if (owner.loaded || owner.worldHooks || !owner.core.ownerMode.fort || owner.core.ownerMode.battle || owner.globals.editor !== 1) throw new Error('편집 지형 삭제의 첫 Runtime 전 모드 계약');
    const services = owner.services, previousDestroy = services.destroy, previous = services.deletion ?? {}, emit = previous.emit;
    // 현재 실제 슬롯의 가상 표만 읽는다. TYPE97의 표시 이름이나 SID를 고정하지 않는다.
    const terrain = (sid) => {
        const raw = owner.core.pool.slot(sid);
        return TERRAIN_TABLES.has(new DataView(raw.buffer, raw.byteOffset, raw.byteLength).getUint32(0, true));
    };
    services.deletion = { ...previous, emit: (event) => {
        if (terrain(event.sid) && [SQUID_DESTROY_EFFECT.preDestroy, SQUID_DESTROY_EFFECT.postDestroy].includes(event.effect)) { owner.core.surfaces.hooks().emit(event); return; }
        if (typeof emit !== 'function') throw new Error('편집 지형 외 실제 삭제 효과 미연결');
        emit(event);
    } };
    services.destroy = (sid, flags, hooks) => {
        if (terrain(sid)) return owner.core.virtualDestroy.destroy(sid, flags, hooks);
        if (typeof previousDestroy !== 'function') throw new Error('편집 지형 외 실제 가상 삭제 미연결');
        return previousDestroy(sid, flags, hooks);
    };
}
