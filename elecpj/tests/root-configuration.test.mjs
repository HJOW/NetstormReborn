// R 설정의 실제 Config/고리와 명시 파일 장치 입력을 검사한다. 서버 실행/소켓/원본 CPU 관측으로 세지 않는다.
import test from 'node:test';
import assert from 'node:assert/strict';
import path from 'node:path';
import { RawFileName } from '../../webpj/www/core/raw-file-name.js';
import { RootConfigStore } from '../src/root/config-store.js';
import { RootConfiguration, createRootOptions } from '../src/root/configuration.js';
import { createRootConnectionState, createRootNetworkState, selectRootLanLaunch, interpretRootMode } from '../src/root/connection-state.js';
import { readData } from '../../webpj/tests/helpers.mjs';

// 파일 장치의 가상 Windows 경로만 정규화한다. Config/해독/전역/경로 고리는 실제 제품 모듈이다.
function scene(t, setup = 'clientadmin=Admin\r\nrootServerBasePort=6778\r\nrootMode=1\r\n', env = { USER: 'Tester' }) {
    const key = (name) => path.win32.resolve('C:\\Game', String(name)).toLowerCase(), files = new Map([[key('d/setup.cfg'), typeof setup === 'string' ? new TextEncoder().encode(setup) : setup]]), users = new Map(), events = [], names = new RawFileName(); // 장치 입력과 물리 Config 상태를 구별한다.
    const devices = { environment: (name) => { events.push(['env', name]); return env[name] ?? null; }, query: (name) => { events.push(['query', name]); return { text: path.win32.resolve('C:\\Game', name), close: () => events.push(['close', name]) }; },
        read: (name) => { events.push(['read', name]); return files.get(key(name)) ?? null; }, userRead: (name) => { events.push(['user', name]); return users.get(key(name)) ?? null; }, probe: (name) => { events.push(['probe', name]); return files.has(key(name)) ? 1 : 0; } };
    const config = new RootConfigStore(names, devices), connections = createRootConnectionState(), network = createRootNetworkState(), hooks = { environment: devices.environment, probe: devices.probe,
        assertion: (...args) => events.push(['assert', ...args]), reloadModeration: () => events.push(['reload']), log: (...args) => events.push(['log', ...args]), openRecord: (name) => events.push(['record', name]) }, parent = new RootConfiguration(config, names, connections, network, hooks);
    t.after(() => { parent.dispose(); config.dispose(); }); return { config, connections, network, parent, hooks, devices, key, files, users, events, names };
}

test('서버 설정 생성은 IO 없이 PE 초기값을 보존하고 실제 여섯 탐색/환경/Load 순서와 LAN 모드를 연결한다', (t) => {
    const s = scene(t); assert.deepEqual(s.events, []); assert.deepEqual(s.parent.values(), createRootOptions()); selectRootLanLaunch(s.connections, ['Netstorm', 'lan']);
    s.parent.startup('C:\\Game'); assert.equal(s.parent.dataPrefix(), 'C:\\Game\\d\\'); assert.equal(s.parent.values().basePort, 6778); assert.equal(s.parent.values().clientAdmin, 'Admin'); assert.equal(s.parent.values().telnetPort, 6801); assert.equal(s.connections.modeFlags, 10); assert.equal(s.connections.challengeStateCount, 2);
    assert.equal(s.events.filter((event) => event[0] === 'probe').length, 2); assert.deepEqual(s.events.filter((event) => event[0] === 'env').map((event) => event[1]), ['IDENTITY', 'USER']);
    const reads = s.events.filter((event) => event[0] === 'read').map((event) => path.win32.basename(event[1])); assert.deepEqual(reads, ['Tester.cfg', 'user.cfg', 'options.cfg', 'dev.cfg', 'guild.cfg', 'setup.cfg']);
    assert.equal(s.config.configuration.get('version'), 'v10.71'); assert.equal(s.config.configuration.get('InstallDir'), null); assert.equal(s.config.registry.objects.length, 4); assert.deepEqual(s.events.filter((event) => event[0] === 'log').map((event) => event[2]), ['TraceLevel=29\n', 'chalServerKillLowVersions=0\n', 'FlushAfterTrace=0\n', 'rootServerNumChalStates = 0\n', 'RemoteConnections=1\n']);
    assert.equal(s.events.filter((event) => event[0] === 'close').length, 7); assert.equal(s.events.filter((event) => event[0] === 'reload').length, 1);
});

