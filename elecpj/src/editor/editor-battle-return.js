// Test Battle 복귀의 파일/State/섬 소유권 장치를 같은 실제 Client와 원문 부모에 연결한다.
import { RawIslandQueries } from '../../../webpj/www/core/raw-island-queries.js';
import { rawIslandExists, rawIslandOwner } from '../../../webpj/www/core/raw-island-runtime.js';
import { RawPlayerTemplateState } from '../../../webpj/www/core/raw-player-template-state.js';
import { saveTemplateFile } from './template-file-save.js';
import { decodeEditorManagerName } from './new-fort-manager-devices.js';

// 호출 중의 같은 실제 Battle Session만 허용한다. 다음 편집 세대에 이전 장치를 재사용하지 않는다.
export function makeEditorBattleReturnSelection(app, files, paths) {
    const world = app._campaignWorld, session = world?.session(), core = session?.core(), templates = app._clientTemplates, gameplay = app._clientGameplay, records = app._surfaceStorage.islands;
    if (!session?.loaded || !app._surfaceStorage.ownerMode.battle || !paths) throw new Error('편집 복귀의 실제 전투/작업 파일 장치 미연결');
    // 파일 읽기로 manager가 바뀌어도 현재 Client의 같은 헤더와 섹션만 재조회한다.
    const live = () => { if (app._campaignWorld !== world || gameplay.requireSession() !== session || session.core().pool !== core.pool) throw new Error('편집 복귀의 같은 실제 Session 수명 계약'); };
    const diagnostic = (...values) => console.info('Netstorm Editor return:', ...values);
    const native = session.bindFortCurrentName();
    // 같은 장기 raw 목록의 현재 count/존재/owner를 기존 검색 몸체에 제공한다. 별도 섬 목록은 만들지 않는다.
    const islands = { pool: core.pool, bytes: records, get count() { return new DataView(records.buffer, records.byteOffset, records.byteLength).getUint32(0, true); }, exists: (index) => rawIslandExists(records, index), owner: (index) => rawIslandOwner(records, index, () => diagnostic('island', index)) };
    const queries = new RawIslandQueries(islands, app._surfaceStorage.ownerMode);
    // Native Notify처럼 현재 manager/isMine/mission/preventSave 관문 뒤에만 실제 파일 이미지를 저장한다.
    const notify = new RawPlayerTemplateState(templates.headers(), (slot) => templates.selectState(slot), (slot) => templates.name(slot), { get value() { return app._surfaceStorage.links.mission; } }, diagnostic);
    notify.bindFileSave((slot) => {
        live();
        const policy = { get readOnlyForts() { return app._gameData.readInt('readOnlyForts', 0).value >>> 0; }, get localOwner() { return gameplay.player.battleOwner; }, get hiddenPlayers() { return session.hiddenPlayers(); } };
        saveTemplateFile(templates, slot, policy, { typeCount: () => core.types.length, assertion: diagnostic }, files.work.writer());
    });
    return {
        currentFortPath: () => { live(); return paths.prepareCurrent(); },
        loadFort: (slot, file) => { live(); paths.loadFile(templates, slot, {}, file, { wrongName: () => diagnostic('name'), tooManyTypes: () => diagnostic('typeCount'), rejectFile: (name) => files.work.remove(decodeEditorManagerName(name)), typeCount: () => core.types.length, currentSlot: () => gameplay.player.templateOwner, refreshTitle: () => app._refreshFortWindowTitle() }); },
        core: (slot) => { live(); return native.state(slot); },
        gameSeconds: () => { live(); return app._gameClock.gameSeconds(); },
        ownedIslands: (owner) => { live(); return queries.countOwned(owner); },
        notify: (slot) => { live(); notify.changed(slot); },
    };
}
