// 현재 CPP 콘솔 오라클의 실제결과를 새고정fixture로 수집한다. 게임/GUI/외부통신은 사용하지 않는다.
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import { execFileSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

// 작업루트와 CLI에서 지정한 콘솔실행파일·새관측파일 경로다.
const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
const args = process.argv.slice(2);
// 필수 옵션값만 읽고 임의명령문을 조합하지 않는다.
function option(name) { const at = args.indexOf(name); if (at < 0 || !args[at + 1]) throw new Error('필수옵션: ' + name); return args[at + 1]; }
// 파일/입력의 원문 SHA-256을 기록한다.
function hash(bytes) { return crypto.createHash('sha256').update(bytes).digest('hex'); }
// 실제읽기부모가 검증할 고정10BYTE와lowWORD·세표준비트블록을 파일입력으로 만든다.
function encodedPayload() {
    const bytes = Buffer.alloc(276); bytes.set([0x34, 0x12, 0x78, 0x56, 42, 7, 255, 255, 255, 255, 0x34, 0x12]); let at = 12;
    for (const value of [42, 0x1234, 0x5678]) { // 비트당직렬화폭은 포맷의8BYTE·8WORD·16DWORD다.
        // 32개 비트 위치를 폭 1, 2, 4바이트 필드로 나눠 값의 비트를 차례로 적는다.
        for (let bit = 0; bit < 32; bit++) { const width = bit < 8 ? 1 : bit < 16 ? 2 : 4, mask = (2 ** bit) >>> 0; bytes.writeUIntLE((value & mask) >>> 0, at, width); at += width; }
    }
    return bytes;
}

// 출력기대값을 사용하지 않고 원시입력만 구성한다.
const cases = [], sources = [];
// 입력11열은 id/post/editor/meta/minimum/slot/owner/seed/depth/payload/mutation이다.
function add(id, payload, changes = {}) { const value = { post: 0, editor: 0, meta: 0, minimum: 0, slot: 1, owner: 1, seed: 0xabcd0000, depth: 3, mode: 'none', ...changes }; cases.push([id, value.post, value.editor, value.meta, value.minimum, value.slot, value.owner, value.seed, value.depth, payload.length ? payload.toString('hex') : '-', value.mode].join('\t')); }
// 기존 원본writer의 관측출력은 새reader의 파일입력으로만 사용한다.
for (const file of ['fort-core-write-x86.tsv', 'fort-core-write-extra-x86.tsv', 'fort-core-write-callbacks-x86.tsv']) {
    // 읽을 fixture의 상대 경로와 내용이며 출처 해시를 sources에 남긴다.
    const relative = 'cpppj/tests/fixtures/' + file, bytes = fs.readFileSync(path.join(ROOT, relative)); sources.push({ path: relative, sha256: hash(bytes) });
    // fixture에서 주석과 빈 줄을 뺀 탭 분리 행 목록이다.
    const rows = bytes.toString('utf8').split(/\r?\n/u).filter((line) => line && !line.startsWith('#')).map((line) => line.split('\t'));
    rows.forEach((row, index) => { if (row[2] === 'normal' && row[5] !== '-' && row[5].length >= 24) add(file + ':' + index, Buffer.from(row[5], 'hex')); });
}
// 경계 길이·자연관문·최소병합·현재포인터 변경과 선택예외를 별도로 준비한다.
const payload = encodedPayload();
for (const length of [0, 3, 9, 10, 11, 12, 13, 19, 20, 99, 100, 101, 188, 276]) for (const minimum of [0, 1]) add(`length:${length}:min:${minimum}`, payload.subarray(0, length), { minimum }); // 물리꼬리를 늘리지 않는다.
for (const change of [{ post: 1, slot: 9 }, { editor: 0x80000000, slot: 9 }, { meta: 1 }, { slot: 0 }, { slot: 9 }, { owner: 8 }, { owner: 0 }, { depth: 0xffffffff }]) add('gate:' + cases.length, payload, change); // slot과owner를같게정규화하지않는다.
for (const mode of ['assert-cache', 'assert-throw', 'rank-cache', 'rank-short', 'rank-meta0', 'rank-seed', 'rank-throw', 'seed-throw', 'depth-start-throw', 'depth-end-throw']) for (const meta of [0, 1]) add(`effect:${mode}:${meta}`, payload, { mode, meta, minimum: 1 }); // 현재값변경은CPP의실제callback에서만일어난다.
for (const mode of ['none', 'invalid-cache', 'invalid-throw']) { const corrupt = Buffer.from(payload); corrupt[12] ^= 1; add('corrupt:' + mode, corrupt, { mode }); } // 첫무결성비트만변경한다.

// 콘솔오라클을 별도입출력파일로 실행하고 실제반환행만 원시입력과 합친다.
const executable = path.resolve(option('--cpp')), destination = path.resolve(option('--out')), input = cases.join('\n') + '\n', inputFile = path.join(path.dirname(executable), 'core-data-cases.tsv'), rawOutput = path.join(path.dirname(executable), 'core-data-results.tsv');
fs.writeFileSync(inputFile, input, 'utf8'); execFileSync(executable, [inputFile, rawOutput], { windowsHide: true, stdio: 'pipe' });
// CPP 오라클이 낸 결과 행들이며 입력 사례 수와 같아야 한다.
const outputs = fs.readFileSync(rawOutput, 'utf8').trimEnd().split(/\r?\n/u); if (outputs.length !== cases.length) throw new Error('CPP 오라클 결과행수 불일치');
// 머리 주석 아래에 입력과 결과를 탭으로 이은 fixture 본문이다.
const fixture = '# CPP CoreDataLoad: 입력11열 / status / 현재9값 / Player·cache·current 전체raw / trace\n' + cases.map((entry, index) => entry + '\t' + outputs[index]).join('\n') + '\n'; fs.mkdirSync(path.dirname(destination), { recursive: true }); fs.writeFileSync(destination, fixture, 'utf8');
// 대상 CPP 소스 경로와 커밋, 입력·결과 해시를 담은 검증 정보이다.
const sourcePath = 'cpppj/src/client/FortCoreDataLoad.cpp', metadata = { format: 'netstorm-elecpj-core-data-load-cpp-v1', date: '2026-12-02', cases: cases.length, inputsSha256: hash(input), fixtureSha256: hash(fixture), cppSource: sourcePath, cppCommit: execFileSync('git', ['log', '-1', '--format=%H', '--', sourcePath], { cwd: ROOT, encoding: 'utf8', windowsHide: true }).trim(), cppSourceSha256: hash(fs.readFileSync(path.join(ROOT, sourcePath))), executableSha256: hash(fs.readFileSync(executable)), librarySha256: hash(fs.readFileSync(path.join(ROOT, 'cpppj/build/lib/Release/netstorm.lib'))), nativeWriterInputs: sources };
fs.writeFileSync(destination + '.json', JSON.stringify(metadata, null, 2) + '\n', 'utf8'); console.log(JSON.stringify({ cases: cases.length, fixtureSha256: metadata.fixtureSha256, destination }));
