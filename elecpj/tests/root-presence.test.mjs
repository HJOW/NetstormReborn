// 실제 로컬 IPC의 다른 owner 조회·worker 상태·stale 등록·실패·반납을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import os from 'node:os';
import path from 'node:path';
import {createRequire} from 'node:module';

// main의 실제 IPC 구현을 Node에서 그대로 사용한다.
const require = createRequire(import.meta.url), {RootPresence, findElectronRoot} = require('../main/root-presence.js');
// 검사에서 생성한 임시 루트와 자기 presence owner만 반납한다.
function scene(t) {
    const root = fs.mkdtempSync(path.join(os.tmpdir(), 'ns-rp-')), owners = []; // Unix socket 경로 제한도 만족하는 짧은 독립 루트다.
    t.after(async () => { for (const owner of owners) await owner.close(); if (path.dirname(root) !== path.resolve(os.tmpdir()) || !path.basename(root).startsWith('ns-rp-')) throw new Error('존재 IPC 검사 반납 범위'); fs.rmSync(root, {recursive:true}); }); // 실제 생성한 owner·루트만 정리한다.
    return {root, open:async (active) => { const owner = new RootPresence(root, active); owners.push(owner); await owner.open(); return owner; }};
}

test('조회는 IO 생성 없이 부재를 반환하고 실제 owner의 현재 worker 상태만 읽는다', async (t) => {
    const s = scene(t); assert.equal(await findElectronRoot(s.root), false); assert.deepEqual(fs.readdirSync(s.root), []);
    let active = false; // 준비 전/실행/자체 exit의 실제 조회 장치 상태다.
    const owner = await s.open(() => active); // 별도 조회 객체가 같은 실제 endpoint를 사용한다.
    assert.equal(await findElectronRoot(s.root), false); active = true; assert.equal(await findElectronRoot(s.root), true); active = false; assert.equal(await findElectronRoot(s.root), false);
    await owner.close(); assert.equal(await findElectronRoot(s.root), false); assert.deepEqual(fs.readdirSync(path.join(s.root, 'Server')), []);
});

test('두 실행본의 독립 endpoint와 반납은 다른 실행본의 실제 존재를 지우지 않는다', async (t) => {
    const s = scene(t), first = await s.open(() => true), second = await s.open(() => true); // 각각 실제 로컬 IPC listener를 연다.
    assert.equal(await findElectronRoot(s.root), true); await first.close(); assert.equal(await findElectronRoot(s.root), true); await second.close(); assert.equal(await findElectronRoot(s.root), false);
});

test('같은 사용자 폴더의 junction/별칭으로 조회해도 실제 내장 worker를 찾는다', async (t) => {
    const s = scene(t), owner = await s.open(() => true), alias = path.join(s.root, 'alias'); // 물리 사용자 폴더 하나의 다른 접근 경로다.
    fs.symlinkSync(s.root, alias, process.platform === 'win32' ? 'junction' : 'dir');
    try { assert.equal(await findElectronRoot(alias), true); }
    finally { fs.unlinkSync(alias); await owner.close(); }
});

test('등록 파일만 있으면 서버로 세지 않고 잘못된 등록·링크 이탈은 오류로 보존한다', async (t) => {
    const s = scene(t), owner = await s.open(() => false), root = path.join(s.root, 'Server', 'Presence'), stale = path.join(root, '0'.repeat(32)); // 실제 endpoint 없는 등록을 만든다.
    fs.writeFileSync(stale, '');
    if (process.platform === 'win32') { assert.equal(await findElectronRoot(s.root), false); assert.equal(fs.existsSync(stale), true); fs.writeFileSync(stale, 'unexpected'); }
    await assert.rejects(findElectronRoot(s.root), /등록 형식/u); fs.unlinkSync(stale); await owner.close();
    fs.symlinkSync(os.tmpdir(), path.join(s.root, 'Server', 'Presence'), process.platform === 'win32' ? 'junction' : 'dir');
    await assert.rejects(findElectronRoot(s.root), /루트를 벗어/u); fs.unlinkSync(path.join(s.root, 'Server', 'Presence'));
});

test('listen 준비와 동시에 반납해도 늦게 열린 endpoint를 남기지 않는다', async (t) => {
    const s = scene(t), owner = new RootPresence(s.root, () => true), opening = owner.open(), closing = owner.close(); // 비동기 OS 준비 중 취소를 재현한다.
    await assert.rejects(opening, /준비 중 반납/u); await closing; assert.equal(await findElectronRoot(s.root), false);
});

test('실제 worker 조회 장치의 오류는 서버 부재 응답이 되지 않는다', async (t) => {
    const s = scene(t), errors = [], owner = new RootPresence(s.root, () => { throw new Error('worker 조회 실패'); }, (error) => errors.push(error)); // 오류를 내는 실제 endpoint를 연다.
    try { await owner.open(); await assert.rejects(findElectronRoot(s.root), /응답/u); assert.equal(errors[0].message, 'worker 조회 실패'); }
    finally { await owner.close(); }
});
