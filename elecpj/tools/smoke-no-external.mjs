// 새 사용자 자료로 elecpj를 실제로 띄워 두고 앱의 모든 프로세스가 원격 주소에 접속하지 않는지, 맞춤법 사전을 내려받지 않는지 본다(Windows 전용, 2026-12-28 E3044).
// 사용: node elecpj/tools/smoke-no-external.mjs <새 결과 폴더> [압축을 푼 배포본의 Netstorm.exe]. 실행 파일을 생략하면 개발 실행을 본다.
// 페이지의 request 사건에는 Chromium 자신의 내려받기가 나타나지 않으므로 운영체제의 소켓 목록을 읽는다. 실제 창을 띄우므로 AGENTS.md의 실행 확인 규칙을 따른다.
import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import fs from 'node:fs';
import { createRequire } from 'node:module';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

// 결과 폴더와 실행 대상이다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..'), require = createRequire(path.join(root, 'package.json')), { _electron: electron } = createRequire(path.join(root, '../webpj/package.json'))('playwright');
if (process.platform !== 'win32' || !process.argv[2]) throw new Error('Windows에서 새 결과 폴더를 지정해야 합니다.');
// 명령줄의 결과 폴더와 선택한 배포 실행 파일 경로이며, 기존 결과 폴더는 거부한다.
const output = path.resolve(process.argv[2]), packaged = process.argv[3] ? path.resolve(process.argv[3]) : null; if (fs.existsSync(output)) throw new Error('새 결과 폴더가 필요합니다.');
// 격리한 사용자 자료를 쓰는 환경 변수 모음이며 NODE_OPTIONS는 지운다.
const env = { ...process.env, NETSTORM_USER_DATA: path.join(output, 'UserData') }; delete env.NODE_OPTIONS;
// 배포 실행 파일이나 개발 앱을 띄우고, 관찰한 원격 주소를 담을 집합을 만든다.
const app = await electron.launch(packaged ? { executablePath: packaged, args: [], env } : { executablePath: require('electron'), args: [root], env }), remote = new Set();
try {
    // 첫 창이 뜨기를 기다린 뒤 주 프로세스 번호를 얻는다.
    await app.firstWindow(); const main = await app.evaluate(() => process.pid);
    // 내려받기는 시작 직후에 일어나므로 약 20초 동안 되풀이해 읽는다.
    for (let count = 0; count < 12; count += 1) {
        // PowerShell로 전체 프로세스의 부모 관계를 읽고 주 프로세스부터 내 것으로 모은다.
        const rows = JSON.parse(execFileSync('powershell', ['-NoProfile', '-Command', 'ConvertTo-Json -Compress @(Get-CimInstance Win32_Process | Select-Object ProcessId,ParentProcessId)'], { encoding: 'utf8', windowsHide: true, maxBuffer: 1 << 24 })), own = new Set([main]);
        for (let grown = true; grown;) { grown = false; for (const row of rows) if (own.has(row.ParentProcessId) && !own.has(row.ProcessId)) { own.add(row.ProcessId); grown = true; } } // 자식 프로세스까지 모은다.
        // 자기 프로세스의 TCP 가운데 상대가 이 PC가 아닌 행만 남긴다.
        for (const line of execFileSync('netstat', ['-ano', '-p', 'TCP'], { encoding: 'utf8', windowsHide: true }).split('\n')) { const cells = line.trim().split(/\s+/u); if (cells[0] === 'TCP' && own.has(Number(cells.at(-1))) && !/^(127\.|0\.0\.0\.0)/u.test(cells[2])) remote.add(cells[2]); }
        await new Promise(resolve => setTimeout(resolve, 1500));
    }
} finally { await app.close(); }
// 내려받은 사전 파일 목록이다.
const folder = path.join(output, 'UserData', 'ElectronProfile', 'Dictionaries'), dictionaries = fs.existsSync(folder) ? fs.readdirSync(folder) : [];
console.log(JSON.stringify({ remote: [...remote], dictionaries })); assert.deepEqual([...remote], [], '원격 접속 없음'); assert.deepEqual(dictionaries, [], '사전 내려받기 없음');
