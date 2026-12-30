// 메인 프로세스의 cfg 변환과 편집 목록 모델을 별도 CommonJS로 묶는다. Node API/DOM 장치는 넣지 않는다.
// 사용: npm run build:host. renderer 빌드의 clean 뒤 실행하며 app/dist의 다른 파일은 지우지 않는다.
'use strict';
// 경로 처리를 위한 Node 모듈이다.
const path = require('node:path');
const fs = require('node:fs'); // 신뢰 실행 원문은 renderer와 같은 불변 CPP 자산을 빌드 때만 읽는다.
const { createRequire } = require('node:module');
const webpjRequire = createRequire(path.resolve(__dirname, '../webpj/package.json')), webpack = webpjRequire('webpack'); // 기존 웹 의존성의 같은 구문 분석기를 정적으로 동봉한다.
// 호스트 변환만 빌드해도 elecpj 소스 검사를 먼저 수행한다.
const { ESLintBeforeBuildPlugin } = require('../webpj/tools/eslint-before-build.js');

module.exports = {
    mode: 'production',
    target: 'node',
    entry: { root: path.resolve(__dirname, 'src', 'host', 'root-server-codec.js'), options: path.resolve(__dirname, 'src', 'host', 'options-codec.js'), editor: path.resolve(__dirname, 'src', 'host', 'editor-catalog-codec.js'), recovery: path.resolve(__dirname, 'src', 'host', 'lan-recovery-service.js') },
    output: { path: path.resolve(__dirname, 'app', 'dist'), filename: '[name]-host.cjs', library: { type: 'commonjs2' }, clean: false },
    devtool: false,
    plugins: [new ESLintBeforeBuildPlugin(__dirname), new webpack.ProvidePlugin({ NETSTORM_RECOVERY_PARSE: [webpjRequire.resolve('acorn'), 'parse'] }), new webpack.DefinePlugin({ NETSTORM_LAN_TRUSTED_SOURCES: JSON.stringify({ api: fs.readFileSync(path.resolve(__dirname, '../cpppj/assets/modding/v0/mod-api.js'), 'utf8'), math: fs.readFileSync(path.resolve(__dirname, '../cpppj/assets/modding/v0/mod-math.js'), 'utf8') }) })],
    performance: { hints: false },
};
