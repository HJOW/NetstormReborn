// 플랫폼 선언과 실제 앱의 선택적 글꼴 주입을 검사한다. 기본 웹/고정 시각의 화면 대조는 기존 e2e가 맡는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { createGamePlatform, getPlatformStorage, createPlatformColorMapFiles, WEB_CAPABILITIES } from '../www/platform/game-platform.js';
import { Netstorm } from '../www/netstorm.js';

test('기본 웹은 종료·화면 모드·Edit·LAN을 광고하지 않는다', () => {
    const app = new Netstorm();
    assert.equal(app.platform.kind, 'web');
    assert.deepEqual(app.platform.capabilities, WEB_CAPABILITIES);
    assert.equal(app.platform.createJapaneseGlyphRasterizer, null);
});

test('주입 저장소가 언어 선택과 색표 생성에 쓰이고 웹 저장소는 조회하지 않는다', () => {
    const storage = { getItem: () => '{"version":1,"values":{"language":2}}', setItem() {}, removeItem() {} };
    const files = { read: () => null, createWriter: () => ({ write() {}, close() {} }) };
    let creations = 0;
    const app = new Netstorm({ platform: { storage, createColorMapFiles: () => { creations += 1; return files; } } });
    assert.equal(app.options.language, 'korean'); assert.equal(app._clientColorMapFiles, files); assert.equal(creations, 1);
    const blocked = { get localStorage() { throw new Error('웹 저장소를 읽으면 안 됩니다.'); } };
    assert.equal(getPlatformStorage(app.platform, blocked), storage);
    assert.equal(getPlatformStorage(undefined, blocked), null);
    assert.throws(() => createGamePlatform({ storage: {} }), TypeError);
    assert.throws(() => createPlatformColorMapFiles({ createColorMapFiles: () => null }), TypeError);
});

test('플랫폼 기능 선언은 복사되며 잘못된 서비스/기능은 조기에 거부한다', () => {
    const input = { kind: 'host', capabilities: { canQuit: true, storageKind: 'files' } };
    const platform = createGamePlatform(input);
    input.capabilities.canQuit = false;
    assert.equal(platform.capabilities.canQuit, true);
    assert.equal(Object.isFrozen(platform), true);
    assert.equal(Object.isFrozen(platform.capabilities), true);
    // 문자열/알 수 없는 저장 형식/잘못된 제공자는 실행 도중이 아닌 생성 때 거부한다.
    for (const bad of [null, { capabilities: { canQuit: 1 } }, { capabilities: { storageKind: 'other' } }, { createJapaneseGlyphRasterizer: {} }]) assert.throws(() => createGamePlatform(bad), TypeError);
});

test('현재 앱의 일본어 적재와 취소는 주입한 글꼴 제공자의 수명을 따른다', async () => {
    const document = {}, calls = [], rasterizer = { dispose() { calls.push('dispose'); } };
    const app = new Netstorm({ language: 'japanese', platform: { kind: 'host', createJapaneseGlyphRasterizer: async (options) => { calls.push(options); return rasterizer; } } });
    app._root = { ownerDocument: document }; app._loadGeneration = 1;
    const bytes = new TextEncoder().encode('***\nCampaign\n---\nキャンペーン\n===\n'), files = new Map([['d/xlat.japanese', bytes]]);
    const support = await app._loadJapanese({ loadBundle: async () => files }, 0, 0, 1);
    assert.equal(support.unicode.rasterizer, rasterizer);
    assert.equal(calls[0].document, document);
    assert.equal(calls[0].text, new TextDecoder().decode(bytes));
    const pending = app._loadJapanese({ loadBundle: async () => files }, 0, 0, 1);
    await Promise.resolve(); app._loadGeneration = 2;
    assert.equal(await pending, null);
    assert.equal(calls.at(-1), 'dispose');
});
