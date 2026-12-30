// 다른 네트워크 참가자 받기(EL-RMT)의 TCP 접속·수락, 로그인 관문, 설정, 전투 인계 정책을 켬/끔 두 벌로 검사한다.
// 외부로는 나가지 않는다. 공인 주소 접속은 루프백으로 돌리고, 공인 상대의 수락은 Node가 보고하는 상대 주소만 바꿔 만든다.
// 기준: cpppj 1562 RootRemotePeerTests.cpp와 1561 MetaConnectionRuntime::UseDirectServer(). (2026-12-26 EL-RMT-01~05에서 추가)
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import net from 'node:net';
import os from 'node:os';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { MessageChannel } from 'node:worker_threads';
import { RootAddressCodec } from '../src/root/address-codec.js';
import { isRootPeerAllowed } from '../src/root/inet-address.js';
import { RootLoginRequest } from '../src/root/login-request.js';
import { RootTransceiverTransport } from '../src/root/transceiver-transport.js';
import { createRootConnectionState, createRootNetworkState } from '../src/root/connection-state.js';
import { rootChallengePacket, putRootField } from '../src/root/challenge-detail.js';
import { LanSocketPort } from '../src/network/lan-socket-port.js';
import { LocalTcpTransport } from '../src/network/local-tcp-transport.js';
import { LocalUdpTransport } from '../src/network/local-udp-transport.js';
import { MissionNetwork } from '../src/network/mission-network.js';
import { ElectronCompositeMissionTransport } from '../src/network/composite-mission-transport.js';
import { RawConnectionRegistry } from '../../webpj/www/core/raw-connection-registry.js';

// CommonJS 모듈을 불러오기 위한 require 함수이다.
const require = createRequire(import.meta.url);
// 소켓 장치 클래스와 상대 주소 허용 판정 함수이다.
const { RootSocketDevice, peerAddressAllowed } = require('../main/root-socket-device.js');
// main 프로세스의 LAN 소켓 세션 클래스이다.
const { LanSocketSession } = require('../main/lan-socket-session.js');
// main 프로세스의 로컬 Root 서버 서비스 클래스이다.
const { LocalRootService } = require('../main/local-root-service.js');
// 단독 서버 스크립트의 명령 인수 해석 함수이다.
const { parseArguments } = require('../server/netstorm-server.cjs');

