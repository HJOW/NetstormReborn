// 웹 앱(PWA) 설치에 쓰는 PNG 아이콘을 기존 게임 실행 파일 아이콘(`www/favicon.ico` 의 32×32 그림)에서 만든다.
// 사용(webpj 폴더에서): `node tools/make-pwa-icons.mjs` 로 `www/icons/*.png` 를 쓰고, `--check` 를 붙이면 쓰지 않고 픽셀만 비교한다(다르면 종료 코드 1).
// 원본 도트가 흐려지지 않게 정수 배로만 키우고 남는 자리는 비운다. 결과 PNG 는 Git 에 넣으므로 평소 빌드에서는 실행할 필요가 없다.
// (2026-12-31 WB04-E3081: PWA 설정 요청으로 추가)
import fs from 'node:fs';
import path from 'node:path';
import zlib from 'node:zlib';
import { fileURLToPath, pathToFileURL } from 'node:url';

// 웹 공개 루트의 절대 경로이다. (2026-12-31 WB04-E3081)
const WWW_ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', 'www');

// 만들 아이콘 목록이다. size 는 PNG 한 변, scale 은 32픽셀 원본의 정수 배율, background 는 바탕색(null 이면 투명)이다.
// maskable 은 기기가 원이나 둥근 사각형으로 잘라 쓰므로 원본 전체가 안전 영역(지름 80%의 원) 안에 들어가는 9배로 그린다. (2026-12-31 WB04-E3081)
export const PWA_ICONS = Object.freeze([
    { file: 'icons/netstorm-192.png', size: 192, scale: 6, background: null },
    { file: 'icons/netstorm-512.png', size: 512, scale: 16, background: null },
    { file: 'icons/netstorm-maskable-512.png', size: 512, scale: 9, background: [0, 0, 0] },
    { file: 'icons/netstorm-apple-180.png', size: 180, scale: 5, background: [0, 0, 0] },
]);

// ICO 에서 지정한 크기의 4비트 팔레트 그림을 RGBA 로 읽는다. 원본 아이콘 형식만 받으며 다른 형식은 오류다. (2026-12-31 WB04-E3081)
export function readIcon(bytes, size = 32) {
    const data = Buffer.from(bytes), count = data.readUInt16LE(4);
    // 목록에서 크기가 맞는 그림을 찾는다.
    for (let index = 0; index < count; index += 1) {
        const entry = 6 + index * 16;
        if (data[entry] !== size) continue;
        const at = data.readUInt32LE(entry + 12), header = data.readUInt32LE(at), bits = data.readUInt16LE(at + 14);
        if (bits !== 4 || data.readUInt32LE(at + 16) !== 0) throw new Error(`지원하지 않는 아이콘 형식: ${bits}비트`);
        const palette = at + header, colors = palette + 16 * 4, stride = Math.ceil(size * 4 / 32) * 4, mask = colors + stride * size, maskStride = Math.ceil(size / 32) * 4;
        const rgba = new Uint8Array(size * size * 4);
        // ICO 는 아래 행부터 저장하므로 뒤집어 읽는다.
        for (let y = 0; y < size; y += 1) {
            const row = size - 1 - y;
            // 한 행의 픽셀마다 팔레트 색과 투명 비트를 옮긴다.
            for (let x = 0; x < size; x += 1) {
                const pair = data[colors + row * stride + (x >> 1)], color = palette + (x & 1 ? pair & 15 : pair >> 4) * 4, clear = data[mask + row * maskStride + (x >> 3)] >> (7 - (x & 7)) & 1;
                rgba.set([data[color + 2], data[color + 1], data[color], clear ? 0 : 255], (y * size + x) * 4);
            }
        }
        return { width: size, height: size, rgba };
    }
    throw new Error(`아이콘에 ${size}×${size} 그림이 없습니다.`);
}

// 원본 그림을 정수 배로 키워 가운데에 놓은 정사각형 RGBA 그림을 만든다. (2026-12-31 WB04-E3081)
export function renderIcon(icon, { size, scale, background }) {
    const rgba = new Uint8Array(size * size * 4), left = (size - icon.width * scale) >> 1;
    if (left < 0) throw new Error('아이콘이 그림보다 큽니다.');
    // 결과의 픽셀마다 원본 위치를 찾아 색을 정한다. 원본 밖이나 투명한 자리는 바탕색(없으면 투명)이다.
    for (let at = 0; at < size * size; at += 1) {
        const x = Math.floor((at % size - left) / scale), y = Math.floor((Math.floor(at / size) - left) / scale), source = (y * icon.width + x) * 4;
        const inside = x >= 0 && y >= 0 && x < icon.width && y < icon.height && icon.rgba[source + 3] !== 0;
        if (inside) rgba.set(icon.rgba.subarray(source, source + 4), at * 4);
        else if (background) rgba.set([...background, 255], at * 4);
    }
    return { width: size, height: size, rgba };
}

