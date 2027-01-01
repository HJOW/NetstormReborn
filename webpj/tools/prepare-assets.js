// webpj 자산 준비 도구이다. 클론 공용 원본 자산 폴더(assets/game-data)에서 웹 실행에 필요한 파일을
// 웹 공개 루트(webpj/www/data)로 변환 없이 그대로 복사하고, 경로·용도 묶음·크기·SHA-256 을 기록한 manifest.json 을 만든다.
// 원본 파일을 바이트 그대로 복사하므로 Git 에서는 같은 blob 을 공유해 저장소 크기가 늘지 않는다.
// 한국어 지원 자산(프로젝트 fonts/ 의 갈무리11 woff2·라이선스, webpj/translations/ 의 번역표)도 같은 방식으로 복사한다. 자산마다 source(저장소 루트 기준 원본 경로)를 따로 적을 수 있다.
// 사용법(저장소 루트 기준):
//   node webpj/tools/prepare-assets.js          복사 + 매니페스트 작성
//   node webpj/tools/prepare-assets.js --check  복사본·매니페스트가 원본과 같은지 검사만 한다(다르면 종료 코드 1)
// originals/·originalCD/ 는 읽지 않는다. 브라우저 실행 중에도 원본 설치 폴더를 찾지 않는다.
// (2026-10-23 WB03-M1: 메인 메뉴 자산 묶음 준비를 위해 추가, 2026-10-28 WB02-D: 아카이브·기본 설정 추가, 2026-10-31 WB03-N: 한국어 자산 묶음 추가, WB03-O: 한국어 언어 자료 파일 추가)
'use strict';

// 번들 파일 크기를 읽는 파일 모듈이다.
const fs = require('fs');
// 번들 경로를 만드는 경로 모듈이다.
const path = require('path');
// 자산의 해시를 계산하는 모듈이다.
const crypto = require('crypto');
// 한국어 글꼴 파일 경로 설정이다.
const { KOREAN_FONT_PATHS } = require('../www/assets/korean-font-config.js');
// 공용 일본어 번역 파일의 목록은 런타임과 같은 순수 설정에서 읽는다.
const { JAPANESE_BUNDLE, JAPANESE_LANGUAGE_PATHS, JAPANESE_TRANSLATIONS_PATH } = require('../www/assets/japanese-asset-config.js');
// 원본 비트맵 라틴 글리프를 사용하는 신규 세 언어다.
const { EUROPEAN_LANGUAGES } = require('../www/assets/european-assets.js');

// webpj 폴더의 절대 경로이다. (2026-10-23 WB03-M1)
const WEBPJ_ROOT = path.resolve(__dirname, '..');

// 저장소 루트의 절대 경로이다. (2026-10-23 WB03-M1)
const REPO_ROOT = path.resolve(WEBPJ_ROOT, '..');

// 복사할 원본 자산이 있는 폴더(클론 공용 실행 데이터)이다. (2026-10-23 WB03-M1)
const SOURCE_ROOT = path.join(REPO_ROOT, 'assets', 'game-data');

// 복사본을 둘 웹 공개 데이터 폴더이다. 정적 서버는 webpj/www 만 공개하므로 이 아래에 둔다. (2026-10-23 WB03-M1)
const DATA_ROOT = path.join(WEBPJ_ROOT, 'www', 'data');

// 매니페스트 파일 경로이다. 브라우저 적재기(www/assets/asset-loader.js)가 읽는다. (2026-10-23 WB03-M1)
const MANIFEST_PATH = path.join(DATA_ROOT, 'manifest.json');

// 매니페스트 형식 번호이다. 브라우저 적재기의 MANIFEST_FORMAT 과 같아야 한다. (2026-10-23 WB03-M1)
const MANIFEST_FORMAT = 1;

