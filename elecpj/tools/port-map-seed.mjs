// elecpj 이식 대응표(elecpj/PORT_MAP.tsv)를 만들고 원천과 대조하는 도구다.
// 대상 단위: ① webpj 대응표에서 웹 범위 밖으로 뺀 cpppj 단위(exclude-mp·exclude-edit·exclude-host·exclude-legacy)
//            ② webpj 대응표에 없는 cpppj 로컬 서버(R.exe, cpppj/src/root)의 소스 단위(.cpp/.h/.inc 묶음).
//            ③ webpj 대응표에서는 port 지만 웹에서 뺀 LAN·재접속 분기가 남은 분할 단위(WEB_SPLIT_UNITS, 출처 태그 web-split).
// 나머지 cpppj 단위는 webpj 공유 소스가 이미 이식했으므로 webpj/PORT_MAP.tsv 가 관리한다.
// (2026-12-04 사용자 결정: ③ 원천을 추가해 UberReconnect.inc 의 LAN 재접속 분기를 elecpj 대응표에서 추적)
// 사용(elecpj 폴더에서): `node tools/port-map-seed.mjs --check`(기본, 원천과 다르면 종료 코드 1) · `node tools/port-map-seed.mjs --write`(행 추가·분류 갱신).
//   --write 는 이미 있는 행의 elec·base·status·note 를 보존하고, 원천에서 사라진 행은 지우지 않고 보고만 한다(사람 판단으로 정리).
// (2026-12-01 WB04-E1506: elecpj 구조 신설 때 추가)
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

// elecpj 폴더·저장소 최상위·원천 파일의 절대 경로다. (2026-12-01 WB04-E1506)
const ELECPJ_ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const REPO_ROOT = path.resolve(ELECPJ_ROOT, '..');
export const WEBPJ_MAP_PATH = path.join(REPO_ROOT, 'webpj', 'PORT_MAP.tsv');
export const ELEC_MAP_PATH = path.join(ELECPJ_ROOT, 'PORT_MAP.tsv');
export const ROOT_SERVER_DIR = path.join(REPO_ROOT, 'cpppj', 'src', 'root');

// webpj 제외 분류 → elecpj 분류 대응이다. legacy 는 elecpj 에서도 이식하지 않는다. (2026-12-01 WB04-E1506)
const CLASS_FROM_WEBPJ = new Map([['exclude-mp', 'mp'], ['exclude-edit', 'edit'], ['exclude-host', 'host'], ['exclude-legacy', 'legacy']]);

