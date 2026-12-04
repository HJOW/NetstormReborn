// Windows 실제 창 조회와 고정 프로세스 경계의 성공·실패를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { createRequire } from 'node:module';
import { spawn } from 'node:child_process';
import path from 'node:path';
import { once } from 'node:events';

// 제품의 CommonJS 조회 장치를 그대로 사용한다.
const require = createRequire(import.meta.url), { findNativeRootWindow } = require('../main/root-window-query.js');

test('고정 Windows 실행 파일·숨김 옵션만 사용하며 실제 오류와 잘못된 출력을 전파한다', async () => {
    const calls = [], execute = (file, args, options, callback) => { calls.push({ file, args, options }); callback(null, 'true', ''); };
    assert.equal(await findNativeRootWindow({ platform: 'win32', systemRoot: 'C:\\Windows', execute }), true);
    assert.equal(calls[0].file, 'C:\\Windows\\System32\\WindowsPowerShell\\v1.0\\powershell.exe');assert.equal(calls[0].options.windowsHide, true);assert.equal(calls[0].options.timeout, 15000);assert.ok(calls[0].args.includes('-EncodedCommand'));
    assert.equal(await findNativeRootWindow({ platform: 'win32', systemRoot: 'C:\\Windows', execute: (_file, _args, _options, callback) => callback(null, 'false', '') }), false);
    await assert.rejects(findNativeRootWindow({ platform: 'linux' }), /플랫폼/u);await assert.rejects(findNativeRootWindow({ platform: 'win32', systemRoot: 'relative' }), /경로/u);
    await assert.rejects(findNativeRootWindow({ platform: 'win32', systemRoot: 'C:\\Windows', execute: (_file, _args, _options, callback) => callback(new Error('OS 조회 실패')) }), /OS 조회 실패/u);
    await assert.rejects(findNativeRootWindow({ platform: 'win32', systemRoot: 'C:\\Windows', execute: (_file, _args, _options, callback) => callback(null, 'unknown', '') }), /응답 형식/u);
});

test('Windows 최상위 숨김 시험 창의 실제 제목 부분 일치를 찾는다', { skip: process.platform !== 'win32' }, async () => {
    const executable = path.win32.join(process.env.SystemRoot, 'System32', 'WindowsPowerShell', 'v1.0', 'powershell.exe');
    // 직접 만든 숨김 Form의 핸들만 생성하고 stdin 종료로 자신의 창을 반납한다.
    const script = "$ErrorActionPreference='Stop'; Add-Type -AssemblyName System.Windows.Forms; $form=New-Object System.Windows.Forms.Form; $form.Text='Probe Netstorm Root Server E1726'; [void]$form.Handle; [Console]::WriteLine('ready'); [void][Console]::ReadLine(); $form.Dispose()";
    const child = spawn(executable, ['-NoLogo', '-NoProfile', '-NonInteractive', '-EncodedCommand', Buffer.from(script, 'utf16le').toString('base64')], { windowsHide: true, stdio: ['pipe', 'pipe', 'pipe'] });let timer;
    try {
        const [output] = await Promise.race([once(child.stdout, 'data'), once(child, 'exit').then(() => { throw new Error('시험 창 조기 종료'); }), new Promise((_resolve, reject) => { timer=setTimeout(() => reject(new Error('시험 창 생성 기한 초과')), 15000); })]);
        assert.match(output.toString(), /ready/u);assert.equal(await findNativeRootWindow(), true);
    } finally { clearTimeout(timer);if(child.exitCode===null){child.stdin.end('\n');await once(child, 'exit');} }
});