// 용도 묶음 이름과 설명이다. 'menu' 는 메인 메뉴 표시 전에 필수, 'menu-music' 은 뒤에서 받는 음악이다. (2026-10-23 WB03-M1)
const BUNDLES = Object.freeze({
    ...Object.fromEntries(EUROPEAN_LANGUAGES.map((language) => [language, '공통 UTF-8 번역표와 공식43본문. 원본 라틴 비트맵 글리프 사용.'])),
    menu: '메인 메뉴 표시 전에 받아야 하는 필수 자산',
    'menu-music': '메인 메뉴 음악(크기가 커서 화면 표시를 막지 않고 뒤에서 받음)',
    'mission-sound': '미션 효과음 원본(메뉴에 포함된 두 효과음 제외, 미션 재생 준비용)',
    'mission-music': '미션 장면 음악 원본(메인 메뉴 음악 제외, 미션 재생 준비용)',
    japanese: '일본어 공용 UI 번역표와43개 언어 파일. 일본어 선택 때만 받으며 글꼴은 CDN 제공자가 별도로 준비한다.',
    skirmish: '12차 스커미시 시작 섬 후보 fort 10개(원본 d/*.fort 그대로, 스커미시를 시작할 때만 받음; 지면 밖 사제 후보 제외)',
    korean: '한국어 지원(갈무리11 글꼴 woff2·UI 번역표 xlat.korean·Tell 본문 tell.korean·캠페인 목록 offical*.korean·용어표 config.korean). 언어가 한국어일 때만 받는다(2026-10-31 WB03-N, WB03-O)',
});

// 원본 글꼴 캐시 파일 목록(슬롯 0~6 × 스타일 중 원본에 존재하는 조합, 파일 이름 규칙은 www/assets/font-set.js 와 같다)이다.
// 대화상자의 제목(슬롯 3)·본문(슬롯 5)·굵게/기울임 글자와 코드 글꼴(슬롯 1) 등을 그리는 데 쓴다. 검사(tests/dialog.test.mjs)가 font-set.js 의 목록과 같은지 확인한다. (2026-10-28 WB03-D)
const FONT_FILES = Object.freeze(
    [
        '!Arial.normal.14.700.chfnt', '!Arial.italic.14.700.chfnt', '!Arial.bold.14.700.chfnt', '!Arial.strikeout.14.700.chfnt', '!Arial.underline.14.700.chfnt',
        '!Courier New.normal.13.0.chfnt',
        '!Arial.normal.20.700.chfnt',
        '!Arial.normal.48.0.chfnt',
        '!Arial.normal.14.0.chfnt', '!Arial.italic.14.0.chfnt', '!Arial.bold.14.0.chfnt', '!Arial.strikeout.14.0.chfnt', '!Arial.underline.14.0.chfnt',
        '!Arial.normal.12.0.chfnt', '!Arial.italic.12.0.chfnt', '!Arial.bold.12.0.chfnt', '!Arial.strikeout.12.0.chfnt', '!Arial.underline.12.0.chfnt',
    ].map((name) => `d/${name}`),
);

// 21차 캠페인(Twisted Tide)의 공통 자료 이름이다. 캠페인 목록 대본 하나와 스테이지 대본 일곱(마지막은 무한 모드)이며 모든 언어가 같은 이름에 확장자만 다르게 둔다(assets/keep-your-island/README.md).
// 영어 대본과 스테이지 자료는 메뉴 묶음, 다른 언어 대본은 그 언어 묶음에 넣어 기존 언어 선택 경로를 그대로 쓴다. (2026-12-29 E3055)
const KEEP_ISLAND_SCRIPTS = Object.freeze(['KeepIsland', 'KeepIsland1', 'KeepIsland2', 'KeepIsland3', 'KeepIsland4', 'KeepIsland5', 'KeepIsland6', 'KeepIsland7']);
// 언어별 대본의 자산 항목을 만든다. 사용: ...keepIslandScripts('korean', 'korean'). (2026-12-29 E3055)
function keepIslandScripts(language, bundle) {
    return KEEP_ISLAND_SCRIPTS.map((name) => ({ path: `d/${name}.${language}`, source: `assets/keep-your-island/${language}/${name}.${language}`, bundle, use: '21차 캠페인 Twisted Tide 목록/스테이지 대본(공통 자료 그대로)' }));
}

// 스커미시의 사용 가능한 시작 섬 fort10개다. 지면 밖 사제가 생성되는 두 원본은 공통 자료에 보존하고 공개 묶음에서는 제외한다.
const SKIRMISH_FORTS = Object.freeze(['FWOS9', 'Imp1', 'Imp3', 'LCA', 'Razorianwar6', 'Thundere', 'TpVpath', 'school5', 'sw_m2', 'tnron42']);

