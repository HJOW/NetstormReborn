// 편집기에서 기존 완성 아이스 타워의 받침까지 삭제하는 입력 경계다.
import { InputCode } from '../../../webpj/www/core/input-queue.js';

// 공통 객체 Destroy 명령과 원본 아이스의 받침 정리 플래그다.
const DESTROY = 0x03000015, DROP_ICE_ISLAND = 0x08000000;
// 같은 TYPE의 비대상 객체를 건드리지 않도록 실제 Blocker 가상 표를 함께 확인한다.
const BLOCKER_TABLES = new Set([0x50e940, 0x50ea08, 0x50ead0]);

// 현재 대상과 표면이 원본 아이스 후처리의 받침 삭제 조건인지 읽는다.
function needsIslandCleanup(app, session, sid) {
    const core = session.core(); if (sid >= core.pool.capacity) return false;
    const raw = core.pool.physical(sid), table = new DataView(raw.buffer, raw.byteOffset, raw.byteLength).getUint32(0, true);
    if ((raw[11] & 3) || (raw[40] & 9) || raw[10] !== app._surfaceStorage.gameAux.rainBlockerType || !BLOCKER_TABLES.has(table)) return false;
    const view = new DataView(raw.buffer, raw.byteOffset, raw.byteLength), x = view.getFloat32(14, true), y = view.getFloat32(18, true);
    if (!Number.isFinite(x) || !Number.isFinite(y)) return false;
    const cellX = Math.trunc(x), cellY = Math.trunc(y);
    if (cellX < 0 || cellY < 0 || cellX > 255 || cellY > 255) return false;
    const surface = core.hash.cell(0, cellX | 0, cellY | 0);
    return Boolean(surface && surface < core.pool.capacity && core.pool.physical(surface)[10] === core.bridgeState.noIslandType);
}

// 편집 Destroy만 선택하고 Guide/Gump 우선순위와 다른 객체의 기존 명령을 보존한다.
export function editorIceDeleteInput(app, event) {
    if (((event.code & 0x03ffffff) >>> 0) !== DESTROY || !app._clientGameplay?.world?.editor || !app._campaignWorld?.session().loaded) return null;
    const world = app._campaignWorld;
    return () => {
        if (app._clientGuide?.current()?.runtime.tutorial?.event(event) || app._clientGump.input().route(event.code, event.x, event.y)) return;
        if (event.code & InputCode.release || app._campaignWorld !== world || !app._clientGameplay.world.editor) return;
        const sid = (event.y >>> 0) & 0xffff; if (!sid) return;
        const session = world.session();
        if (needsIslandCleanup(app, session, sid)) session.world().destroy(sid, DROP_ICE_ISLAND);
        else session.commandObject(sid, event.code);
    };
}
