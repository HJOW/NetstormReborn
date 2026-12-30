// 현재 자산/입력 환경에서 지정 커밋의 모든 웹 JS를 읽기 전용으로 제공해 AI·허용 대기/튜토리얼 L3의 첫 깨짐을 조사한다.
// 사용: node webpj/tools/l3-ai-history.mjs <커밋> <출력 폴더> [마지막 프레임=1000] [ai-only|full] [허용 오라클 폴더] [batch|single]. ai-only는 현재 엔진에서 AI5모듈만 역사 버전으로 바꾼 비교다. 실제 실행 확인 규칙을 적용한다.
/* global window */
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { createRequire } from 'node:module';
import { execFileSync } from 'node:child_process';
import { createHash } from 'node:crypto';
import { spawn } from 'node:child_process';
import { compareSessionDumps } from './session-dump-compare.mjs';
import { readPng, indexedToRgb, encodeIndexedPng } from './image-files.mjs';
import { compareImages } from './screen-compare.mjs';

// 역사 소스는 Git blob만 읽으며 작업 트리/기존 fixture를 바꾸지 않는다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
const revision = execFileSync('git', ['rev-parse', '--verify', `${process.argv[2]}^{commit}`], { cwd: root, encoding: 'utf8' }).trim();
const output = path.resolve(process.argv[3]);
const last = Number(process.argv[4] ?? 1000);
// 원인 격리 때만 현재 엔진 위에 다섯 AI 정책 모듈의 원문을 얹는다.
const aiOnly = process.argv[5] === 'ai-only';
// 튜토리얼은 공격/포획·희생·승리 입력을 시작하기 전의 감사된 최대 프레임까지만 허용한다.
const TUTORIAL_LIMITS = new Map([['tutorial2-l3', 4900], ['tutorial3-l3', 3000], ['tutorial6-crossbow-build-l3', 6100], ['tutorial6-crossbow-production-l3', 5600]]);
// 폴더를 지정한 대기/튜토리얼 비교는 아군 AI를 켜지 않고 기존 단계표/표시 시점을 사용한다.
const oracleName = process.argv[6] ?? null;
// single은 정식 단일 프레임 호출과 같은 CDP 경계를 사용해 묶음 호출의 영향을 별도로 조사한다.
const batchIdleFrames = (process.argv[7] ?? 'batch') === 'batch';
if (process.argv[7] !== undefined && !['batch', 'single'].includes(process.argv[7])) throw new RangeError('역사 재생 호출 방식은 batch 또는 single이다.');
if (oracleName !== null && !/^campaign[1-3]-[1-6]-wait-l3$/u.test(oracleName) && !TUTORIAL_LIMITS.has(oracleName)) throw new RangeError('역사 비교의 추가 경로는 감사된 대기/튜토리얼 오라클만 허용한다.');
// 이름 검증 뒤의 최대 범위를 먼저 확정하여 브라우저 생성 전에 금지 구간을 거부한다.
const safeThrough = oracleName === null ? 12000 : TUTORIAL_LIMITS.get(oracleName) ?? 1200;
const base = aiOnly ? execFileSync('git', ['rev-parse', 'HEAD'], { cwd: root, encoding: 'utf8' }).trim() : revision;
const aiFiles = ['raw-ai-collectors.js', 'raw-ai-preparation.js', 'raw-campaign-session-ai-production.js', 'raw-campaign-session-ai-world.js', 'raw-ai-drop-actions.js'];
if (!Number.isInteger(last) || last < 100 || last > safeThrough) throw new RangeError(`역사 재생은100~${safeThrough}프레임의 허용 구간이다.`);
// 저장소의 webpj/package.json 을 기준으로 모듈을 불러오는 require 함수이다.
const require = createRequire(path.join(root, 'webpj/package.json'));
// 브라우저 자동화에 쓰는 Playwright 의 Chromium 이다.
const { chromium } = require('playwright');
// L3 입력 단계표를 실행하는 함수이다.
const { runL3 } = require('./e2e/l3-common.js');
// 테스트용 아군 AI 를 설치하는 함수이다.
const { installAllyAi } = require('./e2e/ally-ai-test-control.js');
// 비교 기준인 cpppj 오라클 폴더로, 이름이 없으면 기본 AI 관측을 쓴다.
const oracle = oracleName === null ? path.join(root, 'webpj/tests/fixtures/cpppj/product-1370-ai/campaign1-1-ai-l3') : path.join(root, 'webpj/tests/fixtures/cpppj/candidate-225553df', oracleName);
// 오라클 폴더의 입력 단계표이다.
const plan = JSON.parse(fs.readFileSync(path.join(oracle, 'steps.json'), 'utf8'));
// 제외한 원본 단계 수를 기록하고 금지 suffix를 실제 runL3에 전달하지 않는다.
const excludedSteps = plan.steps.filter(([frame]) => frame > last).length;
plan.steps = plan.steps.filter(([frame]) => frame <= last);
if (!plan.steps.some(([, op]) => op === 'snapshot' || op === 'session-dump')) throw new RangeError('허용 범위에 실제 비교 체크포인트가 없다.');
fs.mkdirSync(output, { recursive: true });

