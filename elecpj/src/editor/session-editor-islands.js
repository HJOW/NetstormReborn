// 같은 설치 Session의 독립14×14 지도와 실제 자산·Client 분류 캐시를 섬 창에 대여한다.
import { ChunkMap } from '../../../webpj/www/assets/territory.js';
import { RawIslandBuilder } from '../../../webpj/www/core/raw-island-builder.js';
import { seedFortTerritoryRecord } from '../../../webpj/www/core/raw-fort-territory-save.js';
import { RawImage } from '../../../webpj/www/ui/raw-image.js';
import { buildEditorIslandBitmap } from './editor-island-bitmap.js';
import { canPlaceIsland } from './raw-island-placement.js';
import { RawIslandAdd } from './raw-island-add.js';
import { NormalTerrainBranch } from '../../../webpj/www/core/raw-normal-terrain-world-binding.js';

// 생성은 월드/난수/분류를 바꾸지 않는다. 각 공개 요청은 현재 Template와 같은 살아 있는 외곽 Session을 다시 확인한다.
export function makeSessionEditorIslands(owner) {
    const session = owner.gameplayGlobals.requireSession(); // 다음 Session이 같은 Client를 빌려도 이전 장치를 재사용하지 못한다.
    // 설치한 Session과 편집 상태가 그대로인지 검사하는 함수이다.
    const live = () => {
        if (owner.gameplayGlobals.requireSession() !== session || session.world() !== owner.world || !owner.loaded || !owner.services.worldInstall || !owner.globals.editor || !owner.core.ownerMode.fort || owner.core.ownerMode.battle) throw new Error('섬 추가의 실제 기존 Editor 설치 관문');
    };
    const selected = () => { const slot = owner.playerState.templateOwner; if (!Number.isInteger(slot) || slot < 0 || slot >= 9) throw new RangeError('섬 추가 창의 실제 Template9 범위'); return slot; }; // owner는 각 요청 직전에 읽는다.
    const available = () => { live(); const slot = selected(), bytes = owner.templateStorage.headers(); return new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).getUint32(slot * 20, true) !== 0; }; // 부재는 false이며 미리보기 지도도 지우지 않는다.
    const preview = (target) => { if (!(target instanceof ChunkMap) || target === owner.chunks || target.xLength !== 14 || target.yLength !== 14) throw new RangeError('섬 추가의 독립14×14 미리보기 지도 계약'); }; // 실제 월드와의 객체 정체성도 구별한다.
    const builder = (target, slot) => new RawIslandBuilder(target, owner.chunks, owner.islands, owner.core.frames.map((table) => table.codes), () => owner.piece, { bounds: { left: 0, top: 0, right: 14, bottom: 14 }, owner: slot }, (reason) => { throw new Error('섬 추가 원문 builder 진단:' + reason); }); // 같은 현재 frames/piece와 읽기 전용 월드만 빌린다.
    const image = (target, slot) => buildEditorIslandBitmap(owner.assets.game, target, slot, { left: 0, top: 0, right: 14, bottom: 14 }, owner.terrainGlobals, owner.gameplayGlobals.terrainBitmaps(), () => { if (typeof owner.services.editorIslandGreen !== 'function') throw new Error('섬 bitmap 현재 녹색 조회 미연결'); return owner.services.editorIslandGreen(); }); // 녹색 장치는 최초 분류 때만 요구한다.
    // 현재 선택한 Template의 영토를 읽어 임시 섬 지도를 만드는 함수이다.
    const buildMap = (target) => {
        live(); preview(target); if (!available()) return false;
        const slot = selected(), records = new Uint8Array(120); // 원문 ReadTerritory 뒤에만 임시 지도를 초기화한다.
        owner.runtime.readTerritory(slot, records); target.reset(); builder(target, slot >= 1 && slot <= 8 ? slot : 0).placeAll(records, 0, 20); return true;
    };
    const buildChoiceMap = (record, target) => { live(); preview(target); target.reset(); builder(target, 0).place(record, 0, true); }; // 후보 위치 nibble을 무시하고 owner0에서 그린다.
    const buildMapImage = (target) => buildMap(target) ? image(target, selected() >= 1 && selected() <= 8 ? selected() : 0) : null; // manager 부재는 빈 bitmap과 구별한다.
    const buildChoiceImage = (record) => { const target = new ChunkMap(14, 14); buildChoiceMap(record, target); return image(target, 0); }; // 후보마다 독립 지도만 소유한다.
    const placementState = () => ({ bounds: { left: 0, top: 0, right: 14, bottom: 14 }, owner: selected() >= 1 && selected() <= 8 ? selected() : 0 }); // 요청 당시 owner와 독립 지도 bounds다.
    const diagnostic = (reason) => { throw new Error('섬 추가 원문 builder 진단:' + reason); }; // 진단을 정상 성공으로 바꾸지 않는다.
    return {
        managerAvailable: available, buildMap, buildChoiceMap, buildMapImage, buildChoiceImage,
        canPlace: (target, record) => { live(); preview(target); return canPlaceIsland(target, owner.core.frames.map((table) => table.codes), () => owner.piece, placementState(), record, diagnostic); }, // 실제 현재 지도/프레임만 판독한다.
        drop: (target, record) => {
            live(); preview(target);
            // 기존 설치 부모의 같은 단일 배치/MayPlace·World·HP·소유권·생산 통지를 빌린다.
            return owner.installModules.withPopulation('Add Island', (population) => new RawIslandAdd(owner.chunks, owner.islands, owner.core.frames.map((table) => table.codes), () => owner.piece, placementState(), () => owner.core.ownerMode.fort, population, diagnostic, {
                fortAssertion: () => { throw new Error('섬 추가 원문 Fort 모드 진단'); }, generate: (state, region) => owner.normal.generate({ owner: state.owner, bounds: state.bounds, selectedRegion: region, branch: NormalTerrainBranch.Normal }),
                graph: (reset) => owner.core.graph.rebuild(reset), territory: (slot) => owner.writeFortTerritory(slot),
            }).tryDrop(target, record));
        },
        buildMapShape: (target) => { const bitmap = buildMapImage(target); if (!bitmap) return null; const result = new RawImage(); result.convert(bitmap, false); return result; }, // 현재 지도는 crop0을 유지한다.
        buildChoiceShape: (record) => { const result = new RawImage(); result.convert(buildChoiceImage(record), true); return result; }, // 후보는 원문 crop1이다.
        seedChoices: (records) => {
            live(); if (!(records instanceof Uint8Array) || records.length !== 126) throw new RangeError('섬 추가 창의 실제21행 범위'); if (!available()) return false;
            // 저장 Territory20행과 별개인 창 전용21행의 비활성 후보만 같은 공유 난수로 보충한다.
            for (let index = 0; index < 21; index += 1) { const record = records.subarray(index * 6, index * 6 + 6); if (!(record[1] & 1)) seedFortTerritoryRecord(record, index, (limit) => owner.random.next(limit)); }
            return true;
        },
    };
}
