// 실제 CPP 컨트롤러의 페이지/입력/저장 바이트를 관측해 작은 해시 fixture로 고정한다.
// 사용: node tools/scenario-controller-oracle.mjs CPP도구.exe [fixture.json] [출력 폴더]
import fs from 'node:fs';
import path from 'node:path';
import { execFileSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import { scenarioDigest, makeScenarioOriginalReader, scenarioSampleBytes } from '../tests/scenario-model-oracle-support.mjs';
import { normalizeScenarioControllerRows, scenarioControllerRows } from '../tests/scenario-controller-oracle-support.mjs';

// 결과/복사 입력은 elecpj/out 아래에만 생성하고 원본은 읽기만 한다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), repo = path.dirname(root), executable = path.resolve(process.argv[2]), target = path.resolve(process.argv[3] ?? path.join(root, 'tests/fixtures/editor-scenario-controller-cpp.json')), output = path.resolve(process.argv[4] ?? path.join(root, 'out/e1622-controller-oracle'));
// 실제 저장까지 이르는 명시 조작이다. 기대값은 아래 Native 실행에서만 취득한다.
const edit = [['apply', 4, '9876'], ['apply', 5, 'Priest;Temple'], ['apply', 64, '한글 AI'], ['apply', 69, '1;3'], ['apply', 67, '0'], ['apply', 4096, '<h2>한글 안내</h2>\n$Button=Go!,DoNothing,0\n'], ['save', 1]];
const legacy = '[Header]\r\ntitle="긴 제목~메뉴 서식\n다음 줄"\r\nmyStartMoney={external.money|23}\r\nmyTech=OLD_UNKNOWN\r\naiStartMoney=8000\r\nai2Off=0\r\naiAllyList=1\r\nai2AllyList=3\r\nunknown={x}\r\n[A.]\r\nold\r\n[Won.]\r\nkeep\r\n[END]\r\n';
const samples = [
    { id: 'default-edit-save', missing: true, actions: edit },
    { id: 'test01-read', original: 'TEST01' }, { id: 'duel-edit-save', original: 'Duel', actions: edit },
    { id: 'xor-noop', text: '[Header]\nmyStartMoney=1\n[A.]\nold\n', encoding: 'xor', actions: [['save', 1]] },
    { id: 'cp1252-save', text: '[Header]\ntitle=caf\xe9\nmyStartMoney=7\n[A.]\nold\n', actions: [['apply', 4, '9'], ['save', 1]] },
    { id: 'legacy-raw-inherit', text: legacy, encoding: 'utf8', owner: 3, actions: [['apply', 4, '{external.money|23}'], ['apply', 67, '0'], ['inherit', 67], ['inherit', 0x205], ['save', 1]] },
    { id: 'invalid-input', missing: true, actions: [['apply', 4, '2147483648'], ['apply', 5, 'unknown'], ['apply', 64, '가나다라마바사아'], ['apply', 4096, '[Wrong]\nbody'], ['apply', 4096, 'x'.repeat(1000)], ['inherit', 4], ['apply', 12, 'x'], ['page', 19], ['save', 1]] },
    { id: 'limits-preview', text: '[Header]\ntitle=' + '가'.repeat(61) + '\nai2Name=' + 'n'.repeat(30) + '\n[A.]\n' + 'x'.repeat(1001) + '\n[END]\n', encoding: 'utf8', actions: [['apply', 0, 'new'], ['apply', 64, 'new'], ['apply', 4096, 'new']] },
    { id: 'unsupported-display', text: '[Header]\ntitle="emoji 😀"\n[A.]\nold\n', encoding: 'utf8', actions: [['apply', 0, 'new'], ['apply', 4, '42'], ['save', 1]] },
    { id: 'korean-override', text: '[Header]\nmyStartMoney=20\n[A.]\n한국어\n', encoding: 'utf8', mode: 'korean', actions: edit },
    { id: 'english-fallback', text: '[Header]\nmyStartMoney=10\n[A.]\nEnglish\n', mode: 'fallback', actions: edit },
    { id: 'read-only-source', text: '[Header]\nmyStartMoney=10\n[A.]\narchive\n', mode: 'archive', actions: edit },
    { id: 'deleted-explicit', missing: true, mode: 'deleted', actions: [['apply', 4, '12'], ['save', 0], ['save', 1]] },
    { id: 'atomic-retry', text: '[Header]\nmyStartMoney=7\n[A.]\nold\n', actions: [['apply', 4, '9'], ['fail', 1], ['save', 1], ['fail', 0], ['save', 1], ['apply', 4, '11'], ['save', 1]] },
    { id: 'concurrent-change', text: '[Header]\nmyStartMoney=7\n[A.]\nold\n', actions: [['apply', 4, '9'], ['external', 0, '[Header]\nmyStartMoney=99\n'], ['save', 1]] },
    { id: 'concurrent-delete', text: '[Header]\nmyStartMoney=7\n[A.]\nold\n', actions: [['apply', 4, '9'], ['erase', 0], ['save', 1]] },
];
// 원본 자료를 읽는 함수와 사례 결과 목록을 준비하고 출력 폴더를 만든다.
const original = makeScenarioOriginalReader(), cases = []; fs.mkdirSync(output, { recursive: true });
for (const sample of samples) { // 실제 Native 결과를 먼저 기록한 뒤 JS의 모든 행을 대조한다.
    // 사례의 입력 바이트, 실행 전 해시, 작업 폴더를 마련한다.
    const bytes = sample.missing ? null : scenarioSampleBytes(sample, original), before = bytes === null ? null : scenarioDigest(bytes), directory = path.join(output, sample.id); fs.mkdirSync(directory, { recursive: true });
    // C++ 실행에 넘길 입력, 결과, 동작 파일 경로다.
    const input = path.join(directory, 'input.english'), native = path.join(directory, 'native.tsv'), actions = path.join(directory, 'actions.tsv');
    if (bytes !== null) fs.writeFileSync(input, bytes);
    fs.writeFileSync(actions, (sample.actions ?? []).map(([command, field = 0, value = '']) => [command, field, Buffer.from(value).toString('hex')].join('\t')).join('\n') + (sample.actions?.length ? '\n' : ''));
    execFileSync(executable, [bytes === null ? '-' : input, native, actions, sample.mode ?? 'english', String(sample.owner ?? 1)], { windowsHide: true, timeout: 30000 });
    // C++ 결과를 정규화하고 같은 입력의 JS 결과를 만들어 비교할 준비를 한다.
    const raw = fs.readFileSync(native, 'utf8'), expected = normalizeScenarioControllerRows(raw), actual = scenarioControllerRows(sample, bytes); fs.writeFileSync(path.join(directory, 'javascript.tsv'), actual);
    // CPP와 JS 결과가 처음 달라지는 행 번호를 찾아 오류로 알린다.
    if (expected !== actual) { const first = expected.split('\n').findIndex((line, index) => line !== actual.split('\n')[index]); throw new Error(sample.id + ' CPP/JS 불일치 행' + (first + 1) + '\nCPP: ' + expected.split('\n')[first] + '\nJS: ' + actual.split('\n')[first]); }
    if (bytes !== null && (scenarioDigest(bytes) !== before || scenarioDigest(fs.readFileSync(input)) !== before || (sample.original && scenarioDigest(original(sample.original)) !== before))) throw new Error('검사 입력 변경');
    cases.push({ ...sample, inputSha256: before, nativeSha256: scenarioDigest(expected), rows: expected.trimEnd().split('\n').length, nativeErrorRows: raw.replace(/\r\n/gu, '\n').split('\n').filter((line) => /^(?:editerror|pageerror)\t/u.test(line) || (line.startsWith('operation\t') && !line.endsWith('\t-'))) });
}
// 대조한 컨트롤러 원천 파일과 그 해시를 담는 객체다.
const sources = ['cpppj/src/client/EditorScenarioController.cpp', 'cpppj/src/client/EditorScenarioController.h'], sourceSha256 = {};
for (const source of sources) sourceSha256[source] = scenarioDigest(fs.readFileSync(path.join(repo, source))); // 대조한 실제 컨트롤러의 원문 출처다.
// 컨트롤러 원천의 마지막 커밋, 실행 파일과 원천 해시, 사례를 담는 fixture다.
const fixture = { schema: 1, cppBase: execFileSync('git', ['log', '-1', '--format=%H', '--', sources[0]], { cwd: repo, encoding: 'utf8', windowsHide: true }).trim(), oracleSha256: scenarioDigest(fs.readFileSync(executable)), sourceSha256, cases };
fs.writeFileSync(target, JSON.stringify(fixture, null, 2) + '\n'); console.log(JSON.stringify({ cases: cases.length, rows: cases.reduce((sum, item) => sum + item.rows, 0), fixtureSha256: scenarioDigest(fs.readFileSync(target)) }));
