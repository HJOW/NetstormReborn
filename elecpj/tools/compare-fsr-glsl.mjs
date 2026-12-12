// C++ FSR 기준 픽셀과 동일 입력의 WebGL2 두 패스 결과를 비교한다.
// 사용: node elecpj/tools/compare-fsr-glsl.mjs <새 결과 폴더> [chromium|electron].
/* global document */
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 원본 AMD 헤더와 C++ 결과는 읽기만 하며 진단 결과는 별도 폴더에 둔다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const require = createRequire(path.join(root, '../webpj/package.json'));
const { chromium, _electron: electron } = require('playwright');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'fsr-compare-' + Date.now()));
const mode = process.argv[3] || 'chromium';
if (!['chromium', 'electron'].includes(mode)) throw new Error('지원하지 않는 비교 환경입니다.');
if (fs.existsSync(output)) throw new Error('새 결과 폴더가 필요합니다.');
fs.mkdirSync(output, { recursive: true });
const headers = ['ffx_a.h', 'ffx_fsr1.h'].map(name => fs.readFileSync(path.join(root, '..', 'cpppj', 'third_party', 'fsr1', name), 'utf8'));
const report = { mode, errors: [], external: [], results: {} }; let browser, application;
try {
    let page;
    if (mode === 'electron') {
        const electronRequire = createRequire(path.join(root, 'package.json'));
        const { OptionsFileStore } = electronRequire('./main/options-file-store.js');
        const user = path.join(output, 'UserData');
        new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));
        application = await electron.launch({ executablePath: electronRequire('electron'), args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 });
        page = await application.firstWindow();
        page.on('pageerror', error => report.errors.push(error.stack ?? error.message));
        page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); });
        await enterMainMenu(page);
    } else {
        browser = await chromium.launch({ headless: true, args: ['--enable-unsafe-swiftshader'] });
        page = await browser.newPage(); await page.setContent('<!doctype html><title>FSR 픽셀 비교</title>');
    }
    const images = await page.evaluate(([common, fsr]) => {
        const canvas = document.createElement('canvas'); canvas.width = 48; canvas.height = 36;
        const gl = canvas.getContext('webgl2', { antialias: false, preserveDrawingBuffer: true });
        if (!gl) throw new Error('WebGL2 미지원');
        // 위쪽부터 센 좌표를 텍스처의 아래쪽부터 센 좌표로 변환한다.
        const gather = (name, channel) => `AF4 ${name}(AF2 p){ivec2 s=textureSize(image,0);ivec2 q=ivec2(floor(p*vec2(s)-0.5));return vec4(fetchTop(q+ivec2(0,1)).${channel},fetchTop(q+ivec2(1,1)).${channel},fetchTop(q+ivec2(1,0)).${channel},fetchTop(q).${channel});}\n`;
        const callbacks = `uniform sampler2D image;\nvec4 fetchTop(ivec2 p){ivec2 s=textureSize(image,0);p=clamp(p,ivec2(0),s-1);return texelFetch(image,ivec2(p.x,s.y-1-p.y),0);}\n${gather('FsrEasuRF', 'r')}${gather('FsrEasuGF', 'g')}${gather('FsrEasuBF', 'b')}AF4 FsrRcasLoadF(ASU2 p){return fetchTop(p);}\nvoid FsrRcasInputF(inout AF1 r,inout AF1 g,inout AF1 b){}\n`;
        const prefix = '#version 300 es\nprecision highp float;\nprecision highp int;\n#define A_GPU 1\n#define A_GLSL 1\n#define A_SKIP_EXT 1\n#define FSR_EASU_F 1\n#define FSR_RCAS_F 1\n';
        const vertex = '#version 300 es\nprecision highp float;\nvoid main(){vec2 p=vec2(float((gl_VertexID<<1)&2),float(gl_VertexID&2));gl_Position=vec4(p*2.0-1.0,0.0,1.0);}';
        const suffixes = {
            easu: '\nout vec4 color;\nvoid main(){uvec4 a,b,c,d;FsrEasuCon(a,b,c,d,8.0,6.0,8.0,6.0,48.0,36.0);vec3 result;FsrEasuF(result,uvec2(uint(gl_FragCoord.x),uint(36.0-gl_FragCoord.y)),a,b,c,d);color=vec4(result,1.0);}',
            rcas: '\nout vec4 color;\nvoid main(){uvec4 c;FsrRcasCon(c,0.2);vec3 result;FsrRcasF(result.r,result.g,result.b,uvec2(uint(gl_FragCoord.x),uint(36.0-gl_FragCoord.y)),c);color=vec4(result,1.0);}',
        };
        // WebGL2가 제공하지 않는 정수 내장 함수와 상수 표기만 호환 처리한다.
        const compatibleCommon = common.replace('return bitfieldExtract(src,ASU1(off),ASU1(bits));', 'AU1 mask=bits>=32u?0xffffffffu:((1u<<bits)-1u);return (src>>off)&mask;').replace('return bitfieldInsert(src,ins,0,ASU1(bits));', 'AU1 mask=bits>=32u?0xffffffffu:((1u<<bits)-1u);return (ins&mask)|(src&(~mask));');
        const compatibleFsr = fsr.replace('con3[2]=con3[3]=0;', 'con3[2]=con3[3]=0u;').replace('con[2]=0;', 'con[2]=0u;').replace('con[3]=0;', 'con[3]=0u;');
        if (compatibleCommon === common || compatibleFsr === fsr) throw new Error('호환 처리 대상을 찾지 못했습니다.');
        // 셰이더 실패는 진단 문자열을 포함해 즉시 보고한다.
        const compile = (type, source) => { const shader = gl.createShader(type); gl.shaderSource(shader, source); gl.compileShader(shader); if (!gl.getShaderParameter(shader, gl.COMPILE_STATUS)) throw new Error(gl.getShaderInfoLog(shader)); return shader; };
        const vs = compile(gl.VERTEX_SHADER, vertex), programs = {};
        // EASU와 RCAS를 각각 링크한다.
        for (const [name, suffix] of Object.entries(suffixes)) {
            const fragment = compile(gl.FRAGMENT_SHADER, prefix + compatibleCommon + '\n' + callbacks + compatibleFsr + suffix);
            const program = gl.createProgram(); gl.attachShader(program, vs); gl.attachShader(program, fragment); gl.linkProgram(program);
            if (!gl.getProgramParameter(program, gl.LINK_STATUS)) throw new Error(gl.getProgramInfoLog(program));
            programs[name] = program; gl.deleteShader(fragment);
        }
        // 입력과 중간 버퍼는 가장자리를 복제하고 색을 보간하지 않는다.
        const texture = (width, height, bytes) => { const result = gl.createTexture(); gl.bindTexture(gl.TEXTURE_2D, result); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.NEAREST); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MAG_FILTER, gl.NEAREST); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, gl.CLAMP_TO_EDGE); gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE); gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA8, width, height, 0, gl.RGBA, gl.UNSIGNED_BYTE, bytes); return result; };
        const middle = texture(48, 36, null), framebuffer = gl.createFramebuffer(); gl.bindFramebuffer(gl.FRAMEBUFFER, framebuffer); gl.framebufferTexture2D(gl.FRAMEBUFFER, gl.COLOR_ATTACHMENT0, gl.TEXTURE_2D, middle, 0);
        if (gl.checkFramebufferStatus(gl.FRAMEBUFFER) !== gl.FRAMEBUFFER_COMPLETE) throw new Error('중간 프레임 버퍼 생성 실패');
        gl.viewport(0, 0, 48, 36); gl.disable(gl.BLEND); gl.disable(gl.DITHER); gl.bindVertexArray(gl.createVertexArray());
        const result = {};
        // C++ 기준 생성기와 같은 네 합성 입력을 위아래 방향까지 재현한다.
        for (const name of ['flat', 'quadrants', 'gradient', 'diagonal']) {
            const bytes = new Uint8Array(8 * 6 * 4);
            // 입력 배열은 WebGL의 아래쪽 행부터 채운다.
            for (let y = 0; y < 6; y++) for (let x = 0; x < 8; x++) {
                let rgb;
                if (name === 'flat') rgb = [127, 31, 191];
                else if (name === 'quadrants') rgb = [x < 4 ? 240 : 10, y < 3 ? 220 : 20, (x < 4) === (y < 3) ? 35 : 230];
                else if (name === 'gradient') rgb = [(x * 31 + y * 11) & 255, (x * 7 + y * 43) & 255, (x * 23 + y * 17) & 255];
                else rgb = x >= y + 1 ? [245, 100, 25] : [15, 180, 210];
                bytes.set([...rgb, 255], ((5 - y) * 8 + x) * 4);
            }
            const input = texture(8, 6, bytes); gl.bindFramebuffer(gl.FRAMEBUFFER, framebuffer); gl.useProgram(programs.easu); gl.bindTexture(gl.TEXTURE_2D, input); gl.drawArrays(gl.TRIANGLES, 0, 3);
            gl.bindFramebuffer(gl.FRAMEBUFFER, null); gl.useProgram(programs.rcas); gl.bindTexture(gl.TEXTURE_2D, middle); gl.drawArrays(gl.TRIANGLES, 0, 3);
            const raw = new Uint8Array(48 * 36 * 4), top = new Uint8Array(raw.length); gl.readPixels(0, 0, 48, 36, gl.RGBA, gl.UNSIGNED_BYTE, raw);
            // 읽은 픽셀을 C++ 기준 파일과 같은 위쪽 행 우선으로 변환한다.
            for (let y = 0; y < 36; y++) top.set(raw.subarray((35 - y) * 48 * 4, (36 - y) * 48 * 4), y * 48 * 4);
            if (gl.getError() !== gl.NO_ERROR) throw new Error('WebGL 픽셀 처리 오류');
            result[name] = Array.from(top); gl.deleteTexture(input);
        }
        return result;
    }, headers);
    // 픽셀별 오차를 저장해 방향이나 색상 문제를 수치로 확인한다.
    for (const [name, values] of Object.entries(images)) {
        const actual = Buffer.from(values), expected = fs.readFileSync(path.join(root, 'tests', 'fixtures', 'fsr-cpp-2111', name + '.rgba'));
        if (actual.length !== expected.length) throw new Error('기준과 출력 픽셀 수가 다릅니다: ' + name);
        let sum = 0, max = 0, different = 0;
        // 각 색상과 알파 바이트의 차이를 빠짐없이 집계한다.
        for (let i = 0; i < actual.length; i++) { const difference = Math.abs(actual[i] - expected[i]); sum += difference; max = Math.max(max, difference); if (difference) different++; }
        fs.writeFileSync(path.join(output, name + '.rgba'), actual);
        report.results[name] = { bytes: actual.length, meanAbsoluteError: sum / actual.length, maxAbsoluteError: max, differentBytes: different };
        // 이 허용치는 좌표·색상 오류를 검출하는 조사 기준이며 모든 GPU의 동일성을 보증하지 않는다.
        if (max > 8 || sum / actual.length > 0.5) process.exitCode = 1;
    }
    if (report.errors.length || report.external.length) process.exitCode = 1;
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; }
finally { if (application) await application.close(); if (browser) await browser.close(); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); console.log(JSON.stringify(report, null, 2)); }
