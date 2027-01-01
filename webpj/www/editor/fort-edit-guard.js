// 기존 fort의 실제 State+17을 편집 목록과 같은 Template 분류기로 검사한다.
import { SoloMapCatalog } from './solo-map-catalog.js';

// 새 파일은 허용하고 기존 파일은 편집2 또는 옵션으로 허용한 미션1만 허용한다.
export function canOpenEditorFort(name, { pathSpec, readFile, typeCount, mayEditMissions }) {
    if (typeof name !== 'string' || typeof pathSpec !== 'function' || typeof readFile !== 'function' || !Number.isInteger(typeCount) || typeCount < 1) throw new TypeError('편집 fort 검사 장치가 올바르지 않습니다.');
    const file = pathSpec(name), bytes = readFile(file);
    if (bytes === null) return true;
    if (!(bytes instanceof Uint8Array)) throw new TypeError('편집 fort의 실제 파일 바이트가 필요합니다.');
    const catalog = new SoloMapCatalog({ pathSpec: () => file, readFile: () => bytes, typeCount: () => typeCount, allocationBytes: (_slot, target) => target.fill(0) });
    try { const kind = catalog.kind(name); return kind === 2 || (kind === 1 && Boolean(mayEditMissions)); }
    finally { catalog.dispose(); }
}
