// 실제 외곽 Session과 보호 작업 파일에서 기존/신규 checkpoint를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { editorCheckpointScene as scene } from './editor-session-support.mjs';

test('실제 기존 fort 전체 checkpoint는 같은 파일/World/Deck/snapshot/State/Player를 설치하고 loaded를 앞당기지 않는다', (t) => {
    const s = scene(t);
    try { assert.equal(s.checkpoint.install(s.effects, { value: 0 }, s.files), true); assert.equal(s.checkpoint.state.ready, true); assert.equal(s.checkpoint.state.running, false); assert.equal(s.owner.loaded, false); assert.equal(s.checkpoint.world.state.ready, true); assert.equal(s.owner.objectState.loadingDepth, 0); assert.ok(s.owner.player.technology(8)); assert.equal(s.config.get('lastEditFort'), s.names.current); assert.equal(s.owner.templateState.get(1)[0] & 1, 0); assert.ok(s.files.read(s.file).length); assert.ok(s.inputQueue.size > 0); assert.ok(s.events.some((event) => Array.isArray(event) && event[0] === 'impact')); assert.deepEqual(fs.readFileSync(path.join(s.sourceRoot, 'original.fort')), s.original); assert.throws(() => s.checkpoint.install(s.effects, { value: 0 }, s.files), /한 번/u); }
    finally { s.session.dispose(); }
    const lease = s.playerRecords.acquire(); lease.adoptCurrent(); lease.release();
});

test('파일 부재의 신규 checkpoint는 실제 manager/초기자료 뒤 alternate1과 빈 편집 월드를 설치한다', (t) => {
    const s = scene(t, 'new');
    try { assert.equal(s.checkpoint.install(s.effects, { value: 0 }, s.files), true); assert.equal(s.checkpoint.state.alternate, 1); assert.equal(s.checkpoint.state.ready, true); assert.equal(s.owner.templateState.get(1)[17], 2); assert.equal(s.owner.globals.mySubscriber, 12345); assert.ok(s.files.existsReadable(s.file)); assert.equal(s.owner.loaded, false); }
    finally { s.session.dispose(); }
});

test('손상 작업 파일은 실제 거부/clear/기본 이름 반복 뒤 신규 checkpoint로 이어지고 보호 사본을 보존한다', (t) => {
    const s = scene(t, 'invalid');
    try {
        assert.equal(s.checkpoint.install(s.effects, { value: 0 }, s.files), true); assert.equal(s.checkpoint.state.alternate, 1); assert.equal(s.names.current, 'Default'); assert.equal(s.config.get('lastEditFort'), 'Default'); assert.ok(s.events.includes('reject')); assert.equal(s.files.existsReadable(s.file), 0); assert.ok(s.files.existsReadable('d/default.fort')); assert.deepEqual(fs.readFileSync(path.join(s.sourceRoot, 'original.fort')), s.original);
    } finally { s.session.dispose(); }
});

test('World 중단은 앞선 실제 파일/Player/State를 남기고 동기 guard만 반납하며 재설치와 잘못된 완료를 거부한다', (t) => {
    const s = scene(t), create = s.owner.player.create.bind(s.owner.player); let player = 0;
    try {
        s.owner.player.create = (owner) => { player = create(owner); throw new Error('실제 Player 생성 뒤 중단'); };
        assert.throws(() => s.checkpoint.install(s.effects, { value: 0 }, s.files), /실제 Player 생성 뒤 중단/u); assert.ok(player); assert.equal(s.owner.player.currentTechnology(), player); assert.equal(s.checkpoint.state.running, false); assert.equal(s.checkpoint.state.ready, false); assert.equal(s.checkpoint.world.state.started, true); assert.equal(s.owner.runtime.ready, false); assert.equal(s.owner.templateState.get(1)[0] & 1, 1); assert.equal(s.owner.objectState.loadingDepth, 1); assert.ok(s.files.read(s.file).length); assert.equal(s.owner.loaded, false); assert.throws(() => s.checkpoint.install(s.effects, { value: 0 }, s.files), /한 번/u);
    } finally { s.session.dispose(); }
    const lease = s.playerRecords.acquire(); lease.adoptCurrent(); lease.release();
});

test('파일 뒤 미션 요청은 실제 파일/Subscriber 효과만 남기고 World/checkpoint 완료로 세지 않는다', (t) => {
    const s = scene(t); let requests = 0;
    try {
        s.owner.core.bridgeState.mission = true; s.effects.fort.requestMission = () => { requests++; };
        assert.equal(s.checkpoint.install(s.effects, { value: 0 }, s.files), false); assert.equal(requests, 1); assert.equal(s.checkpoint.state.running, false); assert.equal(s.checkpoint.state.ready, false); assert.equal(s.checkpoint.world.state.started, false); assert.equal(s.owner.runtime.ready, false); assert.equal(s.owner.templateState.get(1)[0] & 1, 1); assert.equal(s.owner.loaded, false);
    } finally { s.session.dispose(); }
});

test('비영 startup 옵션의 실제 reader 누락은 뒤늦게 거부하고 이미 끝난 World/저장 및 닫힌 snapshot 범위를 보존한다', (t) => {
    const s = scene(t, 'new');
    try {
        s.config.set('startupStateCheck', 1); assert.throws(() => s.checkpoint.install(s.effects, { value: 0 }, s.files), /readSavedState/u); assert.equal(s.checkpoint.state.ready, false); assert.equal(s.checkpoint.state.running, false); assert.equal(s.checkpoint.world.state.ready, true); assert.equal(s.owner.runtime.ready, true); assert.equal(s.owner.templateState.get(1)[0] & 1, 0); assert.ok(s.files.existsReadable(s.file)); assert.equal(s.owner.loaded, false); assert.throws(() => s.owner.snapshotFortBody(1), /설치\/슬롯 계약/u);
    } finally { s.session.dispose(); }
    const lease = s.playerRecords.acquire(); lease.adoptCurrent(); lease.release();
});
