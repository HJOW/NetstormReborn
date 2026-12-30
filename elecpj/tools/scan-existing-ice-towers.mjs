// 원본 loose fort를 읽기만 하여 이미 놓인 아이스 타워와 편집 지도 종류를 찾는다.
// 사용: node elecpj/tools/scan-existing-ice-towers.mjs <새 JSON 결과 파일>.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { realCaptureAssets } from '../../webpj/tests/capture-assets-support.mjs';
import { createFortTypes } from '../../webpj/www/assets/type-flags.js';
import { fortSection, parseFort } from '../../webpj/www/assets/fort.js';

// 원본은 읽기 전용으로만 사용하고 조사 결과는 새 파일에만 기록한다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..'), directory = path.join(root, 'originals', 'd');
if (!process.argv[2]) throw new Error('새 JSON 결과 경로가 필요합니다.');
// 결과 JSON 경로와 fort TYPE 표, 검색 결과를 모을 보고서를 준비한다.
const output = path.resolve(process.argv[2]), types = createFortTypes(realCaptureAssets().table), report = { scanned: 0, errors: [], matches: [] };
// 각 fort의 실제 TYPE 변환과 기존 객체만 해석한다. 파일은 수정하지 않는다.
for (const name of fs.readdirSync(directory).filter(value => value.toLowerCase().endsWith('.fort'))) {
    try {
        // fort 파일 하나를 해석해 State 섹션을 꺼낸다.
        const fort = parseFort(new Uint8Array(fs.readFileSync(path.join(directory, name))), types), state = fortSection(fort, 'State'), objects = [];
        // 기존 Chaff와 모든 Territory 청크에서 두 아이스 TYPE을 찾는다.
        for (const [section, data] of [['Chaff', fort.chaff], ...fort.territories.map((value, index) => [`Terr${index}`, value])]) {
            // Chaff와 Territory 청크에서 아이스 타워 TYPE(147, 150) 객체를 모은다.
            for (const chunk of data?.chunks ?? []) for (const object of chunk.objects) if ([147, 150].includes(object.type)) objects.push({ section, type: object.type, owner: object.owner ?? null, chunkCell: [object.cellX, object.cellY] });
        }
        report.scanned++; if (objects.length) report.matches.push({ name, kind: state.length > 17 ? state[17] : null, objects });
    } catch (error) { report.errors.push({ name, message: String(error.message) }); }
}
fs.writeFileSync(output, JSON.stringify(report, null, 2), { encoding: 'utf8', flag: 'wx' });
console.log(JSON.stringify({ scanned: report.scanned, errors: report.errors.length, matches: report.matches.length, editable: report.matches.filter(row => row.kind === 2).length, examples: report.matches.filter(row => row.kind === 2).slice(0, 10).map(row => ({ name: row.name, count: row.objects.length })) }, null, 2));
