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

// CommonJS 모듈을 불러오기 위한 require 함수이다.
const require = createRequire(import.meta.url);
// 시험 대상인 단독 서버 스크립트의 절대 경로이다.
const SCRIPT = path.join(path.dirname(fileURLToPath(import.meta.url)), '..', 'server', 'netstorm-server.cjs');
// 단독 서버 스크립트의 인자 해석 함수와 기본 게임·브로드캐스트 포트이다.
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

// 서버를 연 게임이 사라지면 표준 입력·출력이 한꺼번에 닫힌다. 그때도 작업 폴더를 치우고 끝나야 한다. (2026-12-28 DN R10-11)
test('--stop-with-stdin 1이면 부모와의 관이 닫힐 때 서버도 정상으로 끝난다', { timeout: 60000 }, async () => {
    assert.equal(parseArguments(['--stop-with-stdin', '1']).stopWithStdin, true); assert.throws(() => parseArguments(['--stop-with-stdin', 'x']));
    const user = fs.mkdtempSync(path.join(os.tmpdir(), 'netstorm-standalone-'));
    const child = spawn(process.execPath, [SCRIPT, '--port', '18992', '--broadcast-port', '18993', '--user-data', user, '--stop-with-stdin', '1'], { stdio: ['pipe', 'pipe', 'pipe'], env: { ...process.env, NETSTORM_ROOT_PRESENCE_DATA: path.join(user, 'presence') } });
    let out = '';
    child.stdout.on('data', (chunk) => { out += chunk; });
    const exited = new Promise((resolve) => child.once('exit', (code) => resolve(code)));
    // 준비된 뒤에 세 관을 모두 끊는다.
    while (!out.includes('준비 완료')) { assert.equal(child.exitCode, null, out); await new Promise((resolve) => setTimeout(resolve, 50)); }
    child.stdout.destroy(); child.stderr.destroy(); child.stdin.end();
    assert.equal(await exited, 0); assert.deepEqual(fs.readdirSync(path.join(user, 'Server')), []);
    fs.rmSync(user, { recursive: true, force: true });
});

test('지원 Node.js 버전은 22.13 이상이다', () => {
    const { supportedNode } = require(SCRIPT);
    // 경계 앞뒤와 읽을 수 없는 이름을 함께 본다.
    for (const [version, expected] of [['v22.12.9', false], ['v22.13.0', true], ['v20.19.0', false], ['v24.0.0', true], ['v26.1.0', true], ['?', false]]) assert.equal(supportedNode(version), expected, version);
});

// 배포판과 같은 배치(resources/app·data·server, 실행 파일 옆 run-server.*)를 임시 폴더에 만들어 실행 도우미로 서버를 켠다. (2026-12-25 E3014, EL-15-06)
test('배포 배치의 실행 도우미가 저장소 밖에서 서버를 켜고 stop으로 끝낸다', { timeout: 60000 }, async () => {
    const root = path.join(path.dirname(SCRIPT), '..'), folder = fs.mkdtempSync(path.join(os.tmpdir(), 'netstorm server-')), resources = path.join(folder, 'resources'), user = path.join(folder, 'user');
    fs.cpSync(path.join(root, 'main'), path.join(resources, 'app', 'main'), { recursive: true });
    fs.mkdirSync(path.join(resources, 'app', 'app', 'dist'), { recursive: true }); fs.copyFileSync(path.join(root, 'app', 'dist', 'root-host.cjs'), path.join(resources, 'app', 'app', 'dist', 'root-host.cjs'));
    fs.mkdirSync(path.join(resources, 'app', 'server')); fs.copyFileSync(SCRIPT, path.join(resources, 'app', 'server', 'netstorm-server.cjs'));
    fs.mkdirSync(path.join(resources, 'data', 'd'), { recursive: true }); fs.copyFileSync(path.join(root, '..', 'webpj', 'www', 'data', 'd', 'setup.cfg'), path.join(resources, 'data', 'd', 'setup.cfg'));
    fs.cpSync(path.join(root, '..', 'cpppj', 'assets', 'server'), path.join(resources, 'server'), { recursive: true });
    const windows = process.platform === 'win32', runner = path.join(folder, windows ? 'run-server.bat' : 'run-server.sh');
    fs.copyFileSync(path.join(root, 'server', path.basename(runner)), runner);
    const args = ['--port', '18992', '--broadcast-port', '18993', '--user-data', user], env = { ...process.env, NETSTORM_ROOT_PRESENCE_DATA: path.join(folder, 'presence') };
    // cmd는 바깥 따옴표 한 겹을 벗기므로 공백이 든 경로를 한 번 더 감싼다.
    const child = windows ? spawn('cmd.exe', ['/d', '/s', '/c', `""${runner}" ${args.map((value) => `"${value}"`).join(' ')}"`], { stdio: 'pipe', env, windowsVerbatimArguments: true }) : spawn('bash', [runner, ...args], { stdio: 'pipe', env });
    let out = ''; child.stdout.on('data', (chunk) => { out += chunk; }); child.stderr.on('data', (chunk) => { out += chunk; });
    const exited = new Promise((resolve) => child.once('exit', (code) => resolve(code)));
    // 준비 줄이 나올 때까지 기다린다(서버가 먼저 끝나면 실패).
    for (const end = Date.now() + 30000; !out.includes('준비 완료'); await new Promise((resolve) => setTimeout(resolve, 100))) { assert.equal(child.exitCode, null, '준비 전 종료: ' + out); assert.ok(Date.now() < end, '준비 시간 초과: ' + out); }
    assert.ok(out.includes(path.join(resources, 'data', 'd', 'setup.cfg')), out);
    child.stdin.write('stop\n'); assert.equal(await exited, 0, out);
    fs.rmSync(folder, { recursive: true, force: true });
});
