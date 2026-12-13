// Electron 전용 글꼴의 로컬 출처·수명과 미구현 기능을 광고하지 않는 선언을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { createElectronPlatform, createLocalJapaneseGlyphRasterizer } from '../src/platform/game-platform.js';
import { createGamePlatform } from '../../webpj/www/platform/game-platform.js'; // 실제 앱과 같은 등록소로 선택적 장치를 결속한다.
import { Netstorm } from '../../webpj/www/netstorm.js'; // 같은 제품 Login의 실제 clock 선택을 검사한다.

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

test('서로 다른 Electron Client의 실제 Login CRT 장치는 게임 시계와 독립이고 생성 때 조회하지 않는다', () => {
    const host = { display: { read: () => ({ width: 1024, height: 768 }), apply: () => ({}) }, storage: { getItem: () => null, setItem: () => {}, removeItem: () => {} }, resetAll: () => {}, quit: () => {} }, values = [123, 456, 3123];
    let firstCalls = 0, secondCalls = 0;
    const first = { platform: createGamePlatform(createElectronPlatform(host, { readCrtClock: () => { firstCalls++; return values.shift(); } })), _gameClock: { milliseconds: () => assert.fail('첫 앱 게임 시각 조회') } },
        second = { platform: createGamePlatform(createElectronPlatform(host, { readCrtClock: () => { secondCalls++; return -1; } })), _gameClock: { milliseconds: () => assert.fail('둘째 앱 게임 시각 조회') } };
    assert.deepEqual([firstCalls, secondCalls], [0, 0]);
    assert.equal(Netstorm.prototype._campaignLoginServices.call(first).clock(), 123); assert.equal(Netstorm.prototype._campaignLoginServices.call(second).clock(), 0xffffffff); assert.equal(Netstorm.prototype._campaignLoginServices.call(first).clock(), 456);
    assert.deepEqual([firstCalls, secondCalls], [2, 1]);
    const stamp={value:0},origin={value:123};first._clientGameplay={battleClockStamp:()=>stamp,battleClockOrigin:()=>origin}; // 같은 Login 원점과 실제 시간 표시 부모를 이어 서로 다른 시계가 섞이지 않게 검사한다.
    assert.equal(Netstorm.prototype._campaignWarningDevices.call(first,null).context.gameTimeSeconds(),3);assert.equal(stamp.value,3123);assert.equal(firstCalls,3);
    assert.throws(() => createElectronPlatform(host, { readCrtClock: null }), /CRT/u);
});

test('실제 LAN 역할만 비동기 로컬 상태 Poll에 넘기고 현재 World 교체는 거절한다', async () => {
    const platform = createElectronPlatform({ display: { read: () => ({ width: 1024, height: 768 }), apply: () => ({}) }, storage: { getItem: () => null, setItem: () => {}, removeItem: () => {} }, resetAll: () => {}, quit: () => {} }), calls = [];
    // 같은 Session 장치의 역할별 경로와 실제 반환 Promise를 확인한다.
    for (const role of ['LanHost', 'LanClient', 'Editor', 'InternalMission', null]) {
        const session = { sharedConnectionTransport: () => role ? { role } : null, pollLocalConnectionState: () => { calls.push('동기'); return false; }, pollLocalConnectionStateAsync: () => { calls.push('비동기'); return Promise.resolve(true); } };
        const world = { session: () => session }, app = { _campaignWorld: world };
        assert.equal(await platform.extensions['state.pollLocalConnection'](app, world), role === 'LanHost' || role === 'LanClient');
        assert.throws(() => platform.extensions['state.pollLocalConnection']({ _campaignWorld: {} }, world), /World 교체/u);
    }
    assert.deepEqual(calls, ['비동기', '비동기', '동기', '동기', '동기']);
});

test('Player 메뉴 주소 해석은 로컬 주소 코덱의 실제 20바이트 문법을 사용한다', () => {
    const names = [], platform = createElectronPlatform({ display: { read: () => ({ width: 1024, height: 768 }), apply: () => ({}) }, storage: { getItem: () => null, setItem: () => {}, removeItem: () => {} }, resetAll: () => {}, quit: () => {}, localName: name => { names.push(name); return name === 'localhost' ? Uint8Array.of(127, 0, 0, 1) : null; } });
    const address = platform.extensions['network.parsePlayerAddress']({}, 'tcp,127.0.0.1:6800', 0);
    assert.equal(address.length, 20); assert.deepEqual([...address.subarray(0, 8)], [2, 0, 26, 144, 127, 0, 0, 1]);
    const local = platform.extensions['network.parsePlayerAddress']({}, 'tcp,localhost:6800', 0), missing = platform.extensions['network.parsePlayerAddress']({}, 'tcp,unknown:6800', 0);
    assert.deepEqual([...local.subarray(0, 8)], [2, 0, 26, 144, 127, 0, 0, 1]); assert.deepEqual([...missing.subarray(4, 8)], [0, 0, 0, 0]); assert.deepEqual(names, ['localhost', 'unknown']);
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