// 문서용 예약 공인 주소다(RFC 5737). 실제 상대가 없다.
const PUBLIC = '203.0.113.20';
// cpppj 시험과 같은 network endian 20바이트 IPv4 주소를 만든다. 사용: peer(203,0,113,20).
const peer = (...octets) => Uint8Array.from([2, 0, 0, 0, ...octets, ...new Array(12).fill(0)]);
// 접속용 TCP 주소다. 사용: target('203.0.113.20', 6800).
const target = (host, port = 6800) => { const address = new RootAddressCodec().parse('tcp,127.0.0.1:' + port + ',c'); address.set(host.split('.').map(Number), 4); return address; };
// 실제 OS 진행만 기한까지 기다린다.
async function until(read) { const end = performance.now() + 10000; while (performance.now() < end) { const value = await read(); if (value) return value; await new Promise((resolve) => setTimeout(resolve, 3)); } throw new Error('원격 정책 시험 진행 기한 초과'); }
// 열린 장치를 시험 끝에서 모두 닫는다. 사용: const make = devices(t); make().
function devices(t) { const owned = []; t.after(async () => { for (const device of owned) device.close(); await Promise.all(owned.map((device) => device.waitClosed())); }); const make = () => { const device = new RootSocketDevice(); owned.push(device); return device; }; make.own = (device) => { owned.push(device); return device; }; return make; }
// 장치가 실제로 묶인 포트다.
const portOf = (device) => { const address = device.localAddress(); return (address[2] << 8) | address[3]; };
// 서버 쪽 소켓의 상대 주소 보고만 지정한 주소로 바꾼다. 루프백 접속을 다른 네트워크의 참가자처럼 수락시키는 데 쓴다.
function spoofAcceptedPeer(t, host) {
    const original = net.Socket.prototype._getpeername; // remoteAddress·remotePort가 읽는 Node의 같은 조회 함수다.
    net.Socket.prototype._getpeername = function () { const name = original.call(this); return this.server ? { ...name, address: host } : name; };
    t.after(() => { net.Socket.prototype._getpeername = original; });
}
// 공인 주소로 가는 connect를 기록한 뒤 루프백으로 돌린다. 반환 배열에 요청한 host가 쌓인다.
function redirectConnect(t) {
    const original = net.Socket.prototype.connect, hosts = [];
    net.Socket.prototype.connect = function (options, ...rest) { if (options?.host && options.host !== '127.0.0.1') { hosts.push(options.host); return original.call(this, { ...options, host: '127.0.0.1' }, ...rest); } return original.call(this, options, ...rest); };
    t.after(() => { net.Socket.prototype.connect = original; }); return hosts;
}
// Electron MessagePortMain의 event.data 모양을 Node MessagePort에 맞춘다.
function mainPort(port) { const map = new Map(); return { on: (name, listener) => { const wrapped = name === 'message' ? (data) => listener({ data }) : listener; map.set(listener, wrapped); port.on(name, wrapped); }, off: (name, listener) => { port.off(name, map.get(listener)); map.delete(listener); }, start: () => port.start(), postMessage: (value) => port.postMessage(value), close: () => port.close() }; }
// 실제 main 세션과 렌더러 포트 한 쌍이다.
function channel(t) { const { port1, port2 } = new MessageChannel(), session = new LanSocketSession(mainPort(port1)), port = new LanSocketPort(port2); t.after(async () => { port.dispose(); await session.dispose(); }); return port; }
// 전송 장치가 요구하는 다섯 효과다. 상태를 만들지 않는다.
const effects = () => ({ now: () => 1, record: () => {}, terminate: (node) => { node.flags |= 0x40; }, close: () => {}, release: () => {} });

test('주소 판정: 기본은 LAN 다섯 범위만, 원격 허용은 유니캐스트 IPv4까지이며 두 구현이 같다', () => {
    // main 소켓과 순수 서버 모듈이 각자 가진 판정을 같은 표로 대조한다.
    for (const allowed of [peerAddressAllowed, isRootPeerAllowed]) {
        // 사설·루프백·링크 로컬 주소는 켬/끔 모두 허용되는지 확인한다.
        for (const lan of [[127, 0, 0, 1], [10, 0, 0, 17], [172, 16, 0, 1], [172, 31, 255, 1], [192, 168, 0, 94], [169, 254, 1, 2]]) { assert.equal(allowed(peer(...lan), false), true, lan.join('.')); assert.equal(allowed(peer(...lan), true), true, lan.join('.')); }
        // 공인 주소는 설정을 켠 경우에만 허용되는지 확인한다.
        for (const remote of [[203, 0, 113, 20], [198, 51, 100, 2], [172, 15, 0, 1], [172, 32, 0, 1], [1, 0, 0, 1], [223, 255, 255, 254]]) { assert.equal(allowed(peer(...remote), false), false, remote.join('.')); assert.equal(allowed(peer(...remote), true), true, remote.join('.')); }
        // 0.0.0.0, 멀티캐스트, 브로드캐스트 주소는 설정과 관계없이 거부되는지 확인한다.
        for (const never of [[0, 0, 0, 0], [224, 0, 0, 1], [240, 0, 0, 1], [255, 255, 255, 255]]) { assert.equal(allowed(peer(...never), false), false, never.join('.')); assert.equal(allowed(peer(...never), true), false, never.join('.')); }
        const ipv6 = peer(203, 0, 113, 20); ipv6[0] = 23; assert.equal(allowed(ipv6, true), false);
    }
});

