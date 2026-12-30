// 저장소의 AMD FSR 1.0 헤더를 WebGL2에서 컴파일할 수 있는지 독립적으로 조사한다.
// 사용: node elecpj/tools/probe-fsr-glsl.mjs <새 결과 폴더> [chromium|electron]. Electron은 실제 창 실행 확인/예외를 적용한다.
/* global document */
import crypto from 'node:crypto';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 원본 MIT 헤더는 읽기만 하며 결과와 진단은 새 폴더에 둔다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, '../webpj/package.json'));
const { chromium, _electron: electron } = require('playwright'), output = path.resolve(process.argv[2] || path.join(root, 'out', 'fsr-glsl-' + Date.now())), mode = process.argv[3] || 'chromium';
if (!['chromium', 'electron'].includes(mode)) throw new Error('지원하지 않는 FSR 검사 환경입니다.');
if (fs.existsSync(output)) throw new Error('새 FSR 조사 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
// AMD FSR 1.0 헤더 두 파일의 내용을 읽는다.
const files = ['ffx_a.h', 'ffx_fsr1.h'], headers = files.map(name => fs.readFileSync(path.join(root, '..', 'cpppj', 'third_party', 'fsr1', name), 'utf8'));
// 헤더 해시와 컴파일 결과를 담는 보고서와 브라우저·앱 참조다.
const report = { output, mode, errors: [], external: [], sources: files.map((name, index) => ({ name, sha256: crypto.createHash('sha256').update(headers[index]).digest('hex') })), result: null }; let browser, application;
try {
    // Electron 창 또는 브라우저 가운데 픽셀 비교에 쓸 페이지이다.
    let page;
    if (mode === 'electron') {
        // Electron 모드에서 실행 파일과 옵션 저장소, 격리된 사용자 폴더를 준비한다.
        const electronRequire = createRequire(path.join(root, 'package.json')), executablePath = electronRequire('electron'), { OptionsFileStore } = electronRequire('./main/options-file-store.js'), user = path.join(output, 'UserData');
        new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, autoDemo: 0, sound: 0, music: 0 } }));
        application = await electron.launch({ executablePath, args: [root], env: { ...process.env, NETSTORM_USER_DATA: user }, timeout: 60000 }); page = await application.firstWindow();
        page.on('pageerror', error => report.errors.push(error.stack ?? error.message)); page.on('request', request => { if (/^https?:/iu.test(request.url())) report.external.push(request.url()); }); await enterMainMenu(page);
    } else { browser = await chromium.launch({ headless: true, args: ['--enable-unsafe-swiftshader'] }); page = await browser.newPage(); await page.setContent('<!doctype html><title>FSR GLSL 검사</title>'); }
    report.result = await page.evaluate(([common, fsr]) => {
        const gl = document.createElement('canvas').getContext('webgl2'); if (!gl) throw new Error('시험 Chromium의 WebGL2 미지원');
        // WebGL2의 texelFetch 네 번으로 gather 순서와 가장자리 clamp를 제공한다.
        // 색상 채널을 정적으로 지정해 드라이버의 동적 벡터 색인 에뮬레이션을 피한다.
        const gather = (name, channel) => `AF4 ${name}(AF2 p){ivec2 size=textureSize(image,0);ivec2 q=ivec2(floor(p*vec2(size)-0.5));ivec2 hi=size-1;return vec4(texelFetch(image,clamp(q+ivec2(0,1),ivec2(0),hi),0).${channel},texelFetch(image,clamp(q+ivec2(1,1),ivec2(0),hi),0).${channel},texelFetch(image,clamp(q+ivec2(1,0),ivec2(0),hi),0).${channel},texelFetch(image,clamp(q,ivec2(0),hi),0).${channel});}\n`;
        const callbacks = `uniform sampler2D image;\n${gather('FsrEasuRF', 'r')}${gather('FsrEasuGF', 'g')}${gather('FsrEasuBF', 'b')}AF4 FsrRcasLoadF(ASU2 p){ivec2 s=textureSize(image,0);return texelFetch(image,clamp(p,ivec2(0),s-1),0);}\nvoid FsrRcasInputF(inout AF1 r,inout AF1 g,inout AF1 b){}\n`;
        const prefix = '#version 300 es\nprecision highp float;\nprecision highp int;\n#define A_GPU 1\n#define A_GLSL 1\n#define A_SKIP_EXT 1\n#define FSR_EASU_F 1\n#define FSR_RCAS_F 1\n';
        const vertex = '#version 300 es\nprecision highp float;\nvoid main(){vec2 p=vec2(float((gl_VertexID<<1)&2),float(gl_VertexID&2));gl_Position=vec4(p*2.0-1.0,0.0,1.0);}';
        const suffixes = {
            easu: '\nout vec4 color;\nuniform vec2 sourceSize;\nuniform vec2 outputSize;\nvoid main(){uvec4 a,b,c,d;FsrEasuCon(a,b,c,d,sourceSize.x,sourceSize.y,sourceSize.x,sourceSize.y,outputSize.x,outputSize.y);vec3 result;FsrEasuF(result,uvec2(gl_FragCoord.xy),a,b,c,d);color=vec4(result,1.0);}',
            rcas: '\nout vec4 color;\nvoid main(){uvec4 c;FsrRcasCon(c,0.2);vec3 result;FsrRcasF(result.r,result.g,result.b,uvec2(gl_FragCoord.xy),c);color=vec4(result,1.0);}',
        };
        // 각 셰이더와 프로그램의 컴파일·링크 로그를 그대로 남긴다.
        const compile = (type, text) => { const shader = gl.createShader(type); gl.shaderSource(shader, text); gl.compileShader(shader); return { shader, ok: gl.getShaderParameter(shader, gl.COMPILE_STATUS), log: gl.getShaderInfoLog(shader) || '' }; };
        // ES 3.00에 없는 비트 내장 함수와 uint 상수만 원본을 건드리지 않고 대체한다.
        const compatibleCommon = common.replace('return bitfieldExtract(src,ASU1(off),ASU1(bits));', 'AU1 mask=bits>=32u?0xffffffffu:((1u<<bits)-1u);return (src>>off)&mask;').replace('return bitfieldInsert(src,ins,0,ASU1(bits));', 'AU1 mask=bits>=32u?0xffffffffu:((1u<<bits)-1u);return (ins&mask)|(src&(~mask));');
        const compatibleFsr = fsr.replace('con3[2]=con3[3]=0;', 'con3[2]=con3[3]=0u;').replace('con[2]=0;', 'con[2]=0u;').replace('con[3]=0;', 'con[3]=0u;');
        if (compatibleCommon === common || compatibleFsr === fsr) throw new Error('FSR WebGL2 호환 대상이 원본에서 발견되지 않았습니다.');
        const vs = compile(gl.VERTEX_SHADER, vertex), results = {};
        // 원본과 호환 처리본의 두 패스를 각각 컴파일하고 링크한다.
        for (const [variant, [commonSource, fsrSource]] of Object.entries({ raw: [common, fsr], webgl2: [compatibleCommon, compatibleFsr] })) for (const [name, suffix] of Object.entries(suffixes)) {
            const fragment = compile(gl.FRAGMENT_SHADER, prefix + commonSource + '\n' + callbacks + fsrSource + suffix); let linked = false, linkLog = '';
            if (vs.ok && fragment.ok) { const program = gl.createProgram(); gl.attachShader(program, vs.shader); gl.attachShader(program, fragment.shader); gl.linkProgram(program); linked = gl.getProgramParameter(program, gl.LINK_STATUS); linkLog = gl.getProgramInfoLog(program) || ''; gl.deleteProgram(program); }
            results[`${variant}_${name}`] = { compiled: fragment.ok, compileLog: fragment.log, linked, linkLog }; gl.deleteShader(fragment.shader);
        }
        gl.deleteShader(vs.shader); return { vertex: { compiled: vs.ok, log: vs.log }, results };
    }, headers);
    if (!report.result.vertex.compiled || report.errors.length || report.external.length || ['webgl2_easu', 'webgl2_rcas'].some(name => !report.result.results[name].compiled || !report.result.results[name].linked)) process.exitCode = 1;
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; }
finally { if (application) await application.close(); if (browser) await browser.close(); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); console.log(JSON.stringify(report, null, 2)); }
