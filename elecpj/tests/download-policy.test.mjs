// 캡처 저장의 출처/고정 루트/파일명 이탈과 쓰기 실패 경계를 검사한다. 창/다운로드는 실제로 열지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import path from 'node:path';
import { createRequire } from 'node:module';
// 시험 대상인 다운로드 처리기 생성 함수이다.
const { makeDownloadHandler } = createRequire(import.meta.url)('../main/download-policy.js');

test('신뢰한 앱 캡처만 사용자 Captures의 고유 파일명으로 저장한다', () => {
    const root = path.resolve('user-root'), directories = [], saved = [];
    let cancelled = 0;
    const handler = makeDownloadHandler({ root, isTrusted: (sender) => sender === 'app', io: { mkdirSync: (directory) => directories.push(directory) } });
    const event = { preventDefault: () => { cancelled += 1; } };
    const item = { getFilename: () => '../../outside\\CON:bad.gif', setSavePath: (file) => saved.push(file) };
    handler(event, item, 'other'); assert.equal(cancelled, 1); assert.deepEqual(directories, []);
    handler(event, item, 'app'); handler(event, item, 'app');
    assert.notEqual(saved[0], saved[1]);
    // 모든 결과는 루트 바로 아래 Captures이며 파일명 구분자/Windows 금지 문자가 남지 않는다.
    for (const file of saved) { assert.equal(path.dirname(file), path.join(root, 'Captures')); assert.match(path.basename(file), /^[a-f0-9-]+-CON_bad\.gif$/u); }
});

test('캡처 쓰기 실패는 취소하고 원래 오류를 보고한다', () => {
    const failure = new Error('write-denied'), errors = [];
    let cancelled = 0;
    const handler = makeDownloadHandler({ root: path.resolve('user-root'), isTrusted: () => true, io: { mkdirSync: () => { throw failure; } }, onError: (error) => errors.push(error) });
    handler({ preventDefault: () => { cancelled += 1; } }, { getFilename: () => 'x.gif', setSavePath: () => assert.fail('저장 경로 호출 금지') }, 'app');
    assert.equal(cancelled, 1); assert.deepEqual(errors, [failure]);
});
