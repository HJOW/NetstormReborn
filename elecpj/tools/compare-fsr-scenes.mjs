// 저장한 게임 장면 PNG를 FSR 확대해 cpppj 출력기(fsr-image-oracle)와 RGB 오차를 비교한다(8차 EL-6-01·02, 2026-12-17 E2760).
// 사용: node elecpj/tools/compare-fsr-scenes.mjs <oracle.exe> <새 결과 폴더> <PNG...>
// Chromium ANGLE의 Direct3D 11(실제 GPU)과 SwiftShader 두 백엔드를 같은 기준으로 대조한다. 창은 띄우지 않는다.
/* global document, window, Image */
import fs from 'node:fs';
import path from 'node:path';
import http from 'node:http';
import { createRequire } from 'node:module';
import { execFileSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

// 검사 대상 모듈과 결과는 명시 경로만 쓰며 기존 결과를 덮어쓰지 않는다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const { chromium } = createRequire(path.join(root, '../webpj/package.json'))('playwright');
const [oracle, output, ...images] = process.argv.slice(2);
if (!oracle || !output || !images.length) throw new Error('oracle 경로, 새 결과 폴더, PNG 목록이 필요합니다.');
if (fs.existsSync(output)) throw new Error('새 결과 폴더가 필요합니다.'); fs.mkdirSync(output, { recursive: true });
const modules = new Map(['/fsr-upscaler.js', '/fsr-headers.generated.js'].map(name => [name, fs.readFileSync(path.join(root, 'src/platform', name))]));
images.forEach((file, index) => modules.set(`/scene-${index}.png`, fs.readFileSync(file)));
const server = http.createServer((request, response) => {
    const data = modules.get(request.url);
    if (data) { response.writeHead(200, { 'content-type': request.url.endsWith('png') ? 'image/png' : 'text/javascript' }); response.end(data); }
    else { response.writeHead(200, { 'content-type': 'text/html' }); response.end('<!doctype html>'); }
});
await new Promise(resolve => server.listen(0, '127.0.0.1', resolve));
// 페이지의 Canvas 픽셀을 base64로 옮긴다. mode가 없으면 원본 장면 자체를 읽는다.
async function render(page, index, width, height, upscale) {
    return Buffer.from(await page.evaluate(async ([index, width, height, upscale]) => {
        const image = new Image(); image.src = `/scene-${index}.png`; await image.decode();
        const source = document.createElement('canvas'); source.width = image.width; source.height = image.height; source.getContext('2d').drawImage(image, 0, 0);
        let result = source;
        if (upscale) { const { createFsrUpscaler } = await import('/fsr-upscaler.js'); window.device ??= createFsrUpscaler(document); result = window.device.render(source, width, height); }
        const copy = document.createElement('canvas'); copy.width = result.width; copy.height = result.height; const draw = copy.getContext('2d'); draw.drawImage(result, 0, 0);
        const bytes = draw.getImageData(0, 0, copy.width, copy.height).data; let text = '';
        for (let at = 0; at < bytes.length; at += 32768) text += String.fromCharCode.apply(null, bytes.subarray(at, at + 32768));
        return btoa(text);
    }, [index, width, height, upscale]), 'base64');
}
// 알파를 뺀 RGB 오차 통계다.
function compare(actual, expected) {
    let max = 0, sum = 0, over7 = 0, over16 = 0;
    for (let at = 0; at < actual.length; at++) {
        if ((at & 3) === 3) continue;
        const difference = Math.abs(actual[at] - expected[at]); if (difference > max) max = difference; sum += difference; if (difference > 7) over7++; if (difference > 16) over16++;
    }
    return { max, mean: sum / (actual.length * 0.75), over7, over16 };
}
const report = { images: images.map(file => path.basename(file)), rows: [] };
const backends = [['d3d11', ['--use-angle=d3d11']], ['swiftshader', ['--enable-unsafe-swiftshader']]];
try {
    // 장면 크기는 PNG 헤더의 IHDR에서 읽고 화면비를 유지한 1080·1440·2160 높이로 확대한다.
    for (const [backend, args] of backends) {
        const browser = await chromium.launch({ headless: true, args });
        try {
            const page = await browser.newPage(); await page.goto(`http://127.0.0.1:${server.address().port}/`);
            for (let index = 0; index < images.length; index++) {
                const header = fs.readFileSync(images[index]), sourceWidth = header.readUInt32BE(16), sourceHeight = header.readUInt32BE(20);
                const raw = path.join(output, `scene-${index}.rgba`); if (!fs.existsSync(raw)) fs.writeFileSync(raw, await render(page, index, 0, 0, false));
                for (const height of [1080, 1440, 2160]) {
                    const width = Math.round(sourceWidth * height / sourceHeight), expectedFile = path.join(output, `scene-${index}-${height}.cpp.rgba`);
                    if (!fs.existsSync(expectedFile)) execFileSync(oracle, [raw, String(sourceWidth), String(sourceHeight), String(width), String(height), expectedFile, 'fsr']);
                    const row = { image: path.basename(images[index]), source: [sourceWidth, sourceHeight], output: [width, height], backend, ...compare(await render(page, index, width, height, true), fs.readFileSync(expectedFile)) };
                    report.rows.push(row); console.log(JSON.stringify(row));
                }
            }
        } finally { await browser.close(); }
    }
} finally {
    server.close(); fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8');
}
