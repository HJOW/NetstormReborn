// 메인 프로세스의 cfg 변환과 편집 목록 모델을 별도 CommonJS로 묶는다. Node API/DOM 장치는 넣지 않는다.
// 사용: npm run build:host. renderer 빌드의 clean 뒤 실행하며 app/dist의 다른 파일은 지우지 않는다.
'use strict';
const path = require('node:path');
// 호스트 변환만 빌드해도 elecpj 소스 검사를 먼저 수행한다.
const { ESLintBeforeBuildPlugin } = require('../webpj/tools/eslint-before-build.js');

module.exports = {
    mode: 'production',
    target: 'node',
    entry: { root: path.resolve(__dirname, 'src', 'host', 'root-server-codec.js'), options: path.resolve(__dirname, 'src', 'host', 'options-codec.js'), editor: path.resolve(__dirname, 'src', 'host', 'editor-catalog-codec.js'), recovery: path.resolve(__dirname, 'src', 'host', 'lan-recovery-service.js') },
    output: { path: path.resolve(__dirname, 'app', 'dist'), filename: '[name]-host.cjs', library: { type: 'commonjs2' }, clean: false },
    devtool: false,
    plugins: [new ESLintBeforeBuildPlugin(__dirname)],
    performance: { hints: false },
};
