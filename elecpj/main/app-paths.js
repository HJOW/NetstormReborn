// elecpj 메인 프로세스가 쓰는 경로·주소 규칙을 모은 모듈이다. Electron 모듈을 불러오지 않으므로 Node 검사에서 그대로 시험할 수 있다.
// 사용: main.js 가 contentRoots()로 화면·자료·글꼴 폴더를 정하고, 앱 전용 주소 요청마다 resolveRequestFile()로 실제 파일 경로를 찾는다.
//       userDataRoot()는 AGENTS 5차 규칙의 사용자 데이터 루트(Windows: %USERPROFILE%\Saved Games\Netstorm, 리눅스·맥: $HOME/.netstorm)를 돌려준다.
// (2026-12-01 WB04-E1506: elecpj 구조 신설 때 추가. 주소 해석을 별도 모듈로 두어 경로 이탈 차단을 단위 검사로 고정한다)
'use strict';

const path = require('node:path');
const fs = require('node:fs'); // 원본 폴더가 없는 소스코드 배포본을 구별한다.
// OS 알려진 폴더·환경 재정의를 같은 순서로 처리하는 저장 루트 제공자다.
const { resolveUserDataRoot } = require('./user-data-root.js');

// 렌더러가 게임 화면과 자료를 읽는 앱 전용 주소 체계 이름이다. 렌더러의 기준 주소는 `netstorm-app://game/index.html` 이다.
// file:// 주소는 Chromium 이 fetch 를 막고 출처가 불분명해지므로 쓰지 않는다. (2026-12-01 WB04-E1506)
const APP_SCHEME = 'netstorm-app';

// 앱 전용 주소의 호스트 이름이다. 다른 호스트 요청은 모두 찾을 수 없음으로 처리한다. (2026-12-01 WB04-E1506)
const APP_HOST = 'game';

// 게임 자료(webpj `www/data` 와 같은 배치)를 내주는 주소 접두어다. webpj 의 AssetLoader 기본값 './data/' 와 맞춘다. (2026-12-01 WB04-E1506)
const DATA_PREFIX = '/data/';

// 글꼴 파일을 내주는 주소 접두어다. AGENTS 규칙상 배포판에서는 실행 파일 옆 fonts 폴더(맥은 Resources/fonts)를 가리킨다. (2026-12-01 WB04-E1506)
const FONTS_PREFIX = '/data/fonts/';

// 18차 향상된 에셋 묶음을 내주는 주소 접두어다. 검증을 통과하기 전에는 열리지 않는다. (2026-12-25 E3015)
const ENHANCED_PREFIX = '/enhanced/';

// 원본 CD의 인트로 영상(SMK)을 내주는 주소 접두어다. (2026-12-26 E3035)
const MOVIE_PREFIX = '/movie/';

// 개발 실행에서 elecpj 폴더와 저장소 최상위 폴더의 절대 경로다. (2026-12-01 WB04-E1506)
const ELECPJ_ROOT = path.resolve(__dirname, '..');
const REPO_ROOT = path.resolve(ELECPJ_ROOT, '..');

// 화면(index.html·dist)·자료·글꼴·18차 향상된 에셋 묶음·인트로 영상 폴더의 절대 경로를 정한다(묶음은 2026-12-25 E3015, 영상은 2026-12-26 E3035 에서 추가).
// 영상은 개발 실행에서 cpppj와 같은 파일(cpppj/assets/MOVIE)을, 배포판에서 resources/movie 의 사본을 읽는다.
// 사용: contentRoots({ isPackaged: app.isPackaged, resourcesPath: process.resourcesPath, execPath: process.execPath, platform: process.platform, appPath: app.getAppPath() })
// 개발 실행은 webpj/www/data 를 그대로 읽고(복사하지 않음), 패키징 실행은 resources/data 와 실행 파일 옆 fonts 를 읽는다.
// 패키징 배치는 EL-11(배포 스크립트)에서 확정하며 지금 값은 그 계획의 기본안이다. (2026-12-01 WB04-E1506)
function contentRoots({ isPackaged, resourcesPath, execPath, platform, appPath }) {
    if (!isPackaged) {
        const data = path.join(REPO_ROOT, 'webpj', 'www', 'data');
        return { app: path.join(ELECPJ_ROOT, 'app'), data, fonts: path.join(REPO_ROOT, 'fonts'), enhanced: path.join(REPO_ROOT, 'assets', 'enhanced', 'pack-2x'), movie: path.join(REPO_ROOT, 'cpppj', 'assets', 'MOVIE') };
    }
    const fonts = platform === 'darwin' ? path.join(resourcesPath, 'fonts') : path.join(path.dirname(execPath), 'fonts');
    return { app: path.join(appPath, 'app'), data: path.join(resourcesPath, 'data'), fonts, enhanced: path.join(appPath, 'enhanced', 'pack-2x'), movie: path.join(resourcesPath, 'movie') };
}

