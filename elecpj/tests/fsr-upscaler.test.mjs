// 독립 FSR 출력 장치의 Canvas 처리와 C++ 기준 픽셀을 검증한다.
/* global document */
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import http from 'node:http';
import { createRequire } from 'node:module';
import { createFsrUpscaler } from '../src/platform/fsr-upscaler.js';

// 장치 부재는 명시적으로 반환하고 잘못된 문서는 거부한다.
test('FSR 장치는 WebGL2 부재를 반환하고 잘못된 문서를 거부한다', () => {
    assert.equal(createFsrUpscaler({ createElement: () => ({ getContext: () => null }) }), null);
    assert.throws(() => createFsrUpscaler(null), TypeError);
});

// 실제 브라우저 Canvas와 WebGL2 두 패스의 픽셀 및 자원 수명을 확인한다.
test('FSR Canvas 출력은 C++ 기준과 가깝고 재사용과 반납이 가능하다', { timeout: 30000 }, async t => {
    const require = createRequire(new URL('../../webpj/package.json', import.meta.url)), { chromium } = require('playwright');
    const sources = new Map(['/fsr-upscaler.js', '/fsr-headers.generated.js', '/upscale-controller.js', '/adaptive-output.js', '/adaptive-upscaler.js'].map(name => [name, fs.readFileSync(new URL('../src/platform' + name, import.meta.url))]));
    const server = http.createServer((request, response) => { const source = sources.get(request.url); if (source) { response.writeHead(200, { 'content-type': 'text/javascript; charset=utf-8' }); response.end(source); } else { response.writeHead(200, { 'content-type': 'text/html; charset=utf-8' }); response.end('<!doctype html><title>FSR 검사</title>'); } });
    await new Promise(resolve => server.listen(0, '127.0.0.1', resolve)); t.after(() => new Promise(resolve => server.close(resolve)));
    const browser = await chromium.launch({ headless: true, args: ['--enable-unsafe-swiftshader'] }); t.after(() => browser.close());
    const page = await browser.newPage(); await page.goto(`http://127.0.0.1:${server.address().port}/`);
    const result = await page.evaluate(async () => {
        const { createFsrUpscaler } = await import('/fsr-upscaler.js'), device = createFsrUpscaler(document);
        if (!device) throw new Error('시험 Chromium의 WebGL2 미지원');
        const source = document.createElement('canvas'); source.width = 8; source.height = 6;
        const context = source.getContext('2d'), image = context.createImageData(8, 6), images = {};
        // 서로 다른 네 합성 입력으로 방향·색·경계와 보간을 구분한다.
        for (const name of ['flat', 'quadrants', 'gradient', 'diagonal']) {
            // 원본 기준 생성기의 위쪽 행 우선 RGB 값을 Canvas에 넣는다.
            for (let y = 0; y < 6; y++) for (let x = 0; x < 8; x++) {
                let rgb;
                if (name === 'flat') rgb = [127, 31, 191];
                else if (name === 'quadrants') rgb = [x < 4 ? 240 : 10, y < 3 ? 220 : 20, (x < 4) === (y < 3) ? 35 : 230];
                else if (name === 'gradient') rgb = [(x * 31 + y * 11) & 255, (x * 7 + y * 43) & 255, (x * 23 + y * 17) & 255];
                else rgb = x >= y + 1 ? [245, 100, 25] : [15, 180, 210];
                image.data.set([...rgb, 255], (y * 8 + x) * 4);
            }
            context.putImageData(image, 0, 0);
            const output = device.render(source, 48, 36), preview = document.createElement('canvas'); preview.width = 48; preview.height = 36;
            const draw = preview.getContext('2d'); draw.drawImage(output, 0, 0); images[name] = Array.from(draw.getImageData(0, 0, 48, 36).data);
        }
        const allowed = device.supportsOutput(48, 36), tooLarge = device.supportsOutput(2147483647, 1);
        const resized = device.render(source, 96, 72), size = [resized.width, resized.height];
        // 제품의 기본 제어기도 같은 FSR 출력을 선택하고 표시한다.
        const { ElectronUpscaleController } = await import('/upscale-controller.js'), controller = new ElectronUpscaleController(document, { read: () => false, write: () => {} });
        const target = document.createElement('canvas'); target.width = 48; target.height = 36; const targetContext = target.getContext('2d');
        const selected = controller.setSelected(true), handled = controller.present(targetContext, source, { canvasWidth: 48, canvasHeight: 36 });
        const controllerImage = Array.from(targetContext.getImageData(0, 0, 48, 36).data); controller.release();
        let invalid = false, disposed = false; try { device.render(source, 3, 3); } catch (error) { invalid = error instanceof RangeError; }
        device.dispose(); device.dispose(); try { device.render(source, 48, 36); } catch (error) { disposed = /반납/u.test(error.message); }
        return { images, allowed, tooLarge, size, invalid, disposed, selected, handled, controllerImage };
    });
    // C++ 기준의 알파를 포함한 모든 바이트 차이를 모아 네 입력의 오차를 함께 보고한다.
    const comparisons = [];
    // 이미지마다 C++ 기준과의 최대·평균 차이를 모은다.
    for (const [name, values] of Object.entries(result.images)) {
        const expected = fs.readFileSync(new URL(`./fixtures/fsr-cpp-2111/${name}.rgba`, import.meta.url));
        assert.equal(values.length, expected.length); let sum = 0, max = 0;
        // 모든 바이트의 차이를 더하고 최댓값을 갱신한다.
        for (let i = 0; i < values.length; i++) { const difference = Math.abs(values[i] - expected[i]); sum += difference; max = Math.max(max, difference); }
        comparisons.push({ name, max, mean: sum / values.length });
    }
    // 독립 소프트웨어 GPU의 단정도 연산 차이와 RGBA8 반올림은 최대 4단계까지 허용한다.
    assert.ok(comparisons.every(row => row.max <= 4 && row.mean <= 0.2), JSON.stringify(comparisons));
    assert.equal(result.allowed, true); assert.equal(result.tooLarge, false); assert.deepEqual(result.size, [96, 72]); assert.equal(result.invalid, true); assert.equal(result.disposed, true);
    assert.equal(result.selected, true); assert.equal(result.handled, true); assert.deepEqual(result.controllerImage, result.images.diagonal);
});

