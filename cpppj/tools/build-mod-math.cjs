// WB의 고정 JS 수학/lock 전이를 네이티브 QuickJS용 단일 ES 모듈과 라이선스 자료로 묶는다.
'use strict';
// 파일 입출력, 경로 처리, 해시 계산에 쓰는 Node 기본 모듈이다.
const fs = require('node:fs'), path = require('node:path'), crypto = require('node:crypto');
// 같은 저장소의 WB 고정 의존성을 사용하며 다운로드나 npm 설치를 수행하지 않는다.
const repo = path.resolve(__dirname, '../..'), web = path.join(repo, 'webpj'), output = path.join(repo, 'cpppj/assets/modding/v0');
const webpack = require(path.join(web, 'node_modules/webpack'));
// 원문 파일을 SHA-256으로 기록해 재생성 입력을 추적한다.
function digest(file) { return crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex'); }
// 실제 전이 그래프의 고정 package.json을 Node 탐색 규칙으로 찾는다.
function locate(name, origin) {
    let directory = origin;
    // 파일 루트까지 찾은 뒤에도 없으면 고지를 빼지 않고 실패한다.
    while (true) {
        const candidate = path.join(directory, 'node_modules', name);
        if (fs.existsSync(path.join(candidate, 'package.json'))) return candidate;
        const parent = path.dirname(directory);
        if (parent === directory) throw new Error('고정 수학 의존성 누락: ' + name);
        directory = parent;
    }
}
// WB가 보존한 같은 버전의 원문 라이선스/추가 고지를 복사한다.
function collectLicenses() {
    const seen = new Set(), packages = [];
    const reference = JSON.parse(fs.readFileSync(path.join(web, 'www/licenses/mod-worker/index.json'), 'utf8'));
    // 패키지 경로별 중복을 없애고 런타임 의존성만 재귀적으로 수집한다.
    function visit(directory) {
        if (seen.has(directory)) return;
        seen.add(directory);
        const pkg = JSON.parse(fs.readFileSync(path.join(directory, 'package.json'), 'utf8'));
        const recorded = reference.packages.find(item => item.name === pkg.name && item.version === pkg.version);
        if (!recorded) throw new Error('WB의 고정 라이선스 고지 누락: ' + pkg.name + '@' + pkg.version);
        // 원문 바이트와 소스 선두의 Sun/FreeBSD 추가 고지를 그대로 보존한다.
        for (const file of recorded.files) {
            const target = path.join(output, 'licenses/math', file);
            fs.mkdirSync(path.dirname(target), { recursive: true });
            fs.copyFileSync(path.join(web, 'www/licenses/mod-worker', file), target);
        }
        packages.push(recorded);
        // 선택/개발 의존성을 제외한 실행 전이만 방문한다.
        for (const name of Object.keys(pkg.dependencies ?? {})) visit(locate(name, directory));
    }
    // 공통 프로필의 직접 구현 네 개가 고정 그래프의 시작점이다.
    for (const name of ['@stdlib/math-base-special-sin', '@stdlib/math-base-special-cos', '@stdlib/math-base-special-atan2', '@stdlib/math-base-special-pow']) visit(locate(name, web));
    packages.sort((a, b) => a.name < b.name ? -1 : a.name > b.name ? 1 : a.version.localeCompare(b.version));
    const unique = packages.filter((item, index) => index === 0 || item.name !== packages[index - 1].name || item.version !== packages[index - 1].version);
    fs.writeFileSync(path.join(output, 'licenses/math/index.json'), JSON.stringify({ profile: 'stdlib-fdlibm-js-v0', packages: unique }, null, 2) + '\n', 'utf8');
    return unique.length;
}
// webpack의 host 런타임을 실행하지 않고 ES 모듈 자산을 생성하는 개발 도구다.
const compiler = webpack({
    context: web, mode: 'production', entry: path.join(web, 'www/modding/mod-math.js'), target: 'web',
    experiments: { outputModule: true },
    output: { path: output, filename: 'mod-math.js', library: { type: 'module' }, module: true, clean: false },
    devtool: false, performance: { hints: false },
    optimization: { minimize: false, splitChunks: false, runtimeChunk: false },
});
// 최종 자산/출처/고지를 모두 만든 후에만 성공을 보고한다.
compiler.run((error, stats) => {
    compiler.close(closeError => {
        if (error || closeError || stats?.hasErrors()) {
            process.stderr.write(String(error ?? closeError ?? stats.toString({ all: false, errors: true })) + '\n');
            process.exitCode = 1; return;
        }
        try {
            const licenses = collectLicenses();
            const bundle = path.join(output, 'mod-math.js');
            const provenance = {
                profile: 'stdlib-fdlibm-js-v0', apiVersion: '0.1.0',
                entry: 'webpj/www/modding/mod-math.js', entrySha256: digest(path.join(web, 'www/modding/mod-math.js')),
                lock: 'webpj/package-lock.json', lockSha256: digest(path.join(web, 'package-lock.json')),
                webpack: require(path.join(web, 'node_modules/webpack/package.json')).version,
                bytes: fs.statSync(bundle).size, sha256: digest(bundle), licensePackages: licenses,
            };
            fs.writeFileSync(path.join(output, 'math-sources.json'), JSON.stringify(provenance, null, 2) + '\n', 'utf8');
            process.stdout.write(JSON.stringify(provenance) + '\n');
        } catch (failure) { process.stderr.write(String(failure) + '\n'); process.exitCode = 1; }
    });
});