// webpj 대응표에서는 port(웹 몫 이식 완료)지만 웹에서 뺀 LAN·재접속 분기가 남아 elecpj 가 따로 추적해야 하는 cpppj 단위 목록이다.
// cpp 는 webpj 대응표의 cpp 열과 같게 쓰고 class 는 elecpj 분류다. 새 단위는 한 항목을 더한 뒤 `node tools/port-map-seed.mjs --write` 로 행을 만든다.
// webpj 가 나중에 이 단위를 제외 분류로 바꾸면 ① 원천이 맡으므로 webSplitUnits 가 건너뛴다.
// (2026-12-04 사용자 결정: webpj 에서는 단독 연결 감시만 port 인 UberReconnect.inc 의 LAN 재접속 분기를 EL-9e3 에서 판정하도록 추가)
const WEB_SPLIT_UNITS = [
    { cpp: 'cpppj/src/client/UberReconnect.inc', class: 'mp' },
    // 단독 웹 공장과 분리한 실제 LAN coordinator/Client 장기 장치·Native 기본표를 추적한다.
    { cpp: 'cpppj/src/client/ClientCampaignTransport.cpp', class: 'mp' },
    // 웹의 Session closure와 분리한 소켓 지연 큐의 장기 Native14F/현재 Runtime 수신을 추적한다.
    { cpp: 'cpppj/src/client/NativeLoginPacketReceivers.cpp', class: 'mp' },
    // 웹의 단기 gameplay callback과 분리한26개 장기 Native F를 추적한다.
    { cpp: 'cpppj/src/client/NativeGameplayPacketReceivers.cpp', class: 'mp' },
    // 웹 typed 건설 본문과 분리한8개 장기 Native F/실제 Client 설치를 추적한다.
    { cpp: 'cpppj/src/client/NativeConstructionPacketReceivers.cpp', class: 'mp' },
    // Carrier 고정 수신기는 웹 typed 분배와 제품 Native 수명을 별도로 추적한다.
    { cpp: 'cpppj/src/client/NativeCarrierPacketReceivers.cpp', class: 'mp' },
    // 웹 typed 부모와 분리한 Native 장기 송신/ProcessForm·Client 장치를 추적한다.
    { cpp: 'cpppj/src/client/RawSurfaceStorage.cpp', class: 'mp' },
    // 웹의 짧은 현재 대여와 분리한 NoWorld Host의 장기 기본 장치를 추적한다.
    { cpp: 'cpppj/src/client/RawProcessHostStorage.cpp', class: 'mp' },
    // 웹 typed 분배와 구분한 Native 현재 VT/전체 선택 DWORD·최초 자산 부모를 추적한다.
    { cpp: 'cpppj/src/o/SquidFormDispatch.cpp', class: 'mp' },
    // Native 공통 삭제의 현재 raw DWORD 선택과 typed 호환 분기를 추적한다.
    { cpp: 'cpppj/src/o/RawSquidDestroy.cpp', class: 'mp' },
    // Session 지역 보상과 분리한 Native HP/SP 장치·같은 장기 전역/보상 실행기를 추적한다.
    { cpp: 'cpppj/src/client/RawSurfaceReward.cpp', class: 'mp' },
    // Native Form의 실제 최초 장치/약한 통지와 장기 부모를 Session 지역 경로와 구분한다.
    { cpp: 'cpppj/src/client/RawSurfaceDepend.cpp', class: 'mp' },
    { cpp: 'cpppj/src/client/RawSurfaceGump.cpp', class: 'mp' },
    { cpp: 'cpppj/src/client/RawSurfaceContent.cpp', class: 'mp' },
    // 장기 Form 부모가 사용하는 Native 현재 TYPE/가상 삭제와 전체 선택 DWORD 본체를 추적한다.
    { cpp: 'cpppj/src/o/GumpFormHost.cpp', class: 'mp' },
    { cpp: 'cpppj/src/o/DependFormHost.cpp', class: 'mp' },
    { cpp: 'cpppj/src/o/ContentFormLifetime.cpp', class: 'mp' },
    // 실제 장기 자산 Pre의 Native 현재 선택/owner·공유 전역/비용/목록과 typed 장부를 구분한다.
    { cpp: 'cpppj/src/o/SquidDestroyLifecycle.cpp', class: 'mp' },
];

// 로컬 서버 소스 단위로 세는 확장자와, 한 묶음의 대표 파일을 고르는 우선순위다(.cpp → .h → .inc). (2026-12-01 WB04-E1506)
const SOURCE_EXTENSIONS = ['.cpp', '.h', '.inc'];

// 대응표 열 이름이다. webpj 대응표의 web 열 자리에 elecpj 모듈(elec)을 적는다. (2026-12-01 WB04-E1506)
const COLUMNS = ['cpp', 'class', 'elec', 'base', 'status', 'note'];

// 대응표 머리 주석이다. --write 가 매번 이 내용으로 다시 쓴다. (2026-12-01 WB04-E1506)
const HEADER = [
    '# elecpj 이식 대응표(WB04-E1506, 2026-12-01). webpj 공유 소스가 이식하지 않은 cpppj 단위만 한 행씩 둔다(나머지는 webpj/PORT_MAP.tsv).',
    '# 원천: webpj/PORT_MAP.tsv 의 exclude-mp→mp·exclude-edit→edit·exclude-host→host·exclude-legacy→legacy 행, webpj 에서는 port 지만 LAN 분기가 남은 분할 단위(web-split, 도구의 WEB_SPLIT_UNITS), cpppj/src/root(로컬 서버 R.exe)의 .cpp/.h/.inc 묶음→root.',
    '# 열: cpp(대표 파일)\tclass(mp/edit/host/legacy/root)\telec(elecpj 모듈, `;` 구분)\tbase(대조·판정한 cpppj 커밋)\tstatus(todo/partial/port/session/adapt/skip, 이식 안 함은 -)\tnote([출처] 사람 메모)',
    '# 행 추가·분류 갱신은 `node tools/port-map-seed.mjs --write`, 원천 대조는 `--check`(npm run port-map). elec·base·status·note 는 --write 가 보존한다.',
];