// 한국어 언어 자료 파일 목록이다(웹 판본에서 닿는 Tell 섹션·캠페인 목록·용어표). 원본 영어 파일과 같은 이름에서 확장자만 `.korean` 이다.
// tell.korean 은 번역한 섹션만 담은 부분 파일이라 없는 섹션은 영어로 대체된다. 검사(tests/korean-tell.test.mjs)가 영어 원문과 구조를 대조한다. (2026-10-31 WB03-O)
// 한국어로 옮긴 캠페인 미션 대본 이름이다(core/korean-assets.js 의 KOREAN_CAMPAIGN_MISSIONS 와 같아야 하며 tests/korean.test.mjs 가 매니페스트로 확인한다). 한 단위마다 번역한 미션을 더한다. (2026-11-20 WB04-E1112)
const KOREAN_CAMPAIGN_MISSIONS = Object.freeze(['TheWarBegins', 'MasterOfWhirligigs', 'SaveTheIsland', 'FragileFortune', 'ThunderingPower', 'DissolvedAlliance', 'TheNoose', 'RainVsRain', 'RunForIt', 'GuardMyBack', 'Surrounded', 'BreakingThrough', 'ToTheRescue', 'Vicious', 'EnemyTerritory', 'FinalConfrontation', 'DemoStormRages', 'bc1menu76', 'bc2bridging76', 'bc3acid_bar76', 'bc4bow_rush76', 'bc5walkers76', 'bc6mows76', 'bc7sun_bars76', 'bc8fury76', 'bc9ssun_bars76']);

// 배포에 담는 한국어 번역 파일 이름과 용도 목록이다.
const KOREAN_LANGUAGE_FILES = Object.freeze([
    { name: 'tell.korean', use: '한국어 Tell 대화상자 본문(UTF-8, 부분 번역): 환영·팁·캠페인·크레딧·데모·버전·기술 지원 섹션과 팁 목록' },
    { name: 'config.korean', use: '한국어 용어표(UTF-8): 워크샾·신전·사제 같은 이름 용어와 기본 확인 단추 OkButton' },
    { name: 'Tutorial1.korean', use: '한국어 첫 튜토리얼 대본(UTF-8): 원본 실행 설정과 안내·미션 완료 명령 유지' },
    { name: 'Tutorial2.korean', use: '한국어 두 번째 튜토리얼 대본(UTF-8): 원본 실행 설정과 안내·미션 완료 명령 유지' },
    { name: 'Tutorial3.korean', use: '한국어 세 번째 튜토리얼 대본(UTF-8): 원본 실행 설정과 안내·미션 완료 명령 유지' },
    { name: 'Tutorial4.korean', use: '한국어 네번째 튜토리얼 대본(UTF-8): 원본 실행 설정과 안내·미션 완료 명령 유지' },
    { name: 'Tutorial5.korean', use: '한국어 다섯번째 튜토리얼 대본(UTF-8): 원본 실행 설정과 안내·미션 완료 명령 유지' },
    { name: 'Tutorial6.korean', use: '한국어 여섯번째 튜토리얼 대본(UTF-8): 원본 실행 설정과 안내·미션 완료 명령 유지' },
    { name: 'help.korean', use: '한국어 F1 도움말(UTF-8, 번역 앵커 126개: 본문 104개와 별칭 22개): 번역하지 않은 주제(serverHelp·map)는 영어 help.english 에서 주제 단위로 대체된다(2026-10-31 WB03-P, 2026-11-01 WB03-Q, WB03-R, WB03-S)' },
    ...['offical1', 'offical2', 'offical2sep', 'offical3', 'offical4', 'offical5', 'offical5sep', 'offical6'].map((name) => ({
        name: `${name}.korean`,
        use: `한국어 캠페인 목록 파일(UTF-8): 원본 ${name}.english 의 제목·소개·미션 이름(명령·치환 키는 원문 그대로)`,
    })),
    ...KOREAN_CAMPAIGN_MISSIONS.map((name) => ({
        name: `${name}.korean`,
        use: `한국어 캠페인 미션 대본(UTF-8): 원본 ${name}.english 의 안내·성공·실패 문구와 제목·적 이름, 실행 설정·명령은 원문 그대로`,
    })),
]);

