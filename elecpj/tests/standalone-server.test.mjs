// AGENTS 19차 단독 Node 서버(elecpj/server/netstorm-server.cjs)의 인자 해석과 실제 시작·종료·작업 폴더 반납을 검사한다.
// 실제 검사는 격리 사용자 폴더와 겹치지 않는 포트에서 서버를 띄우고 표준 입력 stop으로 끝낸다. (2026-12-23 E2987, EL-15-01~03)
import assert from 'node:assert/strict';
import { spawn } from 'node:child_process';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import test from 'node:test';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';

const require = createRequire(import.meta.url);
const SCRIPT = path.join(path.dirname(fileURLToPath(import.meta.url)), '..', 'server', 'netstorm-server.cjs');
const { parseArguments, DEFAULT_PORT, DEFAULT_BROADCAST_PORT } = require(SCRIPT);

test('인자 해석: 기본 6800/8998, 포트 범위·중복·모르는 인자는 거부한다', () => {
    assert.deepEqual(parseArguments([]), { help: false, port: DEFAULT_PORT, broadcastPort: DEFAULT_BROADCAST_PORT, userData: null, setup: null, templates: null });
    assert.equal(DEFAULT_PORT, 6800); assert.equal(DEFAULT_BROADCAST_PORT, 8998);
    const parsed = parseArguments(['--port', '7000', '--broadcast-port', '7001', '--user-data', 'x']);
    assert.equal(parsed.port, 7000); assert.equal(parsed.broadcastPort, 7001); assert.equal(parsed.userData, path.resolve('x'));
    assert.equal(parseArguments(['--help']).help, true);
    // 거부해야 하는 인자 묶음이다.
    for (const bad of [['--port', '0'], ['--port', '65536'], ['--port', '1.5'], ['--port'], ['--port', '7000', '--broadcast-port', '7000'], ['--what']]) assert.throws(() => parseArguments(bad), undefined, bad.join(' '));
});

test('실제 단독 서버가 지정 포트에서 준비되고 stop으로 종료 코드0·작업 폴더 반납·로그를 남긴다', { timeout: 60000 }, async () => {
    const user = fs.mkdtempSync(path.join(os.tmpdir(), 'netstorm-standalone-')), port = 18990, broadcast = 18991;
    const child = spawn(process.execPath, [SCRIPT, '--port', String(port), '--broadcast-port', String(broadcast), '--user-data', user], { stdio: ['pipe', 'pipe', 'pipe'], env: { ...process.env, NETSTORM_ROOT_PRESENCE_DATA: path.join(user, 'presence') } });
    let out = '', err = '';
    child.stdout.on('data', (chunk) => { out += chunk; }); child.stderr.on('data', (chunk) => { err += chunk; });
    const exited = new Promise((resolve) => child.once('exit', (code) => resolve(code)));
    // 준비 줄이 나올 때까지 기다린다(서버가 먼저 끝나면 실패).
    for (const end = Date.now() + 30000; !out.includes('준비 완료'); await new Promise((resolve) => setTimeout(resolve, 100))) { assert.equal(child.exitCode, null, '준비 전 종료: ' + out + err); assert.ok(Date.now() < end, '준비 시간 초과: ' + out + err); }
    assert.match(out, new RegExp('루트 서버 포트 ' + port));
    child.stdin.write('stop\n');
    assert.equal(await exited, 0, out + err);
    assert.match(out, /서버를 종료했습니다/u);
    const logs = fs.readdirSync(path.join(user, 'logs'));
    assert.ok(logs.some((name) => /^\d{14}\.log$/u.test(name)), '사용자 logs/yyyyMMddHHmmss.log');
    // 작업 폴더(Server/session-*)는 자기 설정 파일과 함께 반납된다.
    assert.deepEqual(fs.readdirSync(path.join(user, 'Server')), []);
    fs.rmSync(user, { recursive: true, force: true });
});