// 대응표 TSV 를 행 객체 배열로 읽는다. '#' 주석 줄과 빈 줄은 건너뛰고 첫 남은 줄을 열 이름으로 쓴다. (2026-12-01 WB04-E1506)
export function parseTsv(text) {
    const lines = text.split(/\r?\n/).filter((line) => line !== '' && !line.startsWith('#'));
    if (lines.length === 0) return [];
    const names = lines[0].split('\t');
    // 열 이름 다음의 각 줄을 열 이름 순서대로 객체로 바꾼다. (2026-12-01 WB04-E1506)
    return lines.slice(1).map((line) => {
        const cells = line.split('\t');
        return Object.fromEntries(names.map((name, index) => [name, cells[index] ?? '']));
    });
}

// webpj 대응표 본문에서 웹 제외 행만 골라 elecpj 분류를 붙인다. 순서는 webpj 대응표 순서를 따른다. (2026-12-01 WB04-E1506)
export function webpjExcludedUnits(webpjMapText) {
    return parseTsv(webpjMapText)
        .filter((row) => CLASS_FROM_WEBPJ.has(row.class))
        .map((row) => ({ cpp: row.cpp, class: CLASS_FROM_WEBPJ.get(row.class), source: row.class }));
}

// 로컬 서버 폴더의 파일 이름 목록을 소스 단위(확장자를 뺀 이름)로 묶어 대표 파일 하나씩 고른다. 이름순으로 정렬한다. (2026-12-01 WB04-E1506)
export function rootServerUnits(fileNames) {
    const groups = new Map();
    // 확장자가 소스 확장자인 파일만 이름별로 모은다(.rc 등 자원 파일은 단위가 아니다). (2026-12-01 WB04-E1506)
    for (const name of fileNames) {
        const extension = path.extname(name).toLowerCase();
        if (!SOURCE_EXTENSIONS.includes(extension)) continue;
        const stem = name.slice(0, -extension.length);
        if (!groups.has(stem)) groups.set(stem, new Set());
        groups.get(stem).add(extension);
    }
    return [...groups.keys()].sort().map((stem) => {
        const extension = SOURCE_EXTENSIONS.find((candidate) => groups.get(stem).has(candidate));
        return { cpp: `cpppj/src/root/${stem}${extension}`, class: 'root', source: 'root-server' };
    });
}

// webpj 대응표에 웹 몫(제외 분류가 아닌 행)으로 올라 있는 분할 단위만 골라 출처 태그 web-split 을 붙인다. 목록 순서를 따른다.
// webpj 대응표에 없는 단위는 건너뛰므로, 이미 elecpj 대응표에 있던 행이면 --check 가 '원천에 없음'으로 알린다.
// units 는 시험에서 목록을 바꿔 넣을 때만 준다. (2026-12-04 사용자 결정으로 추가)
export function webSplitUnits(webpjMapText, units = WEB_SPLIT_UNITS) {
    const webClassByCpp = new Map(parseTsv(webpjMapText).map((row) => [row.cpp, row.class]));
    return units
        .filter((unit) => webClassByCpp.has(unit.cpp) && !CLASS_FROM_WEBPJ.has(webClassByCpp.get(unit.cpp)))
        .map((unit) => ({ cpp: unit.cpp, class: unit.class, source: 'web-split' }));
}

// 원천에서 기대하는 행 목록을 만든다. 새 행의 기본 status 는 todo(legacy 는 -)이고 note 는 출처 태그다.
// 순서는 ① webpj 제외 행 → ③ 분할 단위 → ② 로컬 서버 단위다. (2026-12-01 WB04-E1506, 2026-12-04 ③ 분할 단위 추가)
export function expectedRows({ webpjMapText, rootFiles }) {
    return [...webpjExcludedUnits(webpjMapText), ...webSplitUnits(webpjMapText), ...rootServerUnits(rootFiles)].map((unit) => ({
        cpp: unit.cpp, class: unit.class, elec: '', base: '', status: unit.class === 'legacy' ? '-' : 'todo', note: `[${unit.source}]`,
    }));
}

