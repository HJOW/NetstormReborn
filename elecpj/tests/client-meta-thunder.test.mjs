// 메타 번개가 현재 CS의 실제 부모를 빌려 같은 Host/Kernel/Form 수명으로 동작하는지 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { multiplayerFortScene } from './netstorm-multiplayer-connect-support.mjs';
import { ClientChallengeGlobals } from '../src/network/client-challenge-globals.js';
import { ThunderProcess, THUNDER_PROCESS_TYPE } from '../../webpj/www/core/thunder-process.js';

// 현재 참가자 기록의 실제 DWORD만 바꿔 조회 입력을 준비한다.
function setParent(challenge, index, parent) {
    const record = challenge.participant(index);
    new DataView(record.buffer, record.byteOffset, record.byteLength).setUint32(0xb8, parent, true);
}

// Node 장면도 제품 Netstorm 메서드와 실제 Native Host/Pool을 사용하며 팔레트/시계는 기존 장면 장치다.
test('메타 번개의 실제 부모 변경·Form 부착·부모 삭제와 일반 경로 보존', async t => {
    const scene = multiplayerFortScene(t, { nativeClientDevices: true }), { app, network } = scene;
    const client = network.client(), storage = app._surfaceStorage, game = client.gameplayGlobals(), challenge = client.challengeGlobals();
    try {
        assert.equal(app._clientChallenge, challenge);
        storage.ownerMode.challenge = true; game.player.playerKnown = 0;
        app._startThunderFlash(64); assert.equal(app._thunderProcesses.length, 0, 'unknown이면 CS/부모 조회 전 반환');
        challenge.prepare(() => {});
        const root = storage.factory.create(74, 2), first = storage.processes.host.addRegular(root, 7, 1), second = storage.processes.host.addRegular(root, 8, 1);
        game.player.playerKnown = 1; game.player.battleOwner = 1;
        setParent(challenge, 1, first.form); app._startThunderFlash(64);
        assert.equal(app._thunderProcesses.length, 1);
        const pid = app._thunderProcesses[0], process = app._clientKernel.get(pid), form = process.form;
        assert.ok(process instanceof ThunderProcess); assert.equal(process.parent, first.form); assert.equal(storage.pool.slot(form)[10], THUNDER_PROCESS_TYPE);
        app._clearThunderFlashes(); assert.equal(app._clientKernel.get(pid), null); assert.ok(storage.pool.slot(form)[11] & 1);
        setParent(challenge, 1, second.form); app._startThunderFlash(64);
        const nextPid = app._thunderProcesses[0], next = app._clientKernel.get(nextPid);
        assert.equal(next.parent, second.form);
        storage.processes.host.kill(second, 0);
        assert.equal(app._clientKernel.get(nextPid), null); assert.equal(app._thunderProcesses.length, 0);
        setParent(challenge, 1, 0xffff0001);
        assert.throws(() => app._startThunderFlash(64), /SID 범위/);
        setParent(challenge, 1, 0); app._startThunderFlash(64); assert.equal(app._thunderProcesses.length, 0);
        storage.ownerMode.challenge = false;
        const players = app._clientCoreData.players;
        new DataView(players.buffer, players.byteOffset, players.byteLength).setUint32(180 + 0x9c, first.form, true);
        app._startThunderFlash(64); assert.equal(app._clientKernel.get(app._thunderProcesses[0]).parent, first.form); app._clearThunderFlashes();
    } finally { game.player.playerKnown = 0; storage.ownerMode.challenge = false; await scene.finish(); }
});

// 조회 때마다 현재 CS와 참가자 기록을 빌리고 DWORD를 SID16으로 자르지 않는다.
test('참가자 객체 조회는 현재 CS 교체·전체 DWORD·물리 범위·최종 반납을 보존한다', () => {
    const challenge = new ClientChallengeGlobals();
    assert.throws(() => challenge.participantObject(1), /현재 CS/);
    challenge.prepare(() => {}); const first = challenge.current;
    setParent(challenge, 1, 0x12345678); setParent(challenge, 39, 0xffffffff);
    assert.equal(challenge.participantObject(1), 0x12345678); assert.equal(challenge.participantObject(39), 0xffffffff);
    challenge.current = 0; challenge.prepare(() => {}); setParent(challenge, 1, 0x87654321);
    assert.equal(challenge.participantObject(1), 0x87654321);
    challenge.current = first; assert.equal(challenge.participantObject(1), 0x12345678);
    assert.throws(() => challenge.participantObject(40), /40기록/);
    challenge.dispose(); assert.throws(() => challenge.participantObject(1), /반납/);
});
