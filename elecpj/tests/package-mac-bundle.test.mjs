// 맥 배포 번들 검증(버전 표기·원본 아이콘·arm64 실행 파일)이 잘못된 번들을 거부하는지 합성 파일로 확인한다.
// 2026-12-14 EL-11d1: 맥 배포 스크립트와 함께 추가.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { packageLayout, verifyMacBundle } from '../tools/package.mjs';
import { decodeIcns, expectedMacIcons } from '../tools/make-mac-icon.mjs'; // 저장된 맥 아이콘을 원본 그림과 비교한다. (2027-01-02 E3096)

// 실제 번들과 같은 상대 배치의 Info.plist·아이콘·Mach-O 머리만 만든다. 값을 바꿔 결함 번들을 흉내 낸다.
function fakeBundle(t, { version = '11.01', icon = fs.readFileSync(new URL('../app/icon.icns', import.meta.url)), cpu = 0x0100000c } = {}) {
    const directory = fs.mkdtempSync(path.join(os.tmpdir(), 'netstorm-mac-bundle-'));
    t.after(() => fs.rmSync(directory, { recursive: true, force: true }));
    const layout = packageLayout(directory, 'darwin'), header = Buffer.alloc(8);
    header.writeUInt32LE(0xfeedfacf, 0); header.writeUInt32LE(cpu, 4);
    fs.mkdirSync(layout.resources, { recursive: true });
    fs.mkdirSync(path.dirname(layout.executable), { recursive: true });
    fs.writeFileSync(layout.executable, header);
    fs.writeFileSync(path.join(layout.resources, 'electron.icns'), icon);
    fs.writeFileSync(path.join(path.dirname(layout.resources), 'Info.plist'), `<plist><dict>\n\t<key>CFBundleIconFile</key>\n\t<string>electron.icns</string>\n\t<key>CFBundleShortVersionString</key>\n\t<string>${version}</string>\n</dict></plist>\n`);
    return layout;
}

// 정상 번들은 통과하고 버전·아이콘·아키텍처가 하나라도 다르면 배포 성공으로 세지 않는다.
test('맥 번들은 11.01·원본 아이콘·arm64일 때만 통과한다', (t) => {
    assert.doesNotThrow(() => verifyMacBundle(fakeBundle(t), 'arm64'));
    assert.throws(() => verifyMacBundle(fakeBundle(t, { version: '11.1.0' }), 'arm64'), /버전/u);
    assert.throws(() => verifyMacBundle(fakeBundle(t, { icon: Buffer.from('icns') }), 'arm64'), /아이콘/u);
    assert.throws(() => verifyMacBundle(fakeBundle(t, { cpu: 0x01000007 }), 'arm64'), /아키텍처/u);
});

// PNG를 icp4·icp5에 넣으면 macOS가 깨진 그림을 보여 준다. 파일 바이트가 저장소와 같은지만 봐서는 알 수 없었다. (2027-01-02 E3096, EL-MAC-03)
test('맥 아이콘은 macOS가 바르게 읽는 형식만 쓰고 모든 크기가 원본 실행 파일 아이콘의 정수배다', () => {
    const actual = decodeIcns(fs.readFileSync(new URL('../app/icon.icns', import.meta.url))), expected = expectedMacIcons();
    assert.deepEqual(actual.map((icon) => icon.type), expected.map((icon) => icon.type)); assert.ok(!actual.some((icon) => /^icp/u.test(icon.type)));
    // 크기마다 모든 픽셀을 원본에서 만든 그림과 비교한다.
    for (const [index, { type, image }] of expected.entries()) assert.ok(Buffer.from(actual[index].image.rgba).equals(Buffer.from(image.rgba)), type);
});