// 공통 게임 자산의 음향 파일을 이름순으로 열거한다. 이미 메뉴가 소유한 파일은 중복 등록하지 않는다.
function missionAudioFiles(directory, extension, excluded, bundle) {
    const names = fs.readdirSync(path.join(SOURCE_ROOT, directory), { withFileTypes: true });
    return names.filter((entry) => entry.isFile() && entry.name.toLowerCase().endsWith(extension) && !excluded.has(entry.name.toLowerCase()))
        .map((entry) => entry.name).sort().map((name) => ({ path: `${directory}/${name}`, bundle, use: '원본 미션 음향 파일(변환 없이 복사)' }));
}

// 복사할 자산 목록이다. path 는 www/data 안의 상대 경로(원본이 assets/game-data 이면 그쪽의 같은 경로), use 는 원본 근거와 용도다.
// source 는 원본이 assets/game-data 밖일 때 저장소 루트 기준 원본 경로이다(생략하면 assets/game-data/<path>). (2026-10-23 WB03-M1, 2026-10-31 WB03-N: source 추가)
const ASSET_FILES = Object.freeze([
    { path: 'd/GIFCLOUD.COL', bundle: 'menu', use: '기본 게임 팔레트(setup.cfg fortPal="gifcloud", GamePalSpec)' },
    { path: 'd/Gifcloud.gif', bundle: 'menu', use: '메인 메뉴 구름 배경(setup.cfg CloudFileSpec, 512x512)' },
    { path: 'd/titleMenu.gif', bundle: 'menu', use: '메인 메뉴 타이틀 그림(backgroundGifSpec + titleMenu)' },
    { path: 'd/titleMenu2x.bmp', bundle: 'menu', use: '메인 메뉴1278×960 RGB 타이틀(원본 GIF 별도 보존)' },
    // 11.01 최종 캠페인 엔딩이 쓰는 원본 승리 그림이다. 확인 입력 시점에 바로 있어야 해 메뉴 묶음에 둔다. (2026-12-18 WB04-E2797)
    { path: 'd/victory.gif', bundle: 'menu', use: '11.01 최종 캠페인 엔딩 그림(원본 victory.gif 첫 프레임 640x480, 팔레트 GIFCLOUD)' },
    // 시작 title 그림 세 장(원문 4ab3e0)과 그 팔레트 두 개이다. 클릭하여 시작 뒤 3초씩 보인다. (2026-11-22 WB04-E1184)
    { path: 'd/title0.gif', bundle: 'menu', use: '시작 title 그림 첫째(원문 title0.gif, 640x480, 팔레트 TITLE00.COL)' },
    { path: 'd/title6.gif', bundle: 'menu', use: '시작 title 그림 둘째(원문 title6.gif, 640x480, 팔레트 TITLE06.COL)' },
    { path: 'd/TITLE7.GIF', bundle: 'menu', use: '시작 title 그림 셋째(원문 title7.gif, 640x480, 팔레트 TITLE06.COL 그대로)' },
    { path: 'd/TITLE00.COL', bundle: 'menu', use: '시작 title 첫째 그림의 팔레트(원문 title00.col)' },
    { path: 'd/TITLE06.COL', bundle: 'menu', use: '시작 title 둘째·셋째 그림의 팔레트(원문 title06.col)' },
    { path: 'd/_shapes.shp', bundle: 'menu', use: '셰이프 데이터베이스(fortGump 블록 22 프레임 1 = 돌 버튼 질감)' },
    ...FONT_FILES.map((fontPath) => ({ path: fontPath, bundle: 'menu', use: '원본 비트맵 글꼴 캐시(슬롯·스타일별, 슬롯 0 보통 = 돌 버튼 라벨, 그 밖 = 대화상자 제목·본문·목록 글자)' })),
    { path: 'cursors/RT_CURSOR_8.bin', bundle: 'menu', use: '원본 기본 커서 번호 1(흰 화살표, 핫스폿 10,6)' },
    { path: 'cursors/RT_CURSOR_6.bin', bundle: 'menu', use: '원본 게임 커서 번호 2' },
    { path: 'cursors/RT_CURSOR_7.bin', bundle: 'menu', use: '원본 게임 커서 번호 3' },
    { path: 'cursors/RT_CURSOR_4.bin', bundle: 'menu', use: '원본 게임 커서 번호 4' },
    { path: 'cursors/RT_CURSOR_3.bin', bundle: 'menu', use: '원본 게임 커서 번호 5' },
    { path: 'cursors/RT_CURSOR_5.bin', bundle: 'menu', use: '원본 게임 커서 번호 6' },
    { path: 'cursors/RT_CURSOR_9.bin', bundle: 'menu', use: '원본 게임 커서 번호 7' },
    { path: 'cursors/RT_CURSOR_10.bin', bundle: 'menu', use: '원본 게임 커서 번호 8' },
    { path: 'cursors/RT_CURSOR_14.bin', bundle: 'menu', use: '원본 게임 커서 번호 9' },
    { path: 'cursors/RT_CURSOR_11.bin', bundle: 'menu', use: '원본 게임 커서 번호 10' },
    { path: 'cursors/RT_CURSOR_13.bin', bundle: 'menu', use: '원본 게임 커서 번호 11' },
    { path: 'cursors/RT_CURSOR_12.bin', bundle: 'menu', use: '원본 게임 커서 번호 12' },
    { path: 'cursors/RT_CURSOR_15.bin', bundle: 'menu', use: '원본 게임 커서 번호 13' },
    { path: 'cursors/RT_CURSOR_16.bin', bundle: 'menu', use: '원본 게임 커서 번호 14' },
    { path: 'cursors/RT_CURSOR_19.bin', bundle: 'menu', use: '원본 게임 커서 번호 17' },
    { path: 'cursors/RT_CURSOR_20.bin', bundle: 'menu', use: '원본 게임 커서 번호 18' },
    { path: 'cursors/RT_CURSOR_17.bin', bundle: 'menu', use: '원본 커서 번호 15(가로 막대를 지나는 상하 화살표, 핫스폿 15,13): 스크롤할 수 있는 본문 위(ScrollingTextGumpWidgets kScrollCursor)' },
    { path: 'cursors/RT_CURSOR_18.bin', bundle: 'menu', use: '원본 커서 번호 16(가리키는 손, 핫스폿 12,9): 본문의 링크 위(ScrollingTextGumpWidgets kTagCursor)' },
    { path: 'sound/button.wav', bundle: 'menu', use: '돌 버튼을 누르는 순간의 효과음' },
    { path: 'sound/openSubGump.wav', bundle: 'menu', use: '대화상자 목록 행을 눌러 명령을 실행할 때의 효과음(원본 MenuGumpInput Sound("openSubGump.wav"))' },
    { path: 'netstorm.tarc', bundle: 'menu', use: '데이터 아카이브 TAFF(메뉴 대화상자 본문 tell.english·용어표 config.english·미션 스크립트·타입 정의, 246개 엔트리)' },
    { path: 'd/setup.cfg', bundle: 'menu', use: '게임 기본 설정(스타일 코드 H2·Text·CText, 경로 지정값 missionSpec·guideSpec, 인코딩된 원본 파일)' },
    // 11.01 공통 TYPE가 생산 가격의 원천이며 기존 일반 파일 우선 VFS로 아카이브 기본값을 대체한다.
    { path: 'd/sunArcher.type', bundle: 'menu', use: '공통 Sun Disc Thrower TYPE: 생산 가격200 SP와 기존 프레임/속성' },
    { path: 'd/sunBlocker.type', bundle: 'menu', use: '공통 Stone Tower TYPE: 생산 가격300 SP와 기존 프레임/속성' },
    // 21차 캠페인의 규칙·배치·웨이브 자료와 여섯 언어 대본이다. (2026-12-29 E3055)
    { path: 'd/keepIslandStages.json', source: 'assets/keep-your-island/stages.json', bundle: 'menu', use: '21차 캠페인 Twisted Tide 스테이지 배치·경로·웨이브 공통 자료' },
    { path: 'd/keepIslandEndless.json', source: 'assets/keep-your-island/endless.json', bundle: 'menu', use: '21차 캠페인 Twisted Tide 무한 모드 스테이지 공통 자료(2027-01-01 E3093)' },
    ...keepIslandScripts('english', 'menu'),
    ...['korean', JAPANESE_BUNDLE, ...EUROPEAN_LANGUAGES].flatMap((language) => keepIslandScripts(language, language)),
    { path: 'music/ser22.mus', bundle: 'menu-music', use: '메인 메뉴(전투 밖) 음악, RIFF WAV PCM' },
    ...missionAudioFiles('sound', '.wav', new Set(['button.wav', 'opensubgump.wav']), 'mission-sound'),
    ...missionAudioFiles('music', '.mus', new Set(['ser22.mus']), 'mission-music'),
    ...SKIRMISH_FORTS.map((name) => ({ path: `d/${name}.fort`, bundle: 'skirmish', use: '12차 스커미시 시작 섬 후보 fort(원본 단일 소유자 영역 패턴 3x3 이하, 변환 없이 복사)' })),
    { path: KOREAN_FONT_PATHS.regular, source: KOREAN_FONT_PATHS.regular, bundle: 'korean', use: '한국어 UI 글꼴 갈무리11 보통체(woff2)' },
    { path: KOREAN_FONT_PATHS.bold, source: KOREAN_FONT_PATHS.bold, bundle: 'korean', use: '한국어 UI 글꼴 갈무리11 굵은체(woff2)' },
    { path: KOREAN_FONT_PATHS.license, source: KOREAN_FONT_PATHS.license, bundle: 'korean', use: '갈무리11 글꼴 사용 허가. 글꼴과 함께 배포한다.' },
    { path: 'd/xlat.korean', source: 'webpj/translations/xlat.korean', bundle: 'korean', use: '한국어 UI 문자열 번역표(원본 xlat 형식, UTF-8): 메뉴·도움말 라벨과 미션 설치의 플레이어 이름' },
    ...KOREAN_LANGUAGE_FILES.map(({ name, use }) => ({ path: `d/${name}`, source: `webpj/translations/${name}`, bundle: 'korean', use })),
    // 공용 번역은 변환 없이 복사한다. 글꼴 원본TTF는 웹 배포에 넣지 않는다.
    { path: JAPANESE_TRANSLATIONS_PATH, source: 'assets/lang/japanese/xlat.japanese', bundle: JAPANESE_BUNDLE, use: '공용 일본어 UI/튜토리얼 안내39키 번역표(UTF-8)' },
    ...JAPANESE_LANGUAGE_PATHS.map((assetPath) => ({ path: assetPath, source: `assets/lang/japanese/${assetPath}`, bundle: JAPANESE_BUNDLE, use: '공용 일본어 공식 미션/목록/Tell/용어/도움말(UTF-8), 원본 실행 명령 보존' })),
    ...EUROPEAN_LANGUAGES.flatMap((language) => [
        { path: `d/xlat.${language}`, source: `assets/lang/${language}/xlat.${language}`, bundle: language, use: '공통 UI/튜토리얼 조건 안내39키 번역표' },
        ...JAPANESE_LANGUAGE_PATHS.map((original) => {
            const assetPath = original.replace(/\.japanese$/u, `.${language}`); // 기존 공식 stem 목록만 재사용한다.
            return { path: assetPath, source: `assets/lang/${language}/${assetPath}`, bundle: language, use: '공통 공식43본문. 명령/초기값 보존·출처는 공통 provenance.json 참조' };
        }),
    ]),
]);

