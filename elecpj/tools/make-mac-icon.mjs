// 맥 배포판의 앱 아이콘 `app/icon.icns` 를 기존 게임 실행 파일 아이콘(`app/favicon.ico` 의 32×32 그림)에서 만든다.
// 사용(저장소 루트에서): `node elecpj/tools/make-mac-icon.mjs` 로 쓰고, `--check` 를 붙이면 쓰지 않고 픽셀만 비교한다(다르면 종료 코드 1).
// 원본 도트가 흐려지지 않게 정수 배로만 키운다. 결과는 Git 에 넣으므로 평소 빌드에서는 실행할 필요가 없다.
// (2027-01-02 E3096, EL-MAC-03: 예전 파일은 PNG 를 icp5 형식에 넣어 macOS 가 깨진 그림으로 표시했다)
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';
import { decodePng, encodePng, readIcon, renderIcon } from '../../webpj/tools/make-pwa-icons.mjs';

// Electron 앱 문서와 아이콘이 있는 폴더이다. (2027-01-02 E3096)
const APP_ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', 'app');

// macOS 가 PNG 를 바르게 읽는 아이콘 형식과 한 변의 픽셀 수이다. icp4·icp5 는 PNG 를 넣으면 깨지므로 쓰지 않는다.
// ic11=16pt 2배, ic12=32pt 2배, ic07=128pt, ic13=128pt 2배, ic08=256pt, ic14=256pt 2배, ic09=512pt 이다. (2027-01-02 E3096)
export const MAC_ICONS = Object.freeze([['ic11', 32], ['ic12', 64], ['ic07', 128], ['ic13', 256], ['ic08', 256], ['ic14', 512], ['ic09', 512]].map(([type, size]) => Object.freeze({ type, size })));

// 형식마다 들어가야 할 그림 목록 [{ type, image }] 이다. 사용: expectedMacIcons(). (2027-01-02 E3096)
export function expectedMacIcons(root = APP_ROOT) {
    const icon = readIcon(fs.readFileSync(path.join(root, 'favicon.ico')));
    return MAC_ICONS.map(({ type, size }) => ({ type, image: renderIcon(icon, { size, scale: size / icon.width, background: null }) }));
}

// 그림 목록을 icns 바이트로 쓴다. 머리와 각 항목의 길이는 자기 머리 8바이트를 포함한다. (2027-01-02 E3096)
export function encodeIcns(icons) {
    const entry = (type, body) => { const head = Buffer.alloc(8); head.write(type, 'latin1'); head.writeUInt32BE(body.length + 8, 4); return Buffer.concat([head, body]); }; // 이름·길이·내용 한 묶음이다.
    return entry('icns', Buffer.concat(icons.map(({ type, image }) => entry(type, encodePng(image)))));
}

// encodeIcns 가 쓴 파일을 다시 [{ type, image }] 로 읽는다. 길이가 맞지 않으면 오류다. (2027-01-02 E3096)
export function decodeIcns(bytes) {
    const data = Buffer.from(bytes), icons = [];
    if (data.toString('latin1', 0, 4) !== 'icns' || data.readUInt32BE(4) !== data.length) throw new Error('icns 파일이 아닙니다.');
    // 항목을 차례로 넘기며 PNG 를 푼다.
    for (let at = 8; at < data.length;) {
        const length = data.readUInt32BE(at + 4); if (length < 8 || at + length > data.length) throw new Error('icns 항목 길이가 올바르지 않습니다.');
        icons.push({ type: data.toString('latin1', at, at + 4), image: decodePng(data.subarray(at + 8, at + length)) }); at += length;
    }
    return icons;
}

// 직접 실행하면 아이콘을 쓰거나(--check 없이) 저장된 아이콘의 픽셀을 검사한다.
if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
    const target = path.join(APP_ROOT, 'icon.icns'), expected = expectedMacIcons();
    if (!process.argv.includes('--check')) { fs.writeFileSync(target, encodeIcns(expected)); console.log(`[맥 아이콘] ${target}`); }
    else {
        const actual = decodeIcns(fs.readFileSync(target)), same = actual.length === expected.length && expected.every(({ type, image }, index) => actual[index].type === type && Buffer.from(actual[index].image.rgba).equals(Buffer.from(image.rgba)));
        console.log(`[맥 아이콘] ${same ? '같음' : '다름'}`); if (!same) process.exitCode = 1;
    }
}