// 앱 전용 주소 하나를 실제 파일 경로로 바꾼다. 잘못된 호스트·디코딩 실패·폴더 밖으로 나가는 경로는 null 이다.
// 사용: const file = resolveRequestFile(request.url, roots); if (file === null) → 404 응답.
// '/enhanced/' → roots.enhanced(검증 전에는 null 이라 찾을 수 없음)이다.
// '/movie/' → 인트로 영상 폴더다(폴더를 정하지 않은 호출에서는 찾을 수 없음). (2026-12-26 E3035)
// '/data/fonts/' → 글꼴 폴더, '/data/' → 자료 폴더, 그 밖은 화면 폴더이며 '/' 는 index.html 이다. (2026-12-01 WB04-E1506)
function resolveRequestFile(requestUrl, roots) {
    let url;
    try { url = new URL(requestUrl); } catch { return null; }
    if (url.protocol !== `${APP_SCHEME}:` || url.hostname !== APP_HOST) return null;
    let pathname;
    try { pathname = decodeURIComponent(url.pathname); } catch { return null; }
    if (pathname.includes('\0') || pathname.includes('\\')) return null;
    if (pathname === '/' || pathname === '') pathname = '/index.html';
    let root = roots.app, relative = pathname.slice(1);
    if (pathname.startsWith(FONTS_PREFIX)) { root = roots.fonts; relative = pathname.slice(FONTS_PREFIX.length); }
    else if (pathname.startsWith(DATA_PREFIX)) { root = roots.data; relative = pathname.slice(DATA_PREFIX.length); }
    else if (pathname.startsWith(ENHANCED_PREFIX)) { if (!roots.enhanced) return null; root = roots.enhanced; relative = pathname.slice(ENHANCED_PREFIX.length); }
    else if (pathname.startsWith(MOVIE_PREFIX)) { if (!roots.movie) return null; root = roots.movie; relative = pathname.slice(MOVIE_PREFIX.length); }
    const file = path.resolve(root, relative);
    const inside = path.relative(root, file);
    if (inside === '' || inside.startsWith('..') || path.isAbsolute(inside)) return null;
    return file;
}

// 앱 전용 주소인지 판정한다. 창 이동 차단과 IPC 호출자 확인에 쓴다. (2026-12-01 WB04-E1506)
function isAppUrl(value) {
    try { const url = new URL(value); return url.protocol === `${APP_SCHEME}:` && url.hostname === APP_HOST; } catch { return false; }
}

// 개발 실행과 패키징이 원본 지도·서버 목록을 읽는 폴더다(둘 다 아래에 d/ 가 있다).
// 저장소에는 originals/ 가 있고, 소스코드 배포본에는 원본과 같은 바이트의 사본이 assets/original-maps/ 에 있다.
// 사용: path.join(legacySourceRoot(REPO_ROOT), 'd'). originals/d 가 없고 사본이 있을 때만 사본을 고른다.
// (2026-12-23 WB04-E2942: elecpj 소스코드 배포본만으로 빌드·개발 실행이 되게 추가)
function legacySourceRoot(repositoryRoot = REPO_ROOT) {
    const original = path.join(repositoryRoot, 'originals'), copy = path.join(repositoryRoot, 'assets', 'original-maps');
    return !fs.existsSync(path.join(original, 'd')) && fs.existsSync(path.join(copy, 'd')) ? copy : original;
}

// AGENTS 5차의 사용자 데이터 루트를 돌려준다. 설정·진행·커스텀 맵·로그와 Electron 자체 프로필이 모두 이 아래에 생긴다.
// 사용: userDataRoot() 또는 검사에서 env/readSavedGames를 주입한다. Windows의 이동한 Saved Games도 따른다.
function userDataRoot(options) { return resolveUserDataRoot(options); }

module.exports = { APP_SCHEME, APP_HOST, DATA_PREFIX, FONTS_PREFIX, ENHANCED_PREFIX, ELECPJ_ROOT, REPO_ROOT, contentRoots, resolveRequestFile, isAppUrl, userDataRoot, legacySourceRoot };