// PNG 조각 하나(길이·이름·내용·CRC)를 만든다. (2026-12-31 WB04-E3081)
function chunk(name, body) {
    const typed = Buffer.concat([Buffer.from(name, 'latin1'), body]), length = Buffer.alloc(4), crc = Buffer.alloc(4);
    length.writeUInt32BE(body.length); crc.writeUInt32BE(zlib.crc32(typed));
    return Buffer.concat([length, typed, crc]);
}

// RGBA 그림을 8비트 RGBA PNG 바이트로 쓴다. 행 필터는 쓰지 않는다. (2026-12-31 WB04-E3081)
export function encodePng({ width, height, rgba }) {
    const header = Buffer.alloc(13); header.writeUInt32BE(width, 0); header.writeUInt32BE(height, 4); header.set([8, 6, 0, 0, 0], 8);
    const rows = Buffer.alloc((width * 4 + 1) * height);
    // 행마다 필터 번호 0 뒤에 픽셀을 붙인다.
    for (let y = 0; y < height; y += 1) rows.set(rgba.subarray(y * width * 4, (y + 1) * width * 4), y * (width * 4 + 1) + 1);
    return Buffer.concat([Buffer.from([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a]), chunk('IHDR', header), chunk('IDAT', zlib.deflateSync(rows, { level: 9 })), chunk('IEND', Buffer.alloc(0))]);
}

// 위 encodePng 가 쓴 PNG 를 다시 RGBA 로 읽는다. 압축 바이트는 Node 판마다 다를 수 있어 검사는 픽셀로 비교한다. (2026-12-31 WB04-E3081)
export function decodePng(bytes) {
    const data = Buffer.from(bytes), width = data.readUInt32BE(16), height = data.readUInt32BE(20), parts = [];
    if (data[24] !== 8 || data[25] !== 6) throw new Error('8비트 RGBA PNG 가 아닙니다.');
    // 조각을 차례로 넘기며 그림 자료만 모은다.
    for (let at = 8; at < data.length;) { const length = data.readUInt32BE(at); if (data.toString('latin1', at + 4, at + 8) === 'IDAT') parts.push(data.subarray(at + 8, at + 8 + length)); at += length + 12; }
    const rows = zlib.inflateSync(Buffer.concat(parts)), rgba = new Uint8Array(width * height * 4);
    // 필터를 쓰지 않은 행만 받아 픽셀을 옮긴다.
    for (let y = 0; y < height; y += 1) { const start = y * (width * 4 + 1); if (rows[start] !== 0) throw new Error('필터를 쓴 PNG 입니다.'); rgba.set(rows.subarray(start + 1, start + 1 + width * 4), y * width * 4); }
    return { width, height, rgba };
}

// 원본 아이콘에서 만들어야 할 그림 목록 [{ file, image }] 이다. (2026-12-31 WB04-E3081)
export function expectedIcons(root = WWW_ROOT) {
    const icon = readIcon(fs.readFileSync(path.join(root, 'favicon.ico')));
    return PWA_ICONS.map((plan) => ({ file: plan.file, image: renderIcon(icon, plan) }));
}

// 직접 실행하면 아이콘을 쓰거나(--check 없이) 저장된 아이콘을 검사한다.
if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
    const check = process.argv.includes('--check');
    // 아이콘마다 쓰거나 픽셀을 비교한다.
    for (const { file, image } of expectedIcons()) {
        const target = path.join(WWW_ROOT, file);
        if (!check) { fs.mkdirSync(path.dirname(target), { recursive: true }); fs.writeFileSync(target, encodePng(image)); console.log(`[PWA 아이콘] ${file}`); continue; }
        const same = fs.existsSync(target) && Buffer.from(decodePng(fs.readFileSync(target)).rgba).equals(Buffer.from(image.rgba));
        console.log(`[PWA 아이콘] ${file}: ${same ? '같음' : '다름'}`); if (!same) process.exitCode = 1;
    }
}
