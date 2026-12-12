// 배포용 셰이더 헤더는 원본의 고지와 WebGL2 호환 변환을 유지해야 한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import { FSR_COMMON, FSR_CORE } from '../src/platform/fsr-headers.generated.js';

// 생성기 재실행 비교는 줄바꿈 설정과 관계없이 원본 변경과 생성 누락을 검출한다.
test('FSR 생성 헤더는 원본에 대응하고 저작권 고지를 보존한다', () => {
    const generator = fileURLToPath(new URL('../tools/generate-fsr-sources.mjs', import.meta.url));
    const result = spawnSync(process.execPath, [generator, '--check'], { encoding: 'utf8' });
    assert.equal(result.status, 0, result.stderr || result.stdout);
    assert.match(FSR_COMMON, /Copyright \(c\) 2021 Advanced Micro Devices/u);
    assert.match(FSR_COMMON, /Copyright \(c\) 2014 Michal Drobot/u);
    assert.match(FSR_CORE, /Copyright \(c\) 2021 Advanced Micro Devices/u);
    assert.match(FSR_COMMON, /AU1 mask=bits>=32u/u);
    assert.match(FSR_CORE, /con3\[2\]=con3\[3\]=0u;/u);
});
