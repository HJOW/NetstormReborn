// 사용자 캠페인 파일만 고정 언어·보호 workspace로 열거하는 메인 장치 검사다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { createRequire } from 'node:module';

// 제품 목록 장치와 실제 임시 source/work/장부를 사용한다.
const require = createRequire(import.meta.url);
const { EditorCatalogDevice, makeEditorCatalogHandler } = require('../main/editor-catalog-ipc.js');

// 각 검사만 만든 임시 폴더와 owner를 안전하게 반납한다.
function scene(t) {
    const base = fs.mkdtempSync(path.join(os.tmpdir(), 'netstorm-user-campaign-'));
    const roots = { sourceRoot: path.join(base, 'source'), workRoot: path.join(base, 'work'), metadataRoot: path.join(base, 'state') };
    fs.mkdirSync(path.join(roots.sourceRoot, 'd'), { recursive: true });
    fs.mkdirSync(path.join(roots.workRoot, 'd'), { recursive: true });
    const device = new EditorCatalogDevice(roots);
    t.after(() => { device.dispose(); const resolved = path.resolve(base); assert.equal(path.dirname(resolved), path.resolve(os.tmpdir())); assert.match(path.basename(resolved), /^netstorm-user-campaign-/u); fs.rmSync(resolved, { recursive: true, force: true }); });
    return { roots, device };
}

test('사용자 캠페인은 선택 언어의 guide 파일만 보호 source와 사용자 work에서 읽는다', (t) => {
    const { roots, device } = scene(t);
    fs.writeFileSync(path.join(roots.sourceRoot, 'd/GuideOne.english'), 'title="source"');
    fs.writeFileSync(path.join(roots.sourceRoot, 'd/GuideTwo.korean'), 'title="한국어"');
    fs.writeFileSync(path.join(roots.sourceRoot, 'd/Other.english'), 'title="excluded"');
    fs.writeFileSync(path.join(roots.workRoot, 'd/GuideOne.english'), 'title="user"');
    fs.writeFileSync(path.join(roots.workRoot, 'd/GuideThree.english'), 'title="third"');
    const english = device.userCampaigns('english');
    assert.deepEqual(english.map((item) => item.path.toLowerCase()).sort(), ['d/guideone.english', 'd/guidethree.english']);
    const first = english.find((item) => item.path.toLowerCase().includes('guideone'));
    assert.equal(Buffer.from(first.bytes).toString(), 'title="user"'); first.bytes.fill(0);
    assert.equal(Buffer.from(device.userCampaigns('english').find((item) => item.path.toLowerCase().includes('guideone')).bytes).toString(), 'title="user"');
    assert.equal(fs.readFileSync(path.join(roots.sourceRoot, 'd/GuideOne.english'), 'utf8'), 'title="source"');
    assert.deepEqual(device.userCampaigns('korean').map((item) => item.path.toLowerCase()), ['d/guidetwo.korean']);
    assert.deepEqual(device.userCampaigns('japanese'), []);
});

test('캠페인 열거는 임의 패턴·경로와 반납한 장치 호출을 거부한다', (t) => {
    const { device } = scene(t);
    // 사용자 입력을 경로나 확장자로 해석하기 전에 모든 변형을 거부한다.
    for (const language of ['', '../english', '*.english', 'ENGLISH', 'english/../../x', null, {}, ['english']]) assert.throws(() => device.userCampaigns(language), /언어/u);
    device.dispose(); assert.throws(() => device.userCampaigns('english'), /반납/u);
});

test('캠페인 IPC는 신뢰 호출자의 정확한 언어 요청만 장치에 전달한다', () => {
    let created = 0; const calls = [];
    const handler = makeEditorCatalogHandler({ isTrustedSender: (event) => event.trusted, getCatalog: () => { created++; return { userCampaigns: (language) => { calls.push(language); return [{ path: 'd/Guide.english', bytes: Uint8Array.of(1, 2) }]; } }; } });
    // 경로·추가 필드·지원하지 않는 언어는 owner를 만들기 전 모두 거절한다.
    for (const request of [{ op: 'campaigns' }, { op: 'campaigns', language: '../english' }, { op: 'campaigns', language: 'english', path: 'd/x' }, { op: 'campaigns', language: null }]) {
        const event = { trusted: true }; handler(event, request); assert.equal(event.returnValue.ok, false);
    }
    const untrusted = { trusted: false }; handler(untrusted, { op: 'campaigns', language: 'english' }); assert.equal(untrusted.returnValue.ok, false);
    const extra = { trusted: true }; handler(extra, { op: 'campaigns', language: 'english' }, 'extra'); assert.equal(extra.returnValue.ok, false);
    assert.equal(created, 0); const valid = { trusted: true }; handler(valid, { op: 'campaigns', language: 'english' });
    assert.deepEqual(calls, ['english']); assert.equal(created, 1); assert.deepEqual(valid.returnValue, { ok: true, value: [{ path: 'd/Guide.english', bytes: Uint8Array.of(1, 2) }] });
});
