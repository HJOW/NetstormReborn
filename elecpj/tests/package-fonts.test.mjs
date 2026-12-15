// 체크아웃의 CRLF 라이선스와 매니페스트의 LF 자산이 달라도 확정된 바이트로 배포한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { createHash } from 'node:crypto';
import { copyPackageFonts } from '../tools/package.mjs';

// 저장소를 변경하지 않고 다른 PC의 오래된 체크아웃과 웹 공개 복사본을 별도로 구성한다.
function scene(t) {
    const directory = fs.mkdtempSync(path.join(os.tmpdir(), 'netstorm-package-fonts-'));
    t.after(() => fs.rmSync(directory, { recursive: true, force: true }));
    const fontRoot = path.join(directory, 'fonts'), dataRoot = path.join(directory, 'data'), destination = path.join(directory, 'output');
    fs.mkdirSync(fontRoot); fs.mkdirSync(path.join(dataRoot, 'fonts'), { recursive: true });
    const license = fs.readFileSync(new URL('../../webpj/www/data/fonts/Galmuri11-LICENSE.txt', import.meta.url));
    const stale = Buffer.from(license.toString('utf8').replaceAll('\n', '\r\n'));
    assert.notDeepEqual(stale, license);
    fs.writeFileSync(path.join(fontRoot, 'Galmuri11-LICENSE.txt'), stale);
    fs.writeFileSync(path.join(fontRoot, 'additional.ttf'), Buffer.from([0, 13, 10, 255]));
    fs.writeFileSync(path.join(dataRoot, 'fonts', 'Galmuri11-LICENSE.txt'), license);
    fs.writeFileSync(path.join(dataRoot, 'manifest.json'), JSON.stringify({ files: [{ path: 'fonts/Galmuri11-LICENSE.txt', size: license.length, sha256: createHash('sha256').update(license).digest('hex') }] }));
    return { fontRoot, dataRoot, destination, license, stale };
}

// 원본 체크아웃은 보존하고 매니페스트 바이트·추가 글꼴·중복 출력 거부를 함께 확인한다.
test('CRLF 라이선스 체크아웃에서도 배포 글꼴은 공개 자산과 바이트가 같다', t => {
    const s = scene(t);
    copyPackageFonts(s.destination, s);
    assert.deepEqual(fs.readFileSync(path.join(s.destination, 'Galmuri11-LICENSE.txt')), s.license);
    assert.deepEqual(fs.readFileSync(path.join(s.fontRoot, 'Galmuri11-LICENSE.txt')), s.stale);
    assert.deepEqual(fs.readFileSync(path.join(s.destination, 'additional.ttf')), Buffer.from([0, 13, 10, 255]));
    assert.throws(() => copyPackageFonts(s.destination, s), { code: 'EEXIST' });
});

// 크기가 같아도 SHA가 다른 공개 복사본은 거부해 기존 배포 검증을 유지한다.
test('공개 글꼴의 내용 또는 크기가 매니페스트와 다르면 배포를 거부한다', t => {
    const s = scene(t), file = path.join(s.dataRoot, 'fonts', 'Galmuri11-LICENSE.txt');
    const corrupt = Buffer.from(s.license); corrupt[0] ^= 1;
    fs.writeFileSync(file, corrupt);
    assert.throws(() => copyPackageFonts(s.destination, s), /공개 글꼴 자산 바이트가 다릅니다/u);
    fs.writeFileSync(file, Buffer.concat([s.license, Buffer.from('\n')]));
    assert.throws(() => copyPackageFonts(s.destination, s), /공개 글꼴 자산 바이트가 다릅니다/u);
    assert.equal(fs.existsSync(s.destination), false);
});
