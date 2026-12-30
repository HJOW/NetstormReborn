// 독립 설치 복사본의 NTFS 쓰기를 실제로 거부한 뒤 게임 진입/설정/재실행을 검사한다.
// 사용: node elecpj/tools/smoke-readonly-install.mjs. AGENTS의 실제 창 실행 규칙을 먼저 적용한다.
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import { execFileSync, spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

// 고유 fixture 안에 일반 파일로 복사한다. 실제 저장소·원본·사용자 Saved Games는 변경하지 않는다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const repo = path.dirname(root);
const output = fs.mkdtempSync(path.join(root, 'out', 'readonly-'));
const install = path.join(output, 'Install');
const appRoot = path.join(install, 'elecpj');
const powershell = path.win32.join(process.env.SystemRoot || 'C:\\Windows', 'System32', 'WindowsPowerShell', 'v1.0', 'powershell.exe');
const report = { output, install, readonly: false, restoredAcl: false, ok: false };

// ACL 변경 대상은 지정한 고유 복사본뿐이다. helper도 동일 범위와 링크를 다시 검사한다.
function setAcl(action) {
    execFileSync(powershell, ['-NoProfile', '-NonInteractive', '-ExecutionPolicy', 'Bypass', '-File', path.join(root, 'tools', 'readonly-install-acl.ps1'), '-Action', action, '-Fixture', output], { windowsHide: true, timeout: 60000, stdio: 'pipe' });
}

// 내용/경로 해시로 설치 쪽 파일 생성·수정·삭제를 모두 감시한다. 원본과 공유하는 하드 링크도 거부한다.
function snapshot(directory, base = directory) {
    const result = {};
    // 순회는 복사본의 일반 파일/폴더만 허용하며 링크는 검사 실패다.
    for (const entry of fs.readdirSync(directory, { withFileTypes: true })) {
        const file = path.join(directory, entry.name), stat = fs.lstatSync(file);
        assert.equal(stat.isSymbolicLink(), false, file);
        if (entry.isDirectory()) Object.assign(result, snapshot(file, base));
        else {
            assert.equal(stat.nlink, 1, file);
            result[path.relative(base, file).replaceAll('\\', '/')] = crypto.createHash('sha256').update(fs.readFileSync(file)).digest('hex');
        }
    }
    return result;
}

assert.equal(process.platform, 'win32', 'NTFS 권한 검사는 Windows에서 실행한다.');
assert.equal(path.dirname(output), path.join(root, 'out'));
// 설치 복사본의 쓰기 차단 권한을 적용했는지 기억해 정리 때 쓴다.
let prepared = false;
try {
    // 실행에 필요한 파일만 별도 복사한다. node_modules와 사용자 자료는 설치 복사본에 넣지 않는다.
    for (const relative of ['elecpj/main', 'elecpj/preload', 'elecpj/app', 'elecpj/package.json', 'webpj/www/data', 'fonts']) {
        // 복사할 항목이 설치 복사본에 놓일 대상 경로이다.
        const destination = path.join(install, relative);
        fs.mkdirSync(path.dirname(destination), { recursive: true });
        fs.cpSync(path.join(repo, relative), destination, { recursive: true, dereference: true });
    }
    // 쓰기를 막기 전 설치 폴더의 상태이며 실행 뒤 변경 여부를 비교한다.
    const before = snapshot(install);
    setAcl('Prepare'); prepared = true;
    assert.throws(() => fs.writeFileSync(path.join(install, 'write-probe.txt'), '쓰기 차단 확인'), (error) => ['EACCES', 'EPERM'].includes(error.code));
    report.readonly = true;
    // 읽기 전용 설치본을 대상으로 Electron 저장 검사를 별도 프로세스로 실행한다.
    const run = spawnSync(process.execPath, [path.join(root, 'tools', 'smoke-electron.mjs'), path.join(output, 'Run')], { env: { ...process.env, NETSTORM_SHELL_APP_ROOT: appRoot, NETSTORM_SHELL_STORAGE_ONLY: '1' }, encoding: 'utf8', windowsHide: true, timeout: 360000 });
    fs.writeFileSync(path.join(output, 'run.txt'), (run.stdout || '') + (run.stderr || ''));
    if (run.error) throw run.error;
    assert.equal(run.status, 0, '실제 실행 검증 실패: ' + path.join(output, 'run.txt'));
    report.game = JSON.parse(fs.readFileSync(path.join(output, 'Run', 'report.json'), 'utf8'));
    assert.equal(report.game.ok, true);
    assert.deepEqual(snapshot(install), before, '설치 파일이 바뀌었습니다.');
    report.installFiles = Object.keys(before).length;
    report.storageFiles = ['options.cfg', 'electron-user-state.json'].filter((file) => fs.existsSync(path.join(output, 'Run', 'UserData', 'Saves', file)));
    assert.ok(report.storageFiles.length > 0);
    report.ok = true;
} catch (error) {
    report.failure = error.stack || String(error); process.exitCode = 1;
} finally {
    // 게임 실패 때도 복사본 DACL을 복원한다. fixture는 검토용으로 그대로 둔다.
    if (prepared) {
        try { setAcl('Restore'); report.restoredAcl = true; }
        catch (error) { report.restoreFailure = error.stack || String(error); report.ok = false; process.exitCode = 1; }
    }
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2) + '\n');
    console.log(JSON.stringify({ ok: report.ok, readonly: report.readonly, restoredAcl: report.restoredAcl, output, failure: report.failure, restoreFailure: report.restoreFailure, installFiles: report.installFiles }));
}