test('서버 사용자 options 바이트가 설치 파일보다 먼저이며 현재 재해석은 최초 포트/모드와 문자열 할당을 보존한다', (t) => {
    const s = scene(t, 'clientadmin=Installed\r\nrootServerBasePort=6778\r\nrootMode=1\r\nchalServerMOD=Mixed\r\n', {});
    s.users.set(s.key('d/options.cfg'), new TextEncoder().encode('clientadmin=User\r\nrootServerBasePort=6789\r\nmaxChalPlayersPerZone=100\r\n'));
    s.parent.startup('C:\\Game'); const values = s.parent.values(), directory = s.parent.directory(); assert.equal(values.clientAdmin, 'User'); assert.equal(values.basePort, 6789); assert.equal(values.maxPlayers, 39); assert.equal(values.mod, 'Mixed'); assert.ok(!s.events.some((event) => event[0] === 'read' && /options\.cfg$/iu.test(event[1])));
    s.config.set('rootServerBasePort', '7000'); s.config.set('rootMode', '0'); s.config.set('maxChalPlayersPerZone', '-4'); s.config.set('chalServerMOD', 'mIXED'); assert.equal(values.basePort, 6789); assert.equal(s.connections.modeFlags, 2); assert.equal(values.mod, 'Mixed'); assert.equal(directory.maxPlayers, 0);
    s.config.set('chalServerMOD', ''); assert.equal(values.mod, 'Mixed'); s.config.set('chalServerMOD', 'Other'); assert.equal(values.mod, 'Other'); values.rootServersChecksum = 123; assert.equal(directory.rootServersChecksum, 123);
    s.parent.dispose(); s.config.set('maxChalPlayersPerZone', '20'); assert.equal(values.maxPlayers, 0);
});

test('서버 탐색 전부 실패의 진단 복귀는 기본 d 경로로 계속하고 clientadmin NULL의 앞선 옵션 쓰기를 보존한다', (t) => {
    const s = scene(t, 'multlinelimit=42\r\nrootServerTraceLevel=4\r\n', {}); s.hooks.probe = (name) => { s.events.push(['probe', name]); return 0; };
    assert.throws(() => s.parent.startup('C:\\Game'), /clientadmin 원문 NULL/u); assert.equal(s.events.filter((event) => event[0] === 'probe').length, 6); assert.equal(s.parent.dataPrefix(), 'd\\'); assert.equal(s.parent.values().multiLineLimit, 42); assert.equal(s.parent.values().traceLevel, 4); assert.equal(s.parent.values().clientAdmin, ''); assert.deepEqual(s.events.find((event) => event[0] === 'assert'), ['assert','i<COUNTOF(searchPaths)','c:\\ns\\o\\configinterface.cpp',195]); assert.ok(!s.events.some((event) => event[0] === 'log'));
});

test('서버 설정은 실제 원본 암호 setup을 해독하고 UTF-8 지역/기록 파일 폭 오류의 접두를 보존한다', (t) => {
    const s = scene(t, readData('d/setup.cfg'), {}); s.parent.startup('C:\\Game'); assert.ok(s.config.configuration.isValid()); assert.ok(s.parent.values().clientAdmin.length > 0); assert.ok(s.parent.values().basePort > 0);
    const initial = s.parent.values().traceLevel; assert.throws(() => s.config.set('rootServerTraceLevel', '가'.repeat(171)), /512BYTE/u); assert.equal(s.parent.values().traceLevel, initial); assert.equal(s.config.configuration.get('rootServerTraceLevel'), '가'.repeat(171));
    const second = scene(t, 'clientadmin=Admin\r\nrootServerZacketRecordFile=' + '가'.repeat(27) + '\r\n', {}); assert.throws(() => second.parent.startup('C:\\Game'), /80BYTE/u); assert.equal(second.parent.values().recordFile, '가'.repeat(27)); assert.ok(!second.events.some((event) => event[0] === 'record')); assert.equal(second.connections.challengeStateCount, 0);
});

test('서버 Config Load의 실패는 파일명 섹션·이전 본문을 유지하고 같은 FileSpec을 반납한다', (t) => {
    const s = scene(t); s.devices.read = (name) => { if (/setup\.cfg$/iu.test(name)) throw new Error('real read failure'); return new TextEncoder().encode('before=7\r\n'); };
    assert.throws(() => s.parent.startup('C:\\Game'), /real read failure/u); assert.equal(s.parent.dataPrefix(), ''); assert.equal(s.config.configuration.get('before'), '7'); assert.match(s.config.configuration.text, /\[setup\.cfg\]/u); assert.ok(!s.config.configuration.text.includes('[END]')); assert.equal(s.events.filter((event) => event[0] === 'close').length, 7);
});

test('서버 LAN 인자와 모드 재해석은 각 임시0·기존 OR 비트·signed 개수 감김만 바꾼다', () => {
    const state = createRootConnectionState(), reads = []; state.modeFlags = 0x80; state.challengeStateCount = 0x7fffffff;
    selectRootLanLaunch(state, ['Netstorm','LAN']); assert.equal(state.localLaunch, 0); interpretRootMode(state, (key, current) => { reads.push([key,current]); return key === 'diagModeXmit' ? -1 : 0; }); assert.equal(state.modeFlags, 0x90); assert.equal(state.challengeStateCount, -0x80000000); assert.deepEqual(reads, [['diagModeRecv',0],['diagModeXmit',0],['rootMode',0]]);
    selectRootLanLaunch(state, ['Netstorm','lan\0ignored']); selectRootLanLaunch(state, ['Netstorm','other']); interpretRootMode(state, () => 0); assert.equal(state.localLaunch, 1); assert.equal(state.modeFlags, 0x98); assert.equal(state.challengeStateCount, 2); assert.equal(state.pendingCount, 1); assert.equal(state.transceivers.length, 256); assert.equal(state.pending.length, 32); assert.equal(state.challenges.length, 51);
});