// 자산의 저장소 루트 기준 원본 경로를 돌려준다. source 가 없으면 assets/game-data 아래의 같은 경로이다. (2026-10-31 WB03-N)
function sourceOf(asset) {
    return asset.source ?? `assets/game-data/${asset.path}`;
}

// 바이트 배열의 SHA-256 을 16진 문자열로 계산한다. (2026-10-23 WB03-M1)
function sha256(buffer) {
    return crypto.createHash('sha256').update(buffer).digest('hex');
}

// 상대 경로(슬래시 구분)를 운영체제 경로로 바꿔 기준 폴더와 합친다. (2026-10-23 WB03-M1)
function resolveIn(root, relativePath) {
    return path.join(root, ...relativePath.split('/'));
}

// 원본 자산을 읽어 매니페스트 객체를 만든다. 원본 파일이 없으면 오류를 던진다. (2026-10-23 WB03-M1)
function buildManifest() {
    const files = ASSET_FILES.map((asset) => {
        const source = resolveIn(REPO_ROOT, sourceOf(asset));
        if (!fs.existsSync(source)) throw new Error(`원본 자산이 없습니다: ${sourceOf(asset)}`);
        const bytes = fs.readFileSync(source);
        return {
            path: asset.path,
            source: sourceOf(asset),
            bundle: asset.bundle,
            size: bytes.length,
            sha256: sha256(bytes),
            use: asset.use,
        };
    });
    return {
        format: MANIFEST_FORMAT,
        generator: 'webpj/tools/prepare-assets.js',
        source: 'assets/game-data',
        description: 'webpj 공개 루트의 원본 자산 복사본 목록. 파일은 변환 없이 복사하며 크기·SHA-256 은 원본(각 항목의 source)과 같다.',
        bundles: BUNDLES,
        files,
    };
}

