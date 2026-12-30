// 창 없는 cpppj 시나리오 모델을 관측해 작은 SHA fixture를 만들고 같은 입력의 JS 결과와 대조한다.
// 사용: node tools/scenario-model-oracle.mjs CPP도구.exe [fixture.json] [결과 폴더]
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import { execFileSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import { scenarioDigest, makeScenarioOriginalReader, scenarioSampleBytes, scenarioModelRows, normalizeScenarioNativeRows } from '../tests/scenario-model-oracle-support.mjs';

// 생성 경로는 elecpj 안의 명시 검사 자료이며 원본은 읽기만 한다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), repo = path.dirname(root), executable = path.resolve(process.argv[2]), fixturePath = path.resolve(process.argv[3] ?? path.join(root, 'tests/fixtures/editor-scenario-model-cpp.json')), output = path.resolve(process.argv[4] ?? path.join(root, 'out/e1621-model-oracle'));
// 기존 CPP 선정32개 대본을 같은 이름/조회 우선순위로 검증한다.
const names = ['TEST01', 'Duel', 'BC3Acid_Bar', 'Tutorial1', 'Tutorial2', 'Tutorial3', 'Tutorial4', 'Tutorial5', 'Tutorial6', 'TheWarBegins', 'SaveTheIsland', 'MasterOfWhirligigs', 'BreakingThrough', 'EnemyTerritory', 'FinalConfrontation', 'FragileFortune', 'RunForIt', 'ThunderingPower', 'DissolvedAlliance', 'GuardMyBack', 'DemoStormRages', 'BC1Menu', 'BC2Bridging', 'BC4Bow_Rush', 'BC5Walkers', 'BC8Mows', 'BC9Sun_Bars', 'BCSSun_Bars', 'BCFury', 'GuideBattle', 'GuideFW1', 'TpVsetup'];
// 값/출처/부분 거부의 명시 입력이다. 기대 결과는 아래 Native 실행에서만 얻는다.
const common = '[Header]\nmyStartMoney=4294967295tail\nmyTech="sunWalker;windBattery"\naiStartMoney=8000\nai2StartMoney=""\naiOff=1\nai2Off=0\naiTech=all\nai2Tech=""\naiColor=red\nai2Color=none\naiAllyList="1;3"\nai2AllyList="4"\naiAbility="!BUILD_BRIDGES"\nai2Ability="BUILD_BRIDGES"\n[A.]\nold\n[END]\n';
const samples = [
    ...names.map((original) => ({ id: 'original-' + original, original })),
    { id: 'default', text: '[Header]\n' }, { id: 'common-owner', text: common, context: { localOwner: 3, startingSp: 100, stuffRefreshRate: 9 } },
    { id: 'dynamic', text: '[Header]\nmyStartMoney={external.money|23}\nai2Tech={external.tech|all}\naiAbility=UNKNOWN_LEGACY\n[A.]\n$while={unknown}\n' },
    { id: 'staged', text: '[Header]\nmyStartMoney={external.money|23}\naiTech={external.tech|sunWalker}\n', staged: true },
    { id: 'cp1252', text: '[Header]\ntitle=caf\xe9\nai2Name=caf\xe9\n' },
    { id: 'xor', text: '[Header]\nmyStartMoney=-1tail\naiColor=orange\n', encoding: 'xor' },
    { id: 'unicode', text: '[Header]\ntitle="한글 제목"\nai2Name="가나다라마바사"\n', encoding: 'utf8' },
    { id: 'nan', text: '[Header]\naiTimeBetweenMoves=nan\nai2TimeBetweenMoves=-nan\nai3TimeBetweenMoves=nan(ind)\nai4TimeBetweenMoves=nan(snan)\nai5TimeBetweenMoves=-nan(snan)\nai6TimeBetweenMoves=nan(foo)\nai7TimeBetweenMoves=inf\nai8TimeBetweenMoves=-infinity\n' },
    { id: 'rate-bits', text: '[Header]\naiTimeBetweenMoves=0.0078125\nai2TimeBetweenMoves=-0.0078125\nai3TimeBetweenMoves=1e38\nai4TimeBetweenMoves=-0\nai5TimeBetweenMoves=0x1.000001p0\nai6TimeBetweenMoves=0x0p999999\nai7TimeBetweenMoves=0x3p-1076\nai8TimeBetweenMoves=0x1' + '0'.repeat(300) + 'p-1200\n' },
];
// 새 입력/상속/브리핑을 각각 원문 사본 하나에서 실행해 거부 전후 identity도 독립 관측한다.
const operations = [['myStartMoney', '+2147483647'], ['myStartMoney', '-2147483648'], ['myStartMoney', '2147483648'], ['myStartMoney', '+-1'], ['myStartMoney', ' 1'], ['myTech', 'sunWalker;windBattery'], ['myTech', 'all;;sunWalker'], ['myTech', 'notARealType'], ['myTech', 'deny'], ['techAllowed', 'deny;all;allow;sunWalker'], ['techAllowed', 'x'.repeat(512)], ['ai2Name', '가나다라마바사'], ['ai2Name', '가나다라마바사아'], ['ai2Name', 'n'.repeat(30)], ['ai2Color', 'blue'], ['ai2Color', 'none'], ['ai2Color', 'cyan'], ['ai2TimeBetweenMoves', '1.5'], ['ai2TimeBetweenMoves', ' 1.5'], ['ai2TimeBetweenMoves', '1 '], ['ai2TimeBetweenMoves', 'inf'], ['ai2TimeBetweenMoves', 'nan'], ['ai2TimeBetweenMoves', '3.5e38'], ['ai2TimeBetweenMoves', '3.4028234663852886e38'], ['ai2TimeBetweenMoves', '-0x0p999999'], ['ai2TimeBetweenMoves', '0x1' + '0'.repeat(300) + 'p-1200'], ['ai2AllyList', '1;3;8'], ['ai2AllyList', '9'], ['ai2AllyList', '0'], ['ai2AllyList', '1;'], ['ai2AllyList', Array(11).fill('1').join(';')], ['ai2Ability', '!BUILD_BRIDGES'], ['ai2Ability', 'GUESS_ABILITY'], ['ai2Ability', '!'], ['ai0Name', 'name'], ['ai9Name', 'name'], ['ai01Name', 'name'], ['unknown', '1'], ['myAllyList', '2'], ['missionType', 'Battle'], ['missionType', 'invalid'], ['title', '한글 {literal}` "제목"'], ['@inherit:2:Off', ''], ['@inherit:2:Ability', ''], ['@briefing', '<h2>한글 안내</h2>\n$Button=Go!,DoNothing,0\n'], ['@briefing', '[Wrong]\nnew'], ['ai2Off', '0']];
for (const [index, operation] of operations.entries()) samples.push({ id: 'operation-' + String(index).padStart(2, '0'), text: common, operation }); // 동일 원문으로 각 선택 경계를 독립 실행한다.

// 큰 정적 라이브러리도 스트리밍으로 fingerprint하여 읽기 메모리를 제한한다.
async function digestFile(file) { const hash = crypto.createHash('sha256'); for await (const bytes of fs.createReadStream(file)) hash.update(bytes); return hash.digest('hex'); }
// 원본 자료를 읽는 함수와 사례 기록 목록을 준비하고 출력 폴더를 만든다.
const original = makeScenarioOriginalReader(), records = []; fs.mkdirSync(output, { recursive: true });
for (const sample of samples) { // CPP 결과를 먼저 기록하고 JS 값과 같은 모든 행/바이트를 비교한다.
    // 사례의 입력 바이트와 실행 전 해시, 작업 폴더를 마련한다.
    const bytes = scenarioSampleBytes(sample, original), before = scenarioDigest(bytes), directory = path.join(output, sample.id); fs.mkdirSync(directory, { recursive: true });
    // 입력과 C++ 결과 파일 경로, 기본값에 사례 값을 덮은 실행 조건을 정한다.
    const input = path.join(directory, 'input.english'), native = path.join(directory, 'native.tsv'), context = { localOwner: 1, startingSp: 2500, stuffRefreshRate: 3, ...sample.context }; fs.writeFileSync(input, bytes);
    // C++ 관측 실행에 넘길 인자 목록이다.
    const args = [input, native, String(context.localOwner), String(context.startingSp), String(context.stuffRefreshRate)];
    if (sample.operation || sample.staged) args.push(sample.operation ? Buffer.from(sample.operation[0]).toString('hex') : '-', sample.operation ? Buffer.from(sample.operation[1]).toString('hex') : '-');
    if (sample.staged) args.push('staged');
    execFileSync(executable, args, { timeout: 30000, windowsHide: true });
    // C++ 결과와 JS 모델 결과를 같은 형식의 행으로 만든다.
    const nativeRaw = fs.readFileSync(native, 'utf8'), expected = normalizeScenarioNativeRows(nativeRaw), actual = scenarioModelRows(sample, bytes); fs.writeFileSync(path.join(directory, 'javascript.tsv'), actual);
    // CPP와 JS 결과가 처음 달라지는 행 번호를 찾아 오류로 알린다.
    if (expected !== actual) { const first = expected.split('\n').findIndex((line, index) => line !== actual.split('\n')[index]); throw new Error(sample.id + ' CPP/JS 불일치 행' + (first + 1) + '\nCPP: ' + expected.split('\n')[first] + '\nJS: ' + actual.split('\n')[first]); }
    if (scenarioDigest(bytes) !== before || scenarioDigest(fs.readFileSync(input)) !== before || (sample.original && scenarioDigest(original(sample.original)) !== before)) throw new Error('검사 입력 변경: ' + sample.id);
    // C++ 결과에서 operation 행을 찾아 탭으로 나눈다.
    const operation = nativeRaw.replace(/\r\n/gu, '\n').split('\n').find((line) => line.startsWith('operation\t'))?.split('\t');
    records.push({ ...sample, inputSha256: before, nativeSha256: scenarioDigest(expected), rows: expected.trimEnd().split('\n').length, operationErrorHex: operation?.[2] !== '-' ? operation?.[2] : undefined });
}
// 대조에 쓴 C++ 원천 파일 이름 목록과 해시 저장 객체다.
const sources = ['cpppj/src/client/EditorScenarioModel.cpp', 'cpppj/src/client/EditorScenarioModel.h', 'cpppj/src/client/ScenarioDocument.cpp', 'cpppj/src/o/RawMissionAiSettings.cpp'], sourceSha256 = {};
for (const source of sources) sourceSha256[source] = await digestFile(path.join(repo, source)); // 대조한 실제 CPP 원문의 해시를 출처로 남긴다.
// 실행 파일, 라이브러리, 원천의 해시와 사례를 담는 fixture다.
const fixture = { schema: 1, cppBase: execFileSync('git', ['log', '-1', '--format=%H', '--', sources[0]], { cwd: repo, encoding: 'utf8', windowsHide: true }).trim(), oracleSha256: await digestFile(executable), librarySha256: await digestFile(path.join(repo, 'cpppj/build/lib/Release/netstorm.lib')), sourceSha256, cases: records };
fs.mkdirSync(path.dirname(fixturePath), { recursive: true }); fs.writeFileSync(fixturePath, JSON.stringify(fixture, null, 2) + '\n', 'utf8'); console.log(JSON.stringify({ cases: records.length, originals: names.length, rows: records.reduce((sum, item) => sum + item.rows, 0), fixtureSha256: scenarioDigest(fs.readFileSync(fixturePath)) }));
