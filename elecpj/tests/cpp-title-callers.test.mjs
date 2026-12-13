// 실제 C++ 첫 제목 후반15조회가 음악·UI·정리·전송·기한 중 어디에서 발생했는지 독립 관측으로 검증한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import { createHash } from 'node:crypto';
import { parseCppTitleCallers } from '../tools/cpp-title-callers.mjs';
import { Config, ConfigRegistry } from '../../webpj/www/assets/config.js';
import { decodeOriginalText } from '../../webpj/www/assets/text-encoding.js';

// 별도 C++ 실행의 자료이며 E2199 전체 장면/시각 입력과 섞지 않는다.
const folder = new URL('./fixtures/cpp-title-callers-e2203/', import.meta.url), manifest = JSON.parse(fs.readFileSync(new URL('manifest.json', folder), 'utf8'));
const text = fs.readFileSync(new URL('callers.tsv', folder), 'utf8'), symbols = fs.readFileSync(new URL('symbols.tsv', folder), 'utf8');

test('실제 C++ 제목 후반15건은 정상 종료·해시와 음악3/UI1의 호출 스택을 보존한다', () => {
    assert.equal(manifest.result.exitCode, 0); assert.equal(manifest.result.menu, true);
    // 보관한 원시 관측과 주소표·설정이 같은 수집 결과인지 검증한다.
    for (const [file, hash] of Object.entries(manifest.files)) assert.equal(createHash('sha256').update(fs.readFileSync(new URL(file, folder))).digest('hex'), hash);
    const rows = parseCppTitleCallers(text, symbols); assert.equal(rows.length, 15); assert.ok(rows.every(row => row.kind === 1));
    assert.equal(rows.filter(row => row.stack.some(frame => /\?Start@SceneMusic@/u.test(frame.name))).length, 3);
    assert.equal(rows.filter(row => row.stack.some(frame => /\?SetControls@RawButtonControls@/u.test(frame.name))).length, 1);
    assert.equal(rows.filter(row => row.stack.some(frame => /\?Initialize@EditorLocalTransport@/u.test(frame.name))).length, 4);
    assert.ok(rows[14].stack.some(frame => /\?ResetAmbientSoundDeadline@/u.test(frame.name)));
    const config = new Config(new ConfigRegistry());
    try { config.loadBytes(fs.readFileSync(new URL('startup-options.cfg', folder)), decodeOriginalText); assert.equal(config.getRaw('startupStateCheck'), '0'); assert.equal(config.getRaw('intro'), '0'); }
    finally { config.dispose(); }
    // 기존 세 창 자료에서도 해당 설정이0인지 교차한다. 다른 시각/패킷을 새 호출자 자료에 합치지는 않는다.
    for (const role of ['host', 'peer', 'remote']) {
        const original = new Config(new ConfigRegistry());
        try { original.loadBytes(fs.readFileSync(new URL(`./fixtures/cpp-lan-frame-input-e2199/${role}.options.cfg`, import.meta.url)), decodeOriginalText); assert.equal(original.getRaw('startupStateCheck'), '0'); }
        finally { original.dispose(); }
    }
});

test('제목 호출자의 잘린 마감·순서 손상·잘못된 주소·빈 기호를 거부한다', () => {
    assert.throws(() => parseCppTitleCallers(text.replace(/end\t15\r?\n?$/u, ''), symbols), /마감/u);
    assert.throws(() => parseCppTitleCallers(text.replace('2\t665819572', '2\t665819573'), symbols), /위치/u);
    assert.throws(() => parseCppTitleCallers(text.replace('\t44197', '\tZ'), symbols), /스택/u);
    assert.throws(() => parseCppTitleCallers(text, 'netstorm_title_symbols\t1\nend\n'), /기호 없음/u);
});
