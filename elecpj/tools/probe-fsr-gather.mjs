// 같은 실제 화면과 C++ 기준으로 표본 좌표의 양자화 후보를 독립적으로 비교한다.
// 사용: node elecpj/tools/probe-fsr-gather.mjs <메뉴 PNG> <C++ RGBA> <새 결과 폴더> [--easu] [--size=폭x높이] [--software].
/* global document, Image */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import http from 'node:http';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';

// 각 후보의 셰이더만 시험 서버에서 바꾸며 제품 소스는 수정하지 않는다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const require = createRequire(path.join(root, 'package.json'));
const webRequire = createRequire(path.join(root, '../webpj/package.json'));
const { _electron: electron } = webRequire('playwright');
const [input, reference, outputArgument, ...options] = process.argv.slice(2);
if (!input || !reference || !outputArgument) throw new Error('메뉴 PNG, C++ RGBA, 새 결과 폴더가 필요합니다.');
// 출력 크기와 독립 소프트웨어 GPU 선택은 결과에 함께 기록한다.
const mode = options.includes('--easu') ? '--easu' : null, software = options.includes('--software');
const size = options.find(value => /^--size=\d+x\d+$/u.test(value)) ?? '--size=3840x2160';
const [width, height] = size.slice(7).split('x').map(Number);
if (options.some(value => !['--easu', '--software', size].includes(value)) || ![width, height].every(value => Number.isSafeInteger(value) && value >= 1 && value <= 8192)) throw new Error('알 수 없거나 잘못된 검사 옵션입니다.');
// 결과를 저장할 폴더의 절대 경로다.
const output = path.resolve(outputArgument);
if (fs.existsSync(output)) throw new Error('새 결과 폴더가 필요합니다.');
fs.mkdirSync(output, { recursive: true });
// 비교 입력 화면을 base64로 읽는다.
const menu = fs.readFileSync(path.resolve(input)).toString('base64');
// C++ 기준 화면을 base64로 읽는다.
const cpp = fs.readFileSync(path.resolve(reference)).toString('base64');
// WebGL FSR 업스케일러의 소스 글이다.
const source = fs.readFileSync(path.join(root, 'src/platform/fsr-upscaler.js'), 'utf8');
// 생성된 FSR 셰이더 헤더 파일 내용이다.
const headers = fs.readFileSync(path.join(root, 'src/platform/fsr-headers.generated.js'));
// 셰이더에서 표본 좌표를 내림하는 식이며 후보값을 끼워 넣을 자리를 찾는 데 쓴다.
const marker = 'floor(p*vec2(s)-0.5)';
assert.equal(source.split(marker).length, 2);
// RCAS 선명화 호출 문장이며 EASU만 볼 때 이 문장을 바꿔 끼운다.
const sharpen = 'FsrRcasF(result.r,result.g,result.b,uvec2(uint(gl_FragCoord.x),uint(outputSize.y-gl_FragCoord.y)),c);';
assert.equal(source.split(sharpen).length, 2);
// --easu 모드면 선명화를 건너뛰고 EASU 결과를 그대로 읽는 셰이더 소스를 만든다.
const candidateSource = mode === '--easu' ? source.replace(sharpen, 'result=fetchTop(ivec2(int(gl_FragCoord.x),int(outputSize.y-gl_FragCoord.y))).rgb;') : source;
// 표본 좌표에 더해 볼 보정값 후보들이며 대조용 큰 값도 포함한다.
const variants = mode === '--easu' ? { original: '0.0', sensitivity_control: '0.55' } : { original: '0.0', plus_small: '0.0001', minus_small: '-0.0001', plus_half256: '0.001953125', minus_half256: '-0.001953125', sensitivity_control: '0.55' };
// 오류와 후보별 결과를 모으는 보고서, 로컬 서버와 앱 참조다.
const report = { errors: [], outputSize: [width, height], software, variants: null }; let server, application;
try {
    server = http.createServer((request, response) => {
        const match = /^\/(\w+)\/fsr-upscaler\.js$/u.exec(request.url);
        if (match && Object.hasOwn(variants, match[1])) {
            response.writeHead(200, { 'content-type': 'text/javascript; charset=utf-8' });
            response.end(candidateSource.replace(marker, `floor(p*vec2(s)-0.5+(${variants[match[1]]}))`));
        } else if (request.url.endsWith('/fsr-headers.generated.js')) {
            response.writeHead(200, { 'content-type': 'text/javascript; charset=utf-8' }); response.end(headers);
        } else { response.writeHead(200, { 'content-type': 'text/html; charset=utf-8' }); response.end('<!doctype html><title>FSR 좌표 검사</title>'); }
    });
    await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));
    application = await electron.launch({ executablePath: require('electron'), args: [root, ...(software ? ['--use-angle=swiftshader', '--enable-unsafe-swiftshader'] : [])], env: { ...process.env, NETSTORM_USER_DATA: path.join(output, 'UserData') }, timeout: 60000 });
    // 새 창이 열리는 것을 놓치지 않도록 창 이벤트 대기를 먼저 건다.
    const pending = application.waitForEvent('window');
    await application.evaluate(({ BrowserWindow }, url) => { const window = new BrowserWindow({ show: false, webPreferences: { sandbox: true, contextIsolation: true, nodeIntegration: false } }); window.loadURL(url); }, `http://127.0.0.1:${server.address().port}/`);
    // 숨김 창의 페이지를 받아 로딩을 기다리고 오류를 보고서에 모은다.
    const page = await pending; await page.waitForLoadState('load'); page.on('pageerror', error => report.errors.push(error.stack ?? error.message));
    report.variants = await page.evaluate(async ({ menuBase64, cppBase64, names, width, height }) => {
        const image = new Image(); image.src = 'data:image/png;base64,' + menuBase64; await image.decode();
        const inputCanvas = document.createElement('canvas'); inputCanvas.width = image.width; inputCanvas.height = image.height; inputCanvas.getContext('2d').drawImage(image, 0, 0);
        const binary = atob(cppBase64), referenceBytes = new Uint8Array(binary.length);
        // 참조 RGBA의 각 바이트를 브라우저 배열로 변환한다.
        for (let i = 0; i < binary.length; i++) referenceBytes[i] = binary.charCodeAt(i);
        const result = {};
        if (referenceBytes.length !== width * height * 4) throw new Error('C++ 출력 크기가 다릅니다.');
        // 각 후보를 같은 입력·해상도에서 렌더링하고 RGB 오차를 센다.
        for (const name of names) {
            const { createFsrUpscaler } = await import('/' + name + '/fsr-upscaler.js');
            const device = createFsrUpscaler(document); if (!device) throw new Error('WebGL2 미지원');
            const target = document.createElement('canvas'); target.width = width; target.height = height;
            const context = target.getContext('2d', { willReadFrequently: true }); context.drawImage(device.render(inputCanvas, width, height), 0, 0);
            const bytes = context.getImageData(0, 0, width, height).data; let sum = 0, max = 0, over7 = 0, over16 = 0;
            // 알파를 제외하고 채널별 절대 차이의 합과 큰 오차를 구한다.
            for (let i = 0; i < bytes.length; i += 4) for (let channel = 0; channel < 3; channel++) {
                const error = Math.abs(bytes[i + channel] - referenceBytes[i + channel]); sum += error; max = Math.max(max, error); if (error > 7) over7++; if (error > 16) over16++;
            }
            result[name] = { mean: sum / (width * height * 3), max, over7, over16 }; device.dispose();
        }
        return result;
    }, { menuBase64: menu, cppBase64: cpp, names: Object.keys(variants), width, height });
    // 같은 렌더러의 실제 WebGL 공급자를 기록해 다른 GPU 대조와 구분한다.
    report.renderer = await page.evaluate(() => { const gl = document.createElement('canvas').getContext('webgl2'), info = gl?.getExtension('WEBGL_debug_renderer_info'); return info ? gl.getParameter(info.UNMASKED_RENDERER_WEBGL) : null; });
    assert.deepEqual(report.errors, []);
    assert.notDeepEqual(report.variants.sensitivity_control, report.variants.original);
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; }
finally {
    if (application) await application.close();
    if (server) await new Promise(resolve => server.close(resolve));
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8');
    console.log(JSON.stringify(report, null, 2));
}
