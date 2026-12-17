// 기본 오류 보존·호출 인수/예외·등록 수명과 실제 복합 전송/경고 확장 지점을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { HostExtensions } from '../www/platform/host-extensions.js';
import { createGamePlatform } from '../www/platform/game-platform.js';
import { CompositeMissionTransport, CompositeTransportRole } from '../www/core/composite-mission-transport.js';
import { RawConnectionRegistry } from '../www/core/raw-connection-registry.js';
import { Netstorm } from '../www/netstorm.js';

test('초기 기능 목록은 명시 함수 객체만 받고 잘못된 이름/서비스를 거부한다', () => {
    assert.equal(createGamePlatform({ extensions: null }).extensions.names().length, 0);
    // 배열·호스트 인스턴스·비함수 등록을 빈 성공으로 처리하지 않는다.
    for (const entries of [[], new Date(0), { 'bad/name': () => {} }, { 'test.feature': 1 }]) assert.throws(() => new HostExtensions(entries), TypeError);
});

test('등록이 없으면 같은 fallback 예외이고 등록/해제는 다른 앱과 섞이지 않는다', () => {
    const first = createGamePlatform().extensions, second = createGamePlatform().extensions, marker = new Error('기존 오류');
    const fallback = () => { throw marker; };
    assert.throws(() => first.invoke('test.feature', fallback), (error) => error === marker);
    const off = first.register('test.feature', (...args) => args);
    assert.deepEqual(first.invoke('test.feature', fallback, 3, 'x'), [3, 'x']);
    assert.equal(second.has('test.feature'), false); assert.deepEqual(first.names(), ['test.feature']);
    assert.throws(() => first.register('test.feature', () => {}), /이미 등록/);
    off(); const nextOff = first.register('test.feature', () => 7); off();
    assert.equal(first.invoke('test.feature', fallback), 7); nextOff();
    assert.throws(() => first.invoke('test.feature', fallback), (error) => error === marker);
});

test('복합 전송은 미주입 LAN 오류를 유지하고 지정한 역할의 전체 구현만 선택한다', () => {
    const players = new Uint8Array(9 * 180), registry = new RawConnectionRegistry(), lifetime = {}, extensions = new HostExtensions(), hooks = { hostExtensions: extensions };
    assert.throws(() => CompositeMissionTransport.create(CompositeTransportRole.LanHost, players, true, hooks, registry, lifetime), /웹 범위 밖: 복합 전송 역할 LanHost/);
    const sentinel = {}, calls = [];
    extensions.register('transport.composite.create', (...args) => { calls.push(args); return sentinel; });
    assert.equal(CompositeMissionTransport.create(CompositeTransportRole.LanHost, players, true, hooks, registry, lifetime), sentinel);
    assert.deepEqual(calls, [[CompositeTransportRole.LanHost, players, true, hooks, registry, lifetime]]);
    // 등록돼 있어도 잘못된 역할을 정상 전송으로 바꾸지 않는다.
    assert.throws(() => CompositeMissionTransport.create('Unknown', players, true, hooks, registry, lifetime), /지원하지 않는 복합 전송 역할/);
});

test('실제 앱 경고의 메타 이름 제공자는 지연 호출하고 원래 오류로 복귀한다', () => {
    const app = new Netstorm(), devices = app._campaignWarningDevices(null);
    assert.throws(() => devices.context.challengePlayerText(2), /웹 제외 메타맵 참가자 이름 미연결/);
    const text = Uint8Array.of(65, 0), off = app.platform.extensions.register('campaign.warning.challengePlayerText', (owner, caller) => { assert.equal(owner, 2); assert.equal(caller, app); return text; });
    assert.equal(devices.context.challengePlayerText(2), text); off();
    assert.throws(() => devices.context.challengePlayerText(2), /웹 제외 메타맵 참가자 이름 미연결/);
});
