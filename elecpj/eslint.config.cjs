// elecpj 에 ESLint 권장 규칙을 적용하는 flat 설정이다. 규칙은 webpj 와 같고 패키지(@eslint/js·globals)는 webpj 의 node_modules 에서 빌린다.
// 사용(elecpj 폴더에서): `npm run lint`. webpj 공유 소스는 webpj 의 lint 가 맡으므로 여기서는 elecpj 폴더만 검사한다.
// (2026-12-01 WB04-E1506: elecpj 구조 신설 때 추가)
'use strict';

// 경로 처리를 위한 Node 모듈이다.
const path = require('node:path');
// 다른 패키지 위치를 기준으로 require를 만드는 함수이다.
const { createRequire } = require('node:module');

// webpj 의 node_modules 에서 패키지를 찾는 require 와, ESLint 공식 권장 규칙·실행 환경 전역 이름표다. (2026-12-01 WB04-E1506)
const webpjRequire = createRequire(path.join(__dirname, '..', 'webpj', 'package.json'));
const js = webpjRequire('@eslint/js');
const globals = webpjRequire('globals');

module.exports = [
    // 의존성·생성 번들·패키징 산출물은 검사하지 않는다.
    { ignores: ['**/node_modules/**', 'app/dist/**', 'out/**'] },
    js.configs.recommended,
    {
        // webpj 와 같이 콜백 인수/예외 이름은 미사용 검사에서 뺀다.
        rules: { 'no-unused-vars': ['error', { args: 'none', caughtErrors: 'none' }] },
        linterOptions: { reportUnusedDisableDirectives: 'error' },
    },
    {
        // 메인 프로세스·preload·설정·도구는 CommonJS 이며 Node 전역을 쓴다.
        files: ['*.{js,cjs}', 'main/**/*.js', 'preload/**/*.js', 'tools/**/*.{js,cjs}', 'server/**/*.cjs'], // server/는 19차 단독 Node 서버 진입이다(2026-12-23 E2987).
        languageOptions: { sourceType: 'commonjs', globals: globals.node },
    },
    {
        // Node 에서 실행하는 ES 모듈 검사와 도구다.
        files: ['*.mjs', 'tools/**/*.mjs', 'tests/**/*.mjs'],
        languageOptions: { sourceType: 'module', globals: globals.node },
    },
    {
        // 렌더러 소스는 브라우저 ES 모듈이며 Node 전역을 허용하지 않는다.
        files: ['src/**/*.js'],
        languageOptions: { sourceType: 'module', globals: globals.browser },
    },
    {
        // 번들 밖에서 일반 스크립트로 실행하는 homepage.js 다. 템플릿의 setup 인자는 아직 쓰지 않는다. (2026-12-30 WB04-E3071)
        files: ['app/homepage.js'],
        languageOptions: { sourceType: 'script', globals: globals.browser },
    },
];