// 기대 행과 현재 대응표를 대조한다. missing 은 대응표에 없는 원천 단위, extra 는 원천에서 사라진 행, classChanged 는 분류가 달라진 행이다. (2026-12-01 WB04-E1506)
export function compareRows(expected, current) {
    const currentByCpp = new Map(current.map((row) => [row.cpp, row]));
    const expectedByCpp = new Map(expected.map((row) => [row.cpp, row]));
    return {
        missing: expected.filter((row) => !currentByCpp.has(row.cpp)).map((row) => row.cpp),
        extra: current.filter((row) => !expectedByCpp.has(row.cpp)).map((row) => row.cpp),
        classChanged: expected.filter((row) => currentByCpp.has(row.cpp) && currentByCpp.get(row.cpp).class !== row.class).map((row) => row.cpp),
    };
}

// 기대 행에 현재 대응표의 사람 기록(elec·base·status·note)을 덮어 합친다. 원천에서 사라진 현재 행은 뒤에 그대로 남긴다. (2026-12-01 WB04-E1506)
export function mergeRows(expected, current) {
    const currentByCpp = new Map(current.map((row) => [row.cpp, row]));
    const merged = expected.map((row) => {
        const kept = currentByCpp.get(row.cpp);
        return kept ? { ...row, elec: kept.elec, base: kept.base, status: kept.status, note: kept.note } : row;
    });
    const expectedKeys = new Set(expected.map((row) => row.cpp));
    return [...merged, ...current.filter((row) => !expectedKeys.has(row.cpp))];
}

// 행 목록을 머리 주석·열 이름과 함께 TSV 본문으로 만든다(LF 줄바꿈, 마지막 줄바꿈 포함). (2026-12-01 WB04-E1506)
export function formatTsv(rows) {
    return [...HEADER, COLUMNS.join('\t'), ...rows.map((row) => COLUMNS.map((name) => row[name] ?? '').join('\t'))].join('\n') + '\n';
}

// 분류별·상태별 행 수를 한 줄 요약 문자열로 만든다. (2026-12-01 WB04-E1506)
export function summarize(rows) {
    const count = (key) => Object.entries(rows.reduce((totals, row) => ({ ...totals, [row[key]]: (totals[row[key]] ?? 0) + 1 }), {})).map(([name, total]) => `${name} ${total}`).join(', ');
    return `대응표 ${rows.length}행 — 분류: ${count('class')} / 상태: ${count('status')}`;
}

// 원천 두 개를 읽어 기대 행을 만든다. (2026-12-01 WB04-E1506)
export function loadExpected() {
    return expectedRows({ webpjMapText: fs.readFileSync(WEBPJ_MAP_PATH, 'utf8'), rootFiles: fs.readdirSync(ROOT_SERVER_DIR) });
}

// 명령줄 실행 본체다. --write 면 합친 대응표를 쓰고, 아니면 대조 결과를 출력하고 차이가 있으면 종료 코드 1 을 돌려준다. (2026-12-01 WB04-E1506)
function main(argv) {
    const expected = loadExpected();
    const current = fs.existsSync(ELEC_MAP_PATH) ? parseTsv(fs.readFileSync(ELEC_MAP_PATH, 'utf8')) : [];
    const diff = compareRows(expected, current);
    if (argv.includes('--write')) {
        const merged = mergeRows(expected, current);
        fs.writeFileSync(ELEC_MAP_PATH, formatTsv(merged), 'utf8');
        console.log(`${ELEC_MAP_PATH} 갱신: 추가 ${diff.missing.length}, 분류 변경 ${diff.classChanged.length}, 원천에 없는 행 ${diff.extra.length}(보존)`);
        console.log(summarize(merged));
        return 0;
    }
    console.log(summarize(current));
    // 차이 종류별로 해당 행을 한 줄씩 보고한다. (2026-12-01 WB04-E1506)
    for (const [kind, label] of [['missing', '원천에만 있음(--write 필요)'], ['extra', '원천에 없음(사람 확인)'], ['classChanged', '분류 변경(--write 필요)']]) {
        // 차이 종류마다 해당하는 cpp 파일 경로를 한 줄씩 출력한다.
        for (const cpp of diff[kind]) console.log(`${label}\t${cpp}`);
    }
    const total = diff.missing.length + diff.extra.length + diff.classChanged.length;
    console.log(total === 0 ? '원천과 일치합니다.' : `원천과 ${total}행 다릅니다.`);
    return total === 0 ? 0 : 1;
}

if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) process.exitCode = main(process.argv.slice(2));
