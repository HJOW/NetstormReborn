// Electron 권한 요청과 사전 조회의 실제 창·프레임·출처 경계를 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { createRequire } from 'node:module';

// main 프로세스의 권한 요청 판정 정책을 만드는 함수이다.
const { makePermissionPolicy } = createRequire(import.meta.url)('../main/permission-policy.js');

// 동일한 창을 지정한 실제 Electron 콜백 모양으로 결과를 읽는다.
function scene() {
    const contents = { isDestroyed: () => false, getURL: () => 'netstorm-app://game/index.html' };
    const window = { isDestroyed: () => false, webContents: contents }, policy = makePermissionPolicy(() => window);
    const details = { isMainFrame: true, requestingUrl: 'netstorm-app://game/index.html' };
    return { contents, window, policy, details, request: (source, permission, info) => { let result; policy.request(source, permission, value => { result = value; }, info); return result; } };
}

test('권한 요청과 조회는 게임 최상위의 네 권한만 허용한다', () => {
    const s = scene();
    for (const permission of ['fullscreen', 'pointerLock', 'clipboard-read', 'clipboard-sanitized-write']) { // 각 허용 권한의 요청과 사전 조회를 모두 확인한다.
        assert.equal(s.request(s.contents, permission, s.details), true);
        assert.equal(s.policy.check(s.contents, permission, 'netstorm-app://game', s.details), true);
        assert.equal(s.policy.check(s.contents, permission, 'netstorm-app://game', { isMainFrame: true }), true);
    }
    for (const permission of ['media', 'geolocation', 'notifications', 'openExternal', 'unknown']) { // 목록 밖 권한은 두 경로에서 모두 차단한다.
        assert.equal(s.request(s.contents, permission, s.details), false);
        assert.equal(s.policy.check(s.contents, permission, 'netstorm-app://game', s.details), false);
    }
});

test('다른 창·하위 프레임·외부 출처와 폐기된 창은 거부한다', () => {
    const s = scene(), other = { ...s.contents };
    assert.equal(s.request(other, 'fullscreen', s.details), false);
    assert.equal(s.request(null, 'fullscreen', s.details), false);
    assert.equal(s.request(s.contents, 'fullscreen', { ...s.details, isMainFrame: false }), false);
    assert.equal(s.request(s.contents, 'fullscreen', { ...s.details, requestingUrl: 'https://example.com/' }), false);
    assert.equal(s.request(s.contents, 'fullscreen', { ...s.details, requestingUrl: 'netstorm-app://game:99/index.html' }), false);
    assert.equal(s.request(s.contents, 'fullscreen', { ...s.details, requestingUrl: 'netstorm-app://user@game/index.html' }), false);
    assert.equal(s.request(s.contents, 'fullscreen', { ...s.details, requestingUrl: 'netstorm-app://game/data/other.html' }), false);
    assert.equal(s.request(s.contents, 'fullscreen', undefined), false);
    assert.equal(s.policy.check(s.contents, 'fullscreen', 'https://example.com', s.details), false);
    assert.equal(s.policy.check(s.contents, 'fullscreen', 'netstorm-app://game:99', s.details), false);
    assert.equal(s.policy.check(s.contents, 'fullscreen', 'netstorm-app://game', { ...s.details, requestingUrl: 'https://example.com/' }), false);
    s.window.isDestroyed = () => true; assert.equal(s.request(s.contents, 'fullscreen', s.details), false);
    s.window.isDestroyed = () => false; s.contents.isDestroyed = () => true; assert.equal(s.request(s.contents, 'fullscreen', s.details), false);
    s.contents.isDestroyed = () => false; s.contents.getURL = () => 'https://example.com/'; assert.equal(s.request(s.contents, 'fullscreen', s.details), false);
});
