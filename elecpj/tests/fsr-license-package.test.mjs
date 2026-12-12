// FSR 배포 고지는 원본의 모든 저작권과 허가문을 보존해야 한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import { copyFsrNotices } from '../tools/package.mjs';

// 세 파일을 그대로 복사하고 기존 고지를 덮어쓰지 않는지 확인한다.
test('FSR 배포 고지는 AMD와 추가 기여자의 원본을 그대로 동봉한다', t => {
    const directory = fs.mkdtempSync(path.join(os.tmpdir(), 'netstorm-fsr-notice-'));
    t.after(() => fs.rmSync(directory, { recursive: true, force: true }));
    copyFsrNotices(directory);
    // 원본 허가문과 두 헤더의 바이트를 각각 비교한다.
    for (const name of ['LICENSE.txt', 'ffx_a.h', 'ffx_fsr1.h']) {
        const original = fs.readFileSync(new URL(`../../cpppj/third_party/fsr1/${name}`, import.meta.url));
        const copied = fs.readFileSync(path.join(directory, 'licenses', 'amd-fsr1', name));
        assert.deepEqual(copied, original);
    }
    assert.match(fs.readFileSync(path.join(directory, 'licenses', 'amd-fsr1', 'ffx_a.h'), 'utf8'), /Copyright \(c\) 2014 Michal Drobot/u);
    assert.throws(() => copyFsrNotices(directory), { code: 'EEXIST' });
});