// 한 cat-file 프로세스로 원문을 읽어 HTTP 요청마다 Git을 실행하지 않는다.
const files = execFileSync('git', ['ls-tree', '-r', '--name-only', base, '--', 'webpj/www'], { cwd: root, encoding: 'utf8' }).trim().split('\n').filter(name => name.endsWith('.js') && !name.includes('/dist/'));
const batch = execFileSync('git', ['cat-file', '--batch'], { cwd: root, input: files.map(name => `${aiOnly && aiFiles.some(file => name === 'webpj/www/core/' + file) ? revision : base}:${name}`).join('\n') + '\n', maxBuffer: 64 * 1024 * 1024 });
const sources = new Map(), provenance = [], served = new Set();
// git cat-file 일괄 출력에서 다음 blob 을 읽을 바이트 위치이다.
let at = 0;
// blob 헤더의 바이트 길이로 읽어 JS 본문의 줄바꿈을 헤더로 오인하지 않는다.
for (const name of files) {
    // 현재 blob 머리줄의 끝 위치와 그 필드, 본문 바이트 길이이다.
    const end = batch.indexOf(10, at), header = batch.subarray(at, end).toString('utf8').split(' '), size = Number(header[2]);
    if (end < 0 || header[1] !== 'blob' || !Number.isSafeInteger(size)) throw new Error('Git JS blob 머리 오류: ' + name);
    // 머리줄 다음의 본문 바이트를 잘라 내고 다음 위치를 구한다.
    const body = batch.subarray(end + 1, end + 1 + size); at = end + 1 + size + 1;
    sources.set('/' + name.slice('webpj/www/'.length), body);
    provenance.push({ name, sha256: createHash('sha256').update(body).digest('hex') });
}
// 재생 조건과 체크포인트 결과·오류를 모으는 보고서이다.
const report = { revision, base, aiOnly, oracleName, last, safeThrough, excludedSteps, batchIdleFrames, sourceFiles: sources.size, missing: [], checkpoints: [], errors: [], dataPolicy: aiOnly ? '현재 엔진 JS에서 AI5모듈만 지정 역사 커밋으로 제공하며 data/debug.html은 공통이다.' : '현재 data/와 debug.html을 공통 입력으로 사용하고 모든 JS는 지정 커밋에서 제공한다.' };
// 소유한 서버와 브라우저만 닫는다.
let browser, server;
try {
    server = spawn(process.execPath, ['server.js'], { cwd: path.join(root, 'webpj'), windowsHide: true, stdio: 'ignore' });
    // 기존 다른 작업의 서버가 있으면 그대로 재사용한다.
    for (let attempt = 0; attempt < 100; attempt += 1) {
        try { if ((await fetch('http://localhost:9803/')).ok) break; } catch { /* 새 서버가 준비될 동안만 재확인한다. */ }
        await new Promise(resolve => setTimeout(resolve, 100));
    }
    browser = await chromium.launch();
    // 지정 커밋의 JS 를 제공하도록 context 생성을 감싼 브라우저 대용 객체이다.
    const historical = { newContext: async options => {
        const context = await browser.newContext({ baseURL: 'http://localhost:9803', ...options });
        await context.route('**/*', async route => {
            const url = new URL(route.request().url()), name = decodeURIComponent(url.pathname);
            if (url.origin !== 'http://localhost:9803' || !name.endsWith('.js')) { await route.continue(); return; }
            const body = sources.get(name);
            if (!body) { report.missing.push(name); await route.abort('failed'); return; }
            served.add(name);
            await route.fulfill({ status: 200, contentType: 'text/javascript; charset=utf-8', body });
        });
        return context;
    } };
    // 지정 브라우저로 L3 단계를 비교 없이 재생한 결과와 오류이다.
    const { results, errors } = await runL3({ browser: historical, plan, oracleDir: oracle, compare: false, snapshotPhase: oracleName ? 'presented' : 'frameEnd', sessionDumpOptions: oracleName ? {} : { includeAi: true }, batchIdleFrames, prepareMission: oracleName ? null : async page => {
        // 과거 오라클은 20차 개선 전략 이전의 테스트 아군 AI이므로 기존 전략으로 고정한다(2026-12-24 E3011).
        await installAllyAi(page, 'thewarbegins', { allyPolicy: 'legacy' });
        // 기존 AI 오라클 검사와 같이 물리 Canvas 복사만 미루고 Renderer/Kernel의 모든 프레임은 실행한다.
        await page.evaluate(() => { window.netstorm._presenter.present = () => {}; });
    } });
    report.errors = errors;
    // 상태/화면을 각 독립 CPP 체크포인트에 대조하고 현재 산출물을 별도 폴더에 보존한다.
    for (const [key, value] of Object.entries(results)) {
        if (key.startsWith('session-dump:')) {
            // 덤프 이름과 같은 이름의 오라클 TSV 원문이다.
            const name = key.slice(13), expected = fs.readFileSync(path.join(oracle, `${name}.tsv`), 'utf8');
            fs.writeFileSync(path.join(output, `${name}.web.tsv`), value);
            // player 항목을 뺀 Session 덤프 차이의 키 목록이다.
            const keys = compareSessionDumps(expected, value, { ignoreSpOwnerZero: true }).differences.filter(item => !item.key.startsWith('player:')).map(item => item.key);
            report.checkpoints.push({ name, kind: 'dump', differences: keys.length, first: keys.slice(0, 12) });
        } else if (key.startsWith('snapshot:')) {
            // 스냅샷 이름과 768바이트 RGB 색표 버퍼이다.
            const name = key.slice(9), palette = new Uint8Array(768);
            // Tutorial6의 옛 입자 허용 조건을 조사할 때 RGB 변환 전 네 실제 색 번호도 보존한다.
            if (oracleName === 'tutorial6-crossbow-production-l3' && name === 'upgrade4390') report.constructionPixels = [[302, 386], [307, 421], [287, 443], [388, 444]].map(([x, y]) => ({ x, y, index: value.pixels[y * value.width + x] }));
            // Client BGRX 색표를 PNG 비교기의 RGB로 바꾼다.
            for (let index = 0; index < 256; index += 1) { palette[index * 3] = value.palette[index * 4 + 2]; palette[index * 3 + 1] = value.palette[index * 4 + 1]; palette[index * 3 + 2] = value.palette[index * 4]; }
            // 색 번호 화면을 색표로 바꾼 웹의 RGB 그림이다.
            const actual = indexedToRgb({ width: value.width, height: value.height, pixels: Uint8Array.from(value.pixels) }, palette);
            // 오라클 PNG 와 웹 화면의 픽셀 차이이다.
            const difference = compareImages(readPng(fs.readFileSync(path.join(oracle, `${name}.png`))), actual, []);
            fs.writeFileSync(path.join(output, `${name}.web.png`), encodeIndexedPng(actual));
            report.checkpoints.push({ name, kind: 'screen', pixels: difference.outside, box: difference.outsideBox });
        }
    }
    report.servedModules = served.size;
    report.ok = report.errors.length === 0 && report.missing.length === 0 && served.has('/netstorm.js');
    if (!report.ok) process.exitCode = 1;
} catch (error) { report.ok = false; report.failure = error.stack ?? String(error); process.exitCode = 1; }
finally {
    await browser?.close(); server?.kill();
    fs.writeFileSync(path.join(output, 'sources.json'), JSON.stringify(provenance, null, 2) + '\n');
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2) + '\n');
    console.log(JSON.stringify(report, null, 2));
}
