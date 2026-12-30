// 실제 LAN 전투의 고정 원문/합의 seed/입장 정책/로컬 오류 수명을 검사한다. 소켓/VM/RNG를 실행하지 않는다. (2026-12-09 WB04-E1848)
import test from 'node:test';
import assert from 'node:assert/strict';
import { ModLanBattle, makeModLanBattleForRequest } from '../src/network/mod-lan-battle.js';
import { freezeModLanSnapshot } from '../src/network/mod-lan-snapshot.js';
import { ModLanAdmission } from '../src/network/mod-lan-admission.js';
import { MOD_API_VERSION } from '../../webpj/www/modding/mod-api.js';

// 검증된 단일 패키지의 고정 스냅샷을 만든다. (2026-12-09 WB04-E1848)
function frozen(names = ['a']) {
    const packages = names.map((id, index) => {
        const manifest = { id, version: `1.0.${index}`, apiVersion: MOD_API_VERSION };
        const normalized = JSON.stringify({ manifest });
        return { succeeded: true, package: JSON.parse(normalized), normalized };
    });
    return freezeModLanSnapshot(packages, { api: 'trusted-api', math: 'trusted-math' });
}
// 양방향 부분 I/O를 실제 순서대로 전달한다. (2026-12-09 WB04-E1848)
function transfer(from, to, chunk) {
    const bytes = from.outgoing(), count = Math.min(bytes.length, to.wanted(), chunk);
    if (!count) return false;
    const copy = bytes.slice(0, count); from.sent(count); to.received(copy); return true;
}
// 양쪽이 모두 준비되거나 실패할 때까지 두 끝의 바이트를 chunk 크기씩 주고받는다.
function pump(client, server, chunk = 1) {
    // 최대 20000번 양방향 전달을 반복하며 더 옮길 바이트가 없으면 멈춘다.
    for (let steps = 0; steps < 20000; steps += 1) {
        const a = transfer(client, server, chunk), b = transfer(server, client, chunk);
        if ((client.ready() && server.ready()) || (client.failed() && server.failed())) break;
        if (!a && !b) break;
    }
}

test('생성 계약: 고정 원문·전투 ID·seed·복구를 검증하고 위조 구성을 거부한다', () => {
    const fixed = frozen();
    assert.throws(() => new ModLanBattle(null, 42, true), /고정 원문/);
    assert.throws(() => new ModLanBattle(fixed, 42, true, { recovery: true }), /복구/);
    assert.throws(() => new ModLanBattle(fixed, -1, true), /DWORD/);
    assert.throws(() => new ModLanBattle(fixed, 42, true, { seed: 0xffffffff + 1 }), /DWORD/);
    const tampered = structuredClone(fixed); tampered.config.sha256 = 'f'.repeat(64);
    assert.throws(() => new ModLanBattle(tampered, 42, true), /digest/);
    const empty = freezeModLanSnapshot([], {});
    const quiet = new ModLanBattle(empty, 7, false);
    assert.equal(quiet.policy(), null);
    assert.equal(quiet.ready(), false);
    assert.equal(quiet.battleId(), 7);
    assert.equal(quiet.frozen(), empty);
    assert.deepEqual(quiet.faulted(), []);
    assert.deepEqual(quiet.sessionPackages(), []);
    assert.equal(quiet.takeFailure(), null);
});

test('호스트 seed 고정: 한 번만 기록하고 클라이언트 미정 seed0을 제시한다', () => {
    const fixed = frozen();
    const host = new ModLanBattle(fixed, 42, true);
    assert.equal(host.seed(), null);
    assert.equal(host.ready(), false);
    assert.equal(host.policy().offer(false), null);
    assert.equal(host.policy().offer(true), null);
    assert.throws(() => new ModLanBattle(fixed, 42, false).freezeHostSeed(1), /호스트/);
    host.freezeHostSeed(999);
    assert.equal(host.seed(), 999);
    assert.equal(host.ready(), true);
    assert.deepEqual(host.policy().offer(false), { config: fixed.config, battleId: 42, seed: 999 });
    assert.throws(() => host.freezeHostSeed(1000), /고정/);
    host.dispose();
    assert.equal(host.ready(), false);
    assert.equal(host.policy().offer(false), null);
    assert.equal(host.takeFailure(), null);
});

test('클라이언트 미정 seed0 제안과 합의 수락·충돌 거부를 확인한다', () => {
    const fixed = frozen();
    const client = new ModLanBattle(fixed, 42, false);
    assert.deepEqual(client.policy().offer(false), { config: fixed.config, battleId: 42, seed: 0 });
    assert.equal(client.policy().offer(true), null);
    assert.deepEqual(client.policy().rulesFor(false), { verifyBattle: true, verifySeed: false, sendEmptyProfile: false });
    assert.deepEqual(client.policy().rulesFor(true), { verifyBattle: true, verifySeed: false, sendEmptyProfile: false });
    assert.throws(() => client.accept({ config: fixed.config, battleId: 43, seed: 1 }), /충돌/);
    const altered = { config: { ...fixed.config, sha256: '0'.repeat(64) }, battleId: 42, seed: 1 };
    assert.throws(() => client.accept(altered), /충돌/);
    client.accept({ config: fixed.config, battleId: 42, seed: 999 });
    assert.equal(client.seed(), 999);
    assert.equal(client.ready(), true);
    assert.deepEqual(client.policy().rulesFor(false), { verifyBattle: true, verifySeed: true, sendEmptyProfile: false });
    assert.throws(() => client.accept({ config: fixed.config, battleId: 42, seed: 1000 }), /충돌/);
});