test('서버 수락: 끄면 공인 상대를 10013으로 닫고, 켜면 받은 자식과 이전한 소켓까지 정책을 물려받는다', async (t) => {
    const make = devices(t); spoofAcceptedPeer(t, PUBLIC);
    // 끔/켬 두 벌을 같은 루프백 접속으로 비교한다.
    for (const allow of [false, true]) {
        const server = make(), client = make(); server.allowRemotePeers(allow); assert.equal(await server.listen(0), true); assert.equal(await client.connectStream(target('127.0.0.1', portOf(server))), true);
        const accepted = await until(() => { const value = server.accept(); return value.result === 0 ? null : value; });
        if (!allow) { assert.equal(accepted.result, -1); assert.equal(server.lastError(), 10013); continue; }
        const child = make.own(accepted.device); assert.equal(child.remotePeersAllowed(), true); assert.deepEqual([...child.peerAddress().subarray(4, 8)], [203, 0, 113, 20]);
        const moved = make.own(child.detach()); assert.equal(moved.remotePeersAllowed(), true); assert.equal(client.send(Uint8Array.of(7)), 1); const bytes = new Uint8Array(1); await until(() => moved.receive(bytes) === 1); assert.equal(bytes[0], 7);
    }
});

test('서버 수락: 켜도 멀티캐스트 상대는 거부하고, 서버의 실제 listener는 현재 연결 상태의 설정을 쓴다', async (t) => {
    const make = devices(t); spoofAcceptedPeer(t, '224.0.0.1'); const server = make(), client = make(); server.allowRemotePeers(true); await server.listen(0); await client.connectStream(target('127.0.0.1', portOf(server)));
    assert.equal((await until(() => { const value = server.accept(); return value.result === 0 ? null : value; })).result, -1); assert.equal(server.lastError(), 10013); assert.throws(() => server.allowRemotePeers(1), /논리값/u);
    // 서버 전송은 TCP listener에만 설정을 주고 UDP 공지 소켓은 그대로 둔다.
    for (const allow of [false, true]) {
        const state = createRootConnectionState(), made = [], transport = new RootTransceiverTransport(state, createRootNetworkState(), { now: () => 1, captureNow: () => 1, record: () => {}, log: () => {}, assertion: () => {} }, { createSocket: () => { const socket = make(); made.push(socket); return socket; } }); t.after(() => transport.dispose());
        assert.equal(state.allowRemoteConnections, false); state.allowRemoteConnections = allow; await transport.listen(0); await transport.openDatagram(0); assert.deepEqual(made.map((socket) => socket.remotePeersAllowed()), [allow, false]);
    }
});

test('참가자 접속: 직접 접속만 공인 주소로 나가고 UDP 송신은 켜도 LAN 한정이다', async (t) => {
    const make = devices(t), hosts = redirectConnect(t), server = make(); await server.listen(0); const port = portOf(server);
    const off = make(); assert.equal(await off.connectStream(target(PUBLIC, port)), false); assert.equal(off.lastError(), 10013); assert.deepEqual(hosts, []);
    const on = make(); on.allowRemotePeers(true); assert.equal(await on.connectStream(target(PUBLIC, port)), true); assert.deepEqual(hosts, [PUBLIC]);
    // 유니캐스트가 아닌 목적지는 OS에 넘기지 않는다.
    for (const host of ['0.0.0.0', '224.0.0.1', '255.255.255.255']) { const device = make(); device.allowRemotePeers(true); assert.equal(await device.connectStream(target(host, port)), false, host); assert.equal(device.lastError(), 10013, host); }
    const udp = make(); udp.allowRemotePeers(true); assert.equal(await udp.openDatagram(0), true); assert.equal(await udp.sendTo(Uint8Array.of(1), new RootAddressCodec().parse('udp,' + PUBLIC + ':6799')), -1); assert.equal(udp.lastError(), 10013); assert.equal(hosts.length, 1);
});

