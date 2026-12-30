// elecpj 렌더러 번들의 webpack 설정이다: src/bootstrap-electron.js 에서 import 로 닿는 모든 스크립트(webpj 공유 소스 포함)를 app/dist/netstorm-electron.bundle.js 하나로 묶는다.
// 사용(elecpj 폴더에서): `npm run build`(운영, 최소화) · `npm run build:dev`(개발, 소스 맵). webpj 의 webpack·플러그인을 그대로 빌려 써서 공유 소스를 같은 도구로 묶는다.
//   그래서 빌드 전에 webpj 의존성(`npm --prefix webpj ci`)이 설치돼 있어야 한다. 출력은 elecpj/app/dist 에만 쓰며 webpj/www/dist 는 건드리지 않는다.
// 선행 ESLint 관문(elecpj 범위)과 모드 실행기 내장(ModWorkerBundlePlugin)은 webpj 와 같은 순서로 건다.
// (2026-12-01 WB04-E1506: elecpj 구조 신설 때 추가)
'use strict';

// 경로 처리를 위한 Node 모듈이다.
const path = require('node:path');
const fs = require('node:fs'); // LAN 구성의 신뢰 실행 원문을 빌드 시 읽고 임의 런타임 파일 접근은 제공하지 않는다.
const { createRequire } = require('node:module');

// webpj 폴더의 절대 경로와, 그 폴더의 node_modules 에서 패키지를 찾는 require 다. webpack 인스턴스를 하나로 맞추기 위해 elecpj 는 webpack 을 따로 설치하지 않는다. (2026-12-01 WB04-E1506)
const WEBPJ_ROOT = path.resolve(__dirname, '..', 'webpj');
const webpjRequire = createRequire(path.join(WEBPJ_ROOT, 'package.json'));
const webpack = webpjRequire('webpack');
const TerserPlugin = webpjRequire('terser-webpack-plugin');
const { ESLintBeforeBuildPlugin } = require(path.join(WEBPJ_ROOT, 'tools', 'eslint-before-build.js'));
const { ModWorkerBundlePlugin } = require(path.join(WEBPJ_ROOT, 'tools', 'mod-worker-bundle.js'));

// 산출 번들 파일 이름이다. app/index.html 의 <script> 와 같아야 한다. (2026-12-01 WB04-E1506)
const BUNDLE_NAME = 'netstorm-electron.bundle.js';

// 메인 메뉴를 바꾸는 별도 스크립트의 원본과 산출물 이름이다. 번들에 묶지 않고 같은 바이트로 옆에 복사한다. (2026-12-30 WB04-E3071, EL-HOME-1)
const HOMEPAGE_SOURCE = path.resolve(__dirname, 'app', 'homepage.js'), HOMEPAGE_NAME = 'homepage.js';

// app/homepage.js 를 최소화하지 않고 출력 폴더에 넣는 플러그인이다. app/dist 는 빌드마다 비우고 Git 에도 없으므로 원본을 따로 둔다. 원본이 없으면 복사하지 않는다(게임은 404 로그만 남기고 동작한다).
class HomepageCopyPlugin {
    // 다른 처리(최소화·모드 실행기 삽입)가 끝난 마지막 단계에 자산을 더한다.
    apply(compiler) {
        compiler.hooks.thisCompilation.tap('HomepageCopyPlugin', (compilation) => {
            compilation.hooks.processAssets.tap({ name: 'HomepageCopyPlugin', stage: webpack.Compilation.PROCESS_ASSETS_STAGE_REPORT }, () => {
                if (!fs.existsSync(HOMEPAGE_SOURCE)) { compilation.missingDependencies.add(HOMEPAGE_SOURCE); return; }
                compilation.fileDependencies.add(HOMEPAGE_SOURCE);
                compilation.emitAsset(HOMEPAGE_NAME, new webpack.sources.RawSource(fs.readFileSync(HOMEPAGE_SOURCE)), { minimized: true }); // 이미 처리한 자산으로 표시해 Terser 가 주석을 지우지 않게 한다.
            });
        });
    }
}

// webpack 이 부르는 설정 함수다. argv.mode 가 development 면 개발 번들, 그 밖에는 운영 번들이다. (2026-12-01 WB04-E1506)
function config(env, argv = {}) {
    const production = argv.mode !== 'development';
    return {
        context: __dirname,
        mode: production ? 'production' : 'development',
        entry: { 'netstorm-electron': path.resolve(__dirname, 'src', 'bootstrap-electron.js') },
        output: {
            path: path.resolve(__dirname, 'app', 'dist'),
            filename: BUNDLE_NAME,
            clean: true, // app/dist 의 파일은 모두 빌드가 다시 만들므로 비운다(homepage.js 는 HomepageCopyPlugin 이 복사한다).
            compareBeforeEmit: false,
            publicPath: 'auto',
        },
        devtool: production ? false : 'source-map',
        target: 'web',
        plugins: [
            new ESLintBeforeBuildPlugin(__dirname),
            new ModWorkerBundlePlugin({ bundle: BUNDLE_NAME }),
            new HomepageCopyPlugin(),
            new webpack.DefinePlugin({ 'process.env.BABEL_8_BREAKING': 'false', 'process.env.BABEL_TYPES_8_BREAKING': 'false' }),
            new webpack.DefinePlugin({ NETSTORM_LAN_TRUSTED_SOURCES: JSON.stringify({api:fs.readFileSync(path.join(WEBPJ_ROOT,'../cpppj/assets/modding/v0/mod-api.js'),'utf8'),math:fs.readFileSync(path.join(WEBPJ_ROOT,'../cpppj/assets/modding/v0/mod-math.js'),'utf8')}) }),
            new webpack.ProvidePlugin({ NETSTORM_RECOVERY_PARSE: [webpjRequire.resolve('acorn'), 'parse'] }), // 복구 원문도 실행 없이 현재 빌드의 같은 분석기로 검증한다.
        ],
        optimization: {
            minimize: production,
            // webpj 와 같이 클래스·함수 이름을 보존한다(진단·오류 문구가 constructor.name 을 쓴다).
            minimizer: [new TerserPlugin({ extractComments: false, terserOptions: { keep_classnames: true, keep_fnames: true, format: { comments: false } } })],
            splitChunks: false,
            runtimeChunk: false,
        },
        performance: { hints: false },
    };
}

module.exports = config;
module.exports.BUNDLE_NAME = BUNDLE_NAME;
module.exports.WEBPJ_ROOT = WEBPJ_ROOT;