test('입장 정책은 실제 ModLanAdmission 쌍을 합의 seed까지 진행시킨다', () => {
    const fixed = frozen();
    const host = new ModLanBattle(fixed, 42, true);
    host.freezeHostSeed(999);
    const client = new ModLanBattle(fixed, 42, false);
    const hostPolicy = host.policy(), clientPolicy = client.policy();
    const server = new ModLanAdmission(true, hostPolicy.offer(true), hostPolicy.rulesFor(true));
    const peer = new ModLanAdmission(false, clientPolicy.offer(false), clientPolicy.rulesFor(false));
    pump(peer, server, 3);
    assert.equal(peer.ready(), true);
    assert.equal(server.ready(), true);
    assert.equal(peer.accepted().seed, 999);
    assert.equal(server.accepted().seed, 999);
    clientPolicy.accepted(false, peer.accepted());
    hostPolicy.accepted(true, server.accepted());
    assert.equal(client.seed(), 999);
    assert.equal(client.ready(), true);
    assert.equal(host.ready(), true);
});

test('오류 중지는 로컬 VM만 제외하고 실패는 한 번만 UI에 넘긴 뒤 반납한다', () => {
    const fixed = frozen(['a', 'b']);
    const battle = new ModLanBattle(fixed, 42, false);
    const calls = [];
    battle.onFaultChanged(() => calls.push('fault'));
    assert.throws(() => battle.onFaultChanged(null), /장치/);
    battle.markFault('unknown', 'x');
    battle.markFault('b', '다른 원문'); // 같은 ID의 다른 원문 오류는 현재 전투에 섞지 않는다.
    assert.deepEqual(battle.faulted(), []);
    assert.deepEqual(calls, []);
    battle.markFault('b', fixed.packages[1].normalized);
    assert.deepEqual(battle.faulted(), ['b']);
    assert.deepEqual(calls, ['fault']);
    battle.markFault('b', fixed.packages[1].normalized);
    assert.deepEqual(calls, ['fault']);
    assert.deepEqual(battle.sessionPackages().map((entry) => entry.package.manifest.id), ['a']);
    assert.throws(() => battle.markFault(7, 'x'), /형식/);
    battle.reject(true, 'modListMismatch', 'a');
    assert.equal(battle.takeFailure(), null);
    battle.reject(false, 'modSeedMismatch', 'b');
    assert.equal(battle.takeFailure(), 'modSeedMismatch:b');
    assert.equal(battle.takeFailure(), null);
    assert.deepEqual(battle.diagnostics(), { battleId: 42, configSha256: fixed.config.sha256, seedKnown: false, seed: null, faultedIds: ['b'], ready: false, disposed: false, failure: 'modSeedMismatch:b' });
    battle.dispose();
    assert.equal(battle.ready(), false);
    battle.markFault('a', 'x');
    assert.deepEqual(battle.faulted(), ['b']);
    battle.reject(false, 'modBattleMismatch', '');
    assert.equal(battle.takeFailure(), null);
    assert.deepEqual(battle.sessionPackages(), []);
    assert.throws(() => battle.onFaultChanged(() => {}), /반납/);
    assert.throws(() => battle.accept({ config: fixed.config, battleId: 42, seed: 1 }), /반납/);
    assert.equal(battle.diagnostics().disposed, true);
});

test('전투 요청 결선: MOD 없으면 기존 경로, 있으면 고정 전투와 호스트 seed를 잇는다', () => {
    assert.equal(makeModLanBattleForRequest(null), null);
    assert.equal(makeModLanBattleForRequest({}), null);
    assert.equal(makeModLanBattleForRequest({ mods: freezeModLanSnapshot([], {}), battleId: 1, host: false }), null);
    const fixed = frozen();
    const battle = makeModLanBattleForRequest({ mods: fixed, battleId: 42, host: false });
    assert.ok(battle instanceof ModLanBattle);
    assert.equal(battle.battleId(), 42);
    assert.notEqual(battle.policy(), null);
    const hosted = makeModLanBattleForRequest({ mods: fixed, battleId: 43, host: true }, { randomState: () => 77 });
    assert.equal(hosted.seed(), 77);
    assert.equal(hosted.ready(), true);
    const idle = makeModLanBattleForRequest({ mods: fixed, battleId: 44, host: true });
    assert.equal(idle.seed(), null);
    assert.equal(idle.ready(), false);
});
