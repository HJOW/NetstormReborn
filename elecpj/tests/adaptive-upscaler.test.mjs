// Electron 전용 WebGL 확대 장치의 지원 감지와 실제 고정 화면 출력을 검증한다.
/* global document */
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import http from 'node:http';
import { createRequire } from 'node:module';
import { createAdaptiveUpscaler } from '../src/platform/adaptive-upscaler.js';

// WebGL2 부재는 실패가 아닌 명시적 미지원이며 문서 계약 오류는 숨기지 않는다.
test('업스케일 장치는 WebGL2 부재를 명시하고 잘못된 문서를 거부한다', () => {
    assert.equal(createAdaptiveUpscaler({ createElement: () => ({ getContext: () => null }) }), null);
    assert.throws(() => createAdaptiveUpscaler(null), TypeError);
});

// 실제 WebGL2 셰이더를 로컬 정적 모듈로 열고 고정된 원본 색·방향·재사용·반납을 확인한다.
test('실제 WebGL2 확대와 선명화는 색·방향·크기 변경을 보존한다', { timeout: 30000 }, async t => {
    const require = createRequire(new URL('../../webpj/package.json', import.meta.url)), { chromium } = require('playwright');
    const source = fs.readFileSync(new URL('../src/platform/adaptive-upscaler.js', import.meta.url)), outputSource = fs.readFileSync(new URL('../src/platform/adaptive-output.js', import.meta.url));
    const server = http.createServer((request, response) => { if (['/device.js', '/adaptive-upscaler.js', '/adaptive-output.js'].includes(request.url)) { response.writeHead(200, { 'content-type': 'text/javascript; charset=utf-8' }); response.end(request.url === '/adaptive-output.js' ? outputSource : source); } else { response.writeHead(200, { 'content-type': 'text/html; charset=utf-8' }); response.end('<!doctype html><title>업스케일 시험</title>'); } });
    await new Promise(resolve => server.listen(0, '127.0.0.1', resolve)); t.after(() => new Promise(resolve => server.close(resolve)));
    const browser = await chromium.launch({ headless: true, args: ['--enable-unsafe-swiftshader'] }); t.after(() => browser.close());
    const page = await browser.newPage(); await page.goto(`http://127.0.0.1:${server.address().port}/`);
    const result = await page.evaluate(async () => {
        const { createAdaptiveUpscaler } = await import('/device.js'), { ElectronAdaptiveOutput } = await import('/adaptive-output.js'), device = createAdaptiveUpscaler(document);
        if (!device) throw new Error('시험 Chromium의 WebGL2 미지원');
        const allowedSize = device.supportsOutput(12, 12), oversized = device.supportsOutput(2147483647, 1), invalidSize = device.supportsOutput(0, 1);
        const source = document.createElement('canvas'); source.width = 4; source.height = 4; const ctx = source.getContext('2d');
        // 서로 다른 네 모서리는 뒤집힘·색 순서·알파 오류를 구분한다.
        for (const [color, x, y] of [['#ff0000', 0, 0], ['#00ff00', 2, 0], ['#0000ff', 0, 2], ['#ffffff', 2, 2]]) { ctx.fillStyle = color; ctx.fillRect(x, y, 2, 2); }
        const output = device.render(source, 12, 12), preview = document.createElement('canvas'); preview.width = 12; preview.height = 12; const draw = preview.getContext('2d'); draw.drawImage(output, 0, 0);
        const at = (x, y) => Array.from(draw.getImageData(x, y, 1, 1).data);
        const first = { topLeft: at(1, 1), topRight: at(10, 1), bottomLeft: at(1, 10), bottomRight: at(10, 10), center: at(5, 5) };
        // 실제 출력 관문은 꺼진 화면을 건드리지 않고 켜면 같은 GPU 결과를 그린다.
        const target = document.createElement('canvas'); target.width = 12; target.height = 12; const targetContext = target.getContext('2d'); targetContext.fillStyle = '#123456'; targetContext.fillRect(0, 0, 12, 12); let enabled = false;
        const adapter = new ElectronAdaptiveOutput(document, { enabled: () => enabled }), layout = { canvasWidth: 12, canvasHeight: 12 };
        const disabled = adapter.present(targetContext, source, layout), untouched = Array.from(targetContext.getImageData(1, 1, 1, 1).data), initialState = adapter.state, probed = adapter.probe(); enabled = true; const handled = adapter.present(targetContext, source, layout), enabledPixel = Array.from(targetContext.getImageData(1, 1, 1, 1).data), adapterState = adapter.state; adapter.release();
        // 같은 입력 객체의 내용과 출력 크기를 바꿔 낡은 GPU 텍스처 재사용 오류를 찾는다.
        ctx.fillStyle = '#4070c0'; ctx.fillRect(0, 0, 4, 4); const resized = device.render(source, 300, 150); preview.width = 300; preview.height = 150; draw.drawImage(resized, 0, 0); const solid = Array.from(draw.getImageData(150, 75, 1, 1).data);
        let invalid = false, disposed = false; try { device.render(source, 3, 3); } catch (error) { invalid = error instanceof RangeError; }
        device.dispose(); device.dispose(); try { device.render(source, 12, 12); } catch (error) { disposed = /반납/u.test(error.message); }
        return { first, solid, invalid, disposed, disabled, untouched, initialState, probed, handled, enabledPixel, adapterState, allowedSize, oversized, invalidSize };
    });
    assert.deepEqual(result.first.topLeft, [255, 0, 0, 255]); assert.deepEqual(result.first.topRight, [0, 255, 0, 255]);
    assert.deepEqual(result.first.bottomLeft, [0, 0, 255, 255]); assert.deepEqual(result.first.bottomRight, [255, 255, 255, 255]);
    assert.ok(result.first.center.slice(0, 3).some(value => value > 0 && value < 255), '경계 보간 결과');
    assert.deepEqual(result.solid, [64, 112, 192, 255]); assert.equal(result.invalid, true); assert.equal(result.disposed, true);
    assert.equal(result.allowedSize, true); assert.equal(result.oversized, false); assert.equal(result.invalidSize, false);
    assert.equal(result.disabled, false); assert.deepEqual(result.untouched, [18, 52, 86, 255]); assert.equal(result.initialState, 'unprobed'); assert.equal(result.probed, true); assert.equal(result.handled, true); assert.deepEqual(result.enabledPixel, [255, 0, 0, 255]); assert.equal(result.adapterState, 'supported');
});
