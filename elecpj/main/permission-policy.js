// 최상위 게임 문서의 네 가지 표시·클립보드 권한만 허용한다.
const { isAppUrl } = require('./app-paths.js');
const ALLOWED = new Set(['fullscreen', 'pointerLock', 'clipboard-read', 'clipboard-sanitized-write']); // Electron 권한 이름이다.

// 앱 origin에 사용자 정보나 별도 포트가 없어야 하며 문서일 때는 게임 진입 문서만 허용한다.
function trustedUrl(value, document = false) {
    if (!isAppUrl(value)) return false;
    const url = new URL(value);
    return !url.port && !url.username && !url.password && (!document || url.pathname === '/index.html');
}

// 실제 게임 WebContents와 현재 앱 문서가 같을 때만 요청한 프레임의 출처를 판정한다.
function makePermissionPolicy(getWindow) {
    // 새 창·종료된 창·다른 문서·서브프레임은 허용하지 않는다.
    const trusted = (contents, permission, details) => {
        const window = getWindow();
        return Boolean(window && !window.isDestroyed() && contents && contents === window.webContents && !contents.isDestroyed() && trustedUrl(contents.getURL(), true) && ALLOWED.has(permission) && details?.isMainFrame === true && trustedUrl(details.requestingUrl, true));
    };
    return {
        // 요청은 Electron의 실제 프레임 URL을 필수로 확인한다.
        request: (contents, permission, callback, details) => callback(trusted(contents, permission, details)),
        // 사전 조회도 같은 출처를 요구한다. 문서 URL이 생략된 조회는 주어진 origin을 사용한다.
        check: (contents, permission, origin, details) => trustedUrl(origin) && trusted(contents, permission, { ...details, requestingUrl: details?.requestingUrl ?? contents?.getURL() }),
    };
}
module.exports = { makePermissionPolicy };