test('main 세션: remote:true를 붙인 TCP 요청만 공인 주소를 받고 다른 연산의 여분 키는 거부한다', async (t) => {
    const make = devices(t), hosts = redirectConnect(t), server = make(); await server.listen(0); const port = portOf(server), { port1, port2 } = new MessageChannel(), session = new LanSocketSession(mainPort(port1)); t.after(async () => { port2.close(); await session.dispose(); });
    let next = 1; const call = (message) => new Promise((resolve) => { const id = next++, listener = (reply) => { if (reply.id === id) { port2.off('message', listener); resolve(reply); } }; port2.on('message', listener); port2.postMessage({ id, ...message }); });
    const address = target(PUBLIC, port), bind = Uint8Array.of(0, 0, 0, 0);
    // 켜지지 않은 요청과 잘못 붙인 키는 소켓을 만들기 전에 끝난다.
    for (const message of [{ op: 'connect', address }, { op: 'connect', address, remote: false }, { op: 'connect', address, remote: 1 }, { op: 'connect', address: target('224.0.0.1', port), remote: true }, { op: 'udpOpen', port: 0, remote: true }, { op: 'listen', port, remote: true }, { op: 'resolveName', name: PUBLIC, remote: true }]) assert.equal((await call(message)).ok, false, JSON.stringify(message));
    assert.deepEqual(hosts, []); assert.equal((await call({ op: 'connect', address, remote: true })).ok, true); assert.equal((await call({ op: 'beginConnect', address, remote: true })).ok, true); assert.deepEqual(hosts, [PUBLIC, PUBLIC]);
    const spare = make(); await spare.listen(0); const free = portOf(spare); spare.close(); await spare.waitClosed(); assert.equal((await call({ op: 'listenClient', port: free, address: bind, remote: true })).ok, true);
});

test('전투 전송: 정책은 같은 TCP를 인계받은 전투에 남고, 새로 만든 LAN 전투는 LAN 한정이다', async (t) => {
    const make = devices(t), hosts = redirectConnect(t), server = make(); await server.listen(0); const port = portOf(server), link = channel(t), players = new Uint8Array(1620), registry = new RawConnectionRegistry(), global = { value: false }, tcp = new LocalTcpTransport(players, global, effects(), link, registry), udp = new LocalUdpTransport(players, global, effects(), link, registry, tcp.dispatch.registrations);
    await assert.rejects(() => tcp.connect(PUBLIC, port), /LAN TCP는/u); await assert.rejects(() => tcp.connect(target(PUBLIC, port)), /LAN TCP는/u); assert.throws(() => tcp.allowRemotePeers('yes'), /논리값/u);
    tcp.allowRemotePeers(true); await assert.rejects(() => tcp.connect('224.0.0.1', port), /유니캐스트/u); await assert.rejects(() => tcp.connect('0.0.0.0', port), /유니캐스트/u);
    const lifetime = { ownsConnection: () => false }, battle = new ElectronCompositeMissionTransport('LanClient', players, global, effects(), registry, {}, link, new MissionNetwork({ tcp, udp, lifetime })); t.after(async () => { await battle.dispose(); await tcp.dispose(); await udp.dispose(); });
    assert.equal(battle.sharedNetwork().tcp, tcp); assert.equal(await battle.connect(target(PUBLIC, port), port), true); assert.deepEqual(hosts, [PUBLIC]);
    // 방장 listener도 같은 정책으로 연다. 상대 주소만 공인으로 보고해 실제 수락을 확인한다.
    const spare = make(); await spare.listen(0); const free = portOf(spare); spare.close(); await spare.waitClosed(); await battle.listenLan(free); spoofAcceptedPeer(t, PUBLIC); const guest = make(); assert.equal(await guest.connectStream(target('127.0.0.1', free)), true); await until(() => { battle.poll(); return tcp.hasConnection(-1); }); assert.deepEqual([...tcp.connection(-1).address.subarray(4, 8)], [203, 0, 113, 20]);
    const plain = new ElectronCompositeMissionTransport('LanClient', new Uint8Array(1620), { value: false }, effects(), new RawConnectionRegistry(), {}, channel(t)); t.after(() => plain.dispose()); assert.equal(plain.sharedNetwork().tcp.remotePeersAllowed(), false); await assert.rejects(async () => plain.connect(target(PUBLIC, port), port), /LAN TCP는/u);
});

