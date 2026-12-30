// 빈 사용자 루트의 첫 Edit 목록과 재진입/재시작을 계측한다. 게임 창을 열지 않으며 설치 입력은 읽기만 한다.
// 사용: node elecpj/tools/measure-editor-import.mjs <결과 폴더> [설치 맵 루트] [앱 루트]. 생략하면 개발 설치를 읽으며 패키지는 resources/editor-maps와 resources/app을 지정한다.
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createHash } from 'node:crypto';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
// 메인 프로세스와 같은 파일/목록 장치를 빌리고 출력은 명시한 새 폴더로 제한한다.
const require = createRequire(import.meta.url), root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
const output = path.resolve(process.argv[2] ?? path.join(root, 'elecpj/out/editor-import-' + Date.now()));
const sourceRoot = path.resolve(process.argv[3] ?? path.join(root, 'originals'));
// 패키지는 복사된 main/host 번들을 직접 실행해 개발 코드로 패키지 검증을 대신하지 않는다.
const hostRoot = path.resolve(process.argv[4] ?? path.join(root, 'elecpj'));
const { EditorCatalogWorkspace, EDITOR_LEDGER } = require(path.join(hostRoot, 'main/editor-catalog-workspace.js'));
const { EditorCatalogDevice } = require(path.join(hostRoot, 'main/editor-catalog-ipc.js'));
if (!fs.statSync(path.join(sourceRoot, 'd')).isDirectory()) throw new Error('설치 맵 입력의 d 폴더가 없습니다: ' + sourceRoot);
if (fs.existsSync(output)) throw new Error('계측은 비어 있는 새 결과 폴더가 필요합니다: ' + output);
fs.mkdirSync(output, { recursive: true });

// 같은 루트의 파일 경로·크기·SHA-256을 정렬해 비교한다. 심볼릭 링크는 읽지 않는다.
function snapshot(directory) {
    const rows = [];
    // 실제 일반 파일만 재귀 방문하며 읽기 전용 입력과 작업본을 같은 방식으로 검사한다.
    function visit(current) {
        if (!fs.existsSync(current)) return;
        // 디렉터리 열거의 OS 순서는 제품에 맡기고 진단 snapshot만 정렬한다.
        for (const item of fs.readdirSync(current, { withFileTypes: true })) {
            const file = path.join(current, item.name);
            if (item.isDirectory()) visit(file);
            else if (item.isFile()) { const bytes = fs.readFileSync(file); rows.push([path.relative(directory, file).split(path.sep).join('/'), bytes.length, createHash('sha256').update(bytes).digest('hex')]); }
            else throw new Error('계측 입력의 링크/특수 파일: ' + file);
        }
    }
    visit(directory); return rows.sort(([left], [right]) => left.localeCompare(right, 'en'));
}

// 맵이 없는 정상 입력에서는 장부도 생성되지 않는다. 부재만 null로 구분하고 권한/읽기 오류는 보존한다.
function ledgerBytes() {
    try { return fs.readFileSync(path.join(roots.metadataRoot, EDITOR_LEDGER)); }
    catch (error) { if (error.code === 'ENOENT') return null; throw error; }
}

// 실제 fs 복사 호출만 관찰한다. 원래 인수·반환/예외·파일 순서·장부 쓰기를 바꾸지 않는다.
const io = Object.create(fs), copies = [];
io.copyFileSync = (source, target, ...args) => {
    const start = performance.now(), result = fs.copyFileSync(source, target, ...args);
    copies.push({ name: path.relative(sourceRoot, source), bytes: fs.statSync(source).size, milliseconds: performance.now() - start }); return result;
};
// 목록 장치와 같은 workspace를 공유하며 enumerate 시간과 호출 횟수만 덧붙인다.
const roots = { sourceRoot, workRoot: path.join(output, 'UserData/CustomMaps'), metadataRoot: path.join(output, 'UserData/Editor'), protectedRoots: [path.join(root, 'originalCD')] };
// 열거 실행 기록을 모을 배열과 현재 열어 둔 목록 장치를 담는 변수다.
let enumerations = [], device;
// 재시작에서는 새 장치가 같은 durable 장부를 읽도록 기존 장치를 반납한다.
function open() {
    const workspace = new EditorCatalogWorkspace({ ...roots, io }), original = workspace.enumerate.bind(workspace);
    workspace.enumerate = (pattern) => { const start = performance.now(); try { return original(pattern); } finally { enumerations.push({ pattern, milliseconds: performance.now() - start }); } };
    return new EditorCatalogDevice(roots, { workspace });
}

// 실제 목록 요청의 복사/열거/분류·전체 시간을 구분하며 같은 전체 행 순서를 기록한다.
function list(label) {
    const first = copies.length; enumerations = []; const start = performance.now();
    const result = device.list({ refresh: true }), milliseconds = performance.now() - start, batch = copies.slice(first);
    return { label, milliseconds, enumerateMilliseconds: enumerations.reduce((sum, item) => sum + item.milliseconds, 0), enumerations,
        copyMilliseconds: batch.reduce((sum, item) => sum + item.milliseconds, 0), copied: batch.length, copiedBytes: batch.reduce((sum, item) => sum + item.bytes, 0), rows: result.rows };
}

// 보호 입력과 첫 결과를 보관하고 재진입/프로세스 수명 재시작이 파일/장부/목록을 바꾸지 않는지 확인한다.
const sourceBefore = snapshot(sourceRoot), report = { sourceRoot, hostRoot, output, platform: process.platform, node: process.version, runs: [] };
try {
    device = open(); report.runs.push(list('first'));
    // 첫 목록 직후의 작업 파일 상태와 장부 바이트를 남겨 재진입·재시작 뒤와 비교한다.
    const files = snapshot(roots.workRoot), ledger = ledgerBytes();
    report.runs.push(list('second')); device.dispose(); device = open(); report.runs.push(list('restart'));
    // 완료된 장부는 재진입/재시작 시 복사도 목록 순서 변경도 만들지 않아야 한다.
    for (const run of report.runs.slice(1)) { assert.equal(run.copied, 0); assert.deepEqual(run.rows, report.runs[0].rows); }
    assert.deepEqual(snapshot(roots.workRoot), files); assert.deepEqual(ledgerBytes(), ledger);
    assert.deepEqual(snapshot(sourceRoot), sourceBefore);
    report.protectedFiles = sourceBefore.length; report.files = files; report.copies = copies; report.ledgerSha256 = ledger === null ? null : createHash('sha256').update(ledger).digest('hex'); report.passed = true;
} catch (error) { report.error = error.stack ?? String(error); process.exitCode = 1; }
finally { device?.dispose(); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2) + '\n', 'utf8'); }
console.info(JSON.stringify({ output, passed: report.passed ?? false, runs: report.runs.map(({ rows, ...run }) => ({ ...run, total: rows.length })) }, null, 2));