// 8차 안티앨리어싱(E2759): cpppj GpuPresenter의 PSAntiAlias·PSBlit·EASU/RCAS 결과와 같은 입력을 대조한다.
test('안티앨리어싱 출력은 C++ 기준과 가깝고 FSR과 함께 쓸 수 있다', { timeout: 30000 }, async t => {
    const require = createRequire(new URL('../../webpj/package.json', import.meta.url)), { chromium } = require('playwright');
    const sources = new Map(['/fsr-upscaler.js', '/fsr-headers.generated.js'].map(name => [name, fs.readFileSync(new URL('../src/platform' + name, import.meta.url))]));
    const server = http.createServer((request, response) => { const source = sources.get(request.url); if (source) { response.writeHead(200, { 'content-type': 'text/javascript; charset=utf-8' }); response.end(source); } else { response.writeHead(200, { 'content-type': 'text/html; charset=utf-8' }); response.end('<!doctype html><title>AA 검사</title>'); } });
    await new Promise(resolve => server.listen(0, '127.0.0.1', resolve)); t.after(() => new Promise(resolve => server.close(resolve)));
    // Windows는 C++ 기준과 같은 Direct3D 11 경로로 비교한다. SwiftShader는 AA 경계의 부동소수 판정이 달라 다른 OS에서만 쓴다.
    const exact = process.platform === 'win32';
    // 맥은 게임이 실제로 쓰는 Metal로 비교한다. ARM64의 SwiftShader는 경사 그림의 평균 차이가 0.448로 허용값 0.4를 넘지만 Metal은 0.245다. (2027-01-02 E3096, EL-MAC-02)
    const device = exact ? '--use-angle=d3d11' : process.platform === 'darwin' ? '--use-angle=metal' : '--enable-unsafe-swiftshader';
    const browser = await chromium.launch({ headless: true, args: [device] }); t.after(() => browser.close());
    const page = await browser.newPage(); await page.goto(`http://127.0.0.1:${server.address().port}/`);
    const result = await page.evaluate(async () => {
        const { createFsrUpscaler } = await import('/fsr-upscaler.js'), device = createFsrUpscaler(document);
        if (!device) throw new Error('시험 Chromium의 WebGL2 미지원');
        const source = document.createElement('canvas'); source.width = 8; source.height = 6;
        const context = source.getContext('2d'), image = context.createImageData(8, 6), images = {};
        // 결과 Canvas를 2D로 복사해 읽는다.
        const read = output => { const preview = document.createElement('canvas'); preview.width = output.width; preview.height = output.height; const draw = preview.getContext('2d'); draw.drawImage(output, 0, 0); return Array.from(draw.getImageData(0, 0, output.width, output.height).data); };
        // FSR 기준과 같은 네 합성 입력을 쓴다.
        for (const name of ['flat', 'quadrants', 'gradient', 'diagonal']) {
            // 위쪽 행 우선 RGB 값을 Canvas에 넣는다.
            for (let y = 0; y < 6; y++) for (let x = 0; x < 8; x++) {
                let rgb;
                if (name === 'flat') rgb = [127, 31, 191];
                else if (name === 'quadrants') rgb = [x < 4 ? 240 : 10, y < 3 ? 220 : 20, (x < 4) === (y < 3) ? 35 : 230];
                else if (name === 'gradient') rgb = [(x * 31 + y * 11) & 255, (x * 7 + y * 43) & 255, (x * 23 + y * 17) & 255];
                else rgb = x >= y + 1 ? [245, 100, 25] : [15, 180, 210];
                image.data.set([...rgb, 255], (y * 8 + x) * 4);
            }
            context.putImageData(image, 0, 0);
            images[`${name}-aa`] = read(device.render(source, 48, 36, { fsr: false, antiAliasing: true }));
            images[`${name}-aa1x`] = read(device.render(source, 8, 6, { fsr: false, antiAliasing: true }));
            images[`${name}-fsr-aa`] = read(device.render(source, 48, 36, { fsr: true, antiAliasing: true }));
        }
        // 안티앨리어싱만 쓰면 원본보다 작은 출력도 그릴 수 있고 FSR은 거부한다.
        const small = device.render(source, 4, 3, { fsr: false, antiAliasing: true }), smallSize = [small.width, small.height];
        let rejected = false, empty = false; try { device.render(source, 4, 3, { fsr: true, antiAliasing: true }); } catch (error) { rejected = error instanceof RangeError; }
        try { device.render(source, 48, 36, { fsr: false, antiAliasing: false }); } catch (error) { empty = error instanceof RangeError; }
        const again = read(device.render(source, 48, 36));
        device.dispose(); return { images, smallSize, rejected, empty, again };
    });
    // 세 모드의 모든 바이트 차이를 모아 함께 보고한다. SwiftShader에서는 AA 뒤 EASU가 증폭하는 결합 결과를 비교하지 않는다.
    const comparisons = [];
    // 비교 대상 이미지마다 C++ 안티앨리어싱 기준과의 차이를 모은다.
    for (const [name, values] of Object.entries(result.images).filter(([name]) => exact || !name.endsWith('-fsr-aa'))) {
        const expected = fs.readFileSync(new URL(`./fixtures/aa-cpp-2759/${name}.rgba`, import.meta.url));
        assert.equal(values.length, expected.length, name); let sum = 0, max = 0;
        // 모든 바이트의 차이를 더하고 최댓값을 갱신한다.
        for (let i = 0; i < values.length; i++) { const difference = Math.abs(values[i] - expected[i]); sum += difference; max = Math.max(max, difference); }
        comparisons.push({ name, max, mean: sum / values.length });
    }
    assert.ok(comparisons.every(row => exact ? row.max <= 1 && row.mean <= 0.05 : row.max <= 4 && row.mean <= 0.4), JSON.stringify(comparisons));
    t.diagnostic(JSON.stringify(comparisons.filter(row => row.max > 0)));
    assert.deepEqual(result.smallSize, [4, 3]); assert.equal(result.rejected, true); assert.equal(result.empty, true);
    // 안티앨리어싱을 끈 뒤에도 같은 장치가 기존 FSR 결과를 낸다.
    const fsr = fs.readFileSync(new URL('./fixtures/fsr-cpp-2111/diagonal.rgba', import.meta.url));
    assert.ok(result.again.every((value, i) => Math.abs(value - fsr[i]) <= 4));
});