test('로그인 관문: 끄면 같은 앞 두 바이트와 127.0.0.1만, 켜면 유니캐스트 전체를 자기 주소 조회 없이 받는다', async () => {
    const state = createRootConnectionState(), logins = []; let reads = 0; state.modeFlags = 6; state.challengeStateCount = 2; state.challenges[1] = 11;
    const login = new RootLoginRequest(state, { lifecycle: () => ({ assertion: () => {} }) }, {}, { localAddress: () => { reads++; return peer(192, 168, 0, 94); }, log: () => {}, login: async (token) => { logins.push(token); } });
    const packet = rootChallengePacket(0x1c, 47, 47); putRootField(packet, 19, 1, 1); putRootField(packet, 45, 1, 1);
    // 같은 요청을 상대 주소만 바꿔 보내고 실제 로그인 호출 여부를 돌려준다.
    const enter = async (...octets) => { logins.length = 0; await login.receive(1, { address: peer(...octets) }, packet); return logins.length === 1; };
    assert.equal(await enter(192, 168, 20, 1), true); assert.equal(await enter(127, 0, 0, 1), true); assert.equal(await enter(10, 0, 0, 17), false); assert.equal(await enter(203, 0, 113, 20), false); assert.equal(reads, 4);
    state.allowRemoteConnections = true; assert.equal(await enter(203, 0, 113, 20), true); assert.equal(await enter(10, 0, 0, 17), true); assert.equal(await enter(224, 0, 0, 1), false); assert.equal(reads, 4);
    state.allowRemoteConnections = false; assert.equal(await enter(203, 0, 113, 20), false); assert.equal(reads, 5);
});

test('설정: 값이 없으면 받고, options.cfg의 0은 끄며, 실행 인자가 options.cfg보다 앞선다', async (t) => {
    const root = fs.mkdtempSync(path.join(os.tmpdir(), 'netstorm-remote-policy-')), setupFile = fileURLToPath(new URL('../../webpj/www/data/d/setup.cfg', import.meta.url)), make = devices(t); t.after(() => { assert.equal(path.dirname(root), path.resolve(os.tmpdir())); fs.rmSync(root, { recursive: true, force: true }); });
    // 겹치지 않는 실제 빈 포트를 고른다.
    const free = async (udp) => { const device = make(); assert.equal(await (udp ? device.openDatagram(0) : device.listen(0)), true); const port = portOf(device); device.close(); await device.waitClosed(); return port; };
    // [이름, options.cfg 내용, start의 allowRemote, 기대 기록값] 네 경우다.
    for (const [name, options, allowRemote, expected] of [['default', null, undefined, 1], ['off', 'rootAllowRemoteConnections=0\r\n', undefined, 0], ['argument-on', 'rootAllowRemoteConnections=0\r\n', true, 1], ['argument-off', null, false, 0]]) {
        const user = path.join(root, name); fs.mkdirSync(path.join(user, 'Saves'), { recursive: true }); if (options) fs.writeFileSync(path.join(user, 'Saves', 'options.cfg'), options);
        const service = new LocalRootService({ userRoot: user, setupFile, moduleDirectory: path.dirname(process.execPath) });
        try { assert.equal((await service.start({ port: await free(false), broadcastPort: await free(true), allowRemote })).phase, 'running', name); } finally { await service.stop(); }
        const log = fs.readdirSync(path.join(user, 'logs')).map((file) => fs.readFileSync(path.join(user, 'logs', file), 'utf8')).join('\n'); assert.match(log, new RegExp('RemoteConnections=' + expected), name);
        if (options) assert.equal(fs.readFileSync(path.join(user, 'Saves', 'options.cfg'), 'utf8'), options, name);
    }
    const service = new LocalRootService({ userRoot: root, setupFile, moduleDirectory: path.dirname(process.execPath) }); await assert.rejects(() => service.start({ port: 1, broadcastPort: 2, allowRemote: 1 }), /논리값/u);
});

test('단독 서버 인자: --allow-remote는 0과 1만 받고 생략하면 키를 만들지 않는다', () => {
    assert.equal(parseArguments(['--allow-remote', '0']).allowRemote, false); assert.equal(parseArguments(['--allow-remote', '1']).allowRemote, true); assert.equal(Object.hasOwn(parseArguments([]), 'allowRemote'), false);
    // 잘못된 값은 서버를 켜기 전에 알린다.
    for (const bad of [['--allow-remote'], ['--allow-remote', 'yes'], ['--allow-remote', '2']]) assert.throws(() => parseArguments(bad), undefined, bad.join(' '));
});
