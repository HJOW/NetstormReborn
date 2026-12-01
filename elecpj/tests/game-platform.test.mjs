// Electron 전용 글꼴의 로컬 출처·수명과 미구현 기능을 광고하지 않는 선언을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { createElectronPlatform, createLocalJapaneseGlyphRasterizer } from '../src/platform/game-platform.js';

// FontFace와 Canvas의 공개 인터페이스만 제공한다. OS 글꼴/네트워크를 대신 검증했다고 세지 않는다.
function fontDocument({ loadError = false, canvasError = false } = {}) {
    const fonts = new Set(), created = [];
    // 로드/등록 순서와 실제 요청 주소를 관찰하는 글꼴 장치다.
    class Face {
        // 웹 FontFace와 같은 인수를 기록한다.
        constructor(family, source, descriptors) { this.family = family; this.source = source; this.descriptors = descriptors; created.push(this); }
        // 실패 검사는 거절된 글꼴을 문서에 남기지 않아야 한다.
        async load() { if (loadError) throw new Error('font load'); return this; }
    }
    return { fonts, created, document: { baseURI: 'netstorm-app://game/index.html?lang=japanese', fonts, defaultView: { FontFace: Face }, createElement: () => ({ getContext: () => canvasError ? null : {} }) } };
}

test('Electron은 연결한 종료/해상도를 광고하고 일본어를 로컬 제공자로 지정한다', () => {
    assert.throws(() => createElectronPlatform(null), /호스트/);
    const platform = createElectronPlatform({ kind: 'electron', display: { read: () => ({ width: 1024, height: 768 }), apply: (width, height) => ({ width, height }) }, storage: { getItem: () => null, setItem: () => {}, removeItem: () => {} }, resetAll: () => {}, quit: () => {} });
    assert.equal(platform.kind, 'electron'); assert.equal(platform.capabilities.canQuit, true);
    assert.equal(platform.capabilities.hasDisplayModes, true);
    assert.equal(platform.createJapaneseGlyphRasterizer, createLocalJapaneseGlyphRasterizer);
});

test('일본어 TTF는 앱의 fonts 주소에서만 읽고 반납/실패에서 같은 글꼴만 제거한다', async () => {
    const fixture = fontDocument(), other = {};
    fixture.fonts.add(other);
    const rasterizer = await createLocalJapaneseGlyphRasterizer(fixture);
    assert.equal(fixture.created[0].source, 'url("netstorm-app://game/data/fonts/NotoSansJP-VariableFont_wght.ttf")');
    assert.deepEqual(fixture.created[0].descriptors, { weight: '100 900', style: 'normal' });
    assert.equal(fixture.fonts.size, 2); rasterizer.dispose();
    assert.deepEqual([...fixture.fonts], [other]);
    // FontFace 실패와 Canvas 생성 실패 양쪽에서 소유한 글꼴을 반납한다.
    for (const options of [{ loadError: true }, { canvasError: true }]) {
        const failed = fontDocument(options);
        await assert.rejects(createLocalJapaneseGlyphRasterizer(failed));
        assert.equal(failed.fonts.size, 0);
    }
});