// 매니페스트를 JSON 문자열(UTF-8, LF, 두 칸 들여쓰기)로 만든다. 같은 입력이면 같은 문자열이 나온다. (2026-10-23 WB03-M1)
function serializeManifest(manifest) {
    return `${JSON.stringify(manifest, null, 2)}\n`;
}

// 원본을 복사하고 매니페스트를 쓴다. 복사한 파일 목록을 돌려준다. (2026-10-23 WB03-M1)
function prepareAssets() {
    const manifest = buildManifest();
    // 각 자산을 원본과 같은 상대 경로로 복사한다.
    for (const entry of manifest.files) {
        const target = resolveIn(DATA_ROOT, entry.path);
        fs.mkdirSync(path.dirname(target), { recursive: true });
        fs.copyFileSync(resolveIn(REPO_ROOT, entry.source), target);
    }
    fs.writeFileSync(MANIFEST_PATH, serializeManifest(manifest), 'utf8');
    return manifest.files.map((entry) => entry.path);
}

// 복사본·매니페스트가 현재 원본과 같은지 검사한다. 문제 설명 문자열 목록을 돌려준다(비어 있으면 정상). (2026-10-23 WB03-M1)
function checkAssets() {
    const problems = [];
    let expected;
    try {
        expected = buildManifest();
    } catch (error) {
        return [error.message];
    }
    if (!fs.existsSync(MANIFEST_PATH)) return ['매니페스트가 없습니다: webpj/www/data/manifest.json'];
    const written = fs.readFileSync(MANIFEST_PATH, 'utf8');
    if (written !== serializeManifest(expected)) problems.push('매니페스트 내용이 현재 원본·자산 목록과 다릅니다.');
    // 각 복사본의 존재·크기·해시를 원본 기준으로 확인한다.
    for (const entry of expected.files) {
        const target = resolveIn(DATA_ROOT, entry.path);
        if (!fs.existsSync(target)) {
            problems.push(`복사본이 없습니다: www/data/${entry.path}`);
            continue;
        }
        const bytes = fs.readFileSync(target);
        if (bytes.length !== entry.size || sha256(bytes) !== entry.sha256) problems.push(`복사본이 원본과 다릅니다: www/data/${entry.path}`);
    }
    return problems;
}

// 명령행 진입점이다. --check 면 검사만 하고, 아니면 복사와 매니페스트 작성을 한다. (2026-10-23 WB03-M1)
function main(argv) {
    if (argv.includes('--check')) {
        const problems = checkAssets();
        // 발견한 문제를 한 줄씩 알린다.
        for (const problem of problems) console.error(`[webpj assets] ${problem}`);
        if (problems.length === 0) console.log('[webpj assets] 복사본과 매니페스트가 원본과 같습니다.');
        return problems.length === 0 ? 0 : 1;
    }
    const copied = prepareAssets();
    console.log(`[webpj assets] ${copied.length}개 파일을 webpj/www/data 로 복사하고 manifest.json 을 썼습니다.`);
    return 0;
}

if (require.main === module) process.exitCode = main(process.argv.slice(2));

module.exports = { ASSET_FILES, BUNDLES, MANIFEST_FORMAT, SOURCE_ROOT, DATA_ROOT, MANIFEST_PATH, buildManifest, checkAssets, prepareAssets, sha256 };
