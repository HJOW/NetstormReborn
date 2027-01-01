// 같은 실제 앱/Session의 Subscriber 설정·파일 writer·Notify와 선택되지 않은 관문을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { netstormEditorInstallScene } from './netstorm-editor-install-support.mjs';
import { makeNetstormEditorUi } from '../../webpj/www/editor/netstorm-editor-ui.js';
import { changeSessionFortSubscriber } from '../../webpj/www/editor/session-fort-subscriber-change.js';
import { cleanupNetstormStateWorld } from '../../webpj/www/core/netstorm-state-world.js';
import { campaignOwners } from '../../webpj/tests/campaign-session-support.mjs';

// 실제 handle의 첫 NUL 앞을 표시한다. Player 이름이나 Config를 대신 읽지 않는다.
const text = (bytes) => Buffer.from(bytes.subarray(0, bytes.indexOf(0))).toString('latin1');
// 실제 Subscriber section의 원시 저장 바이트를 읽는다. 제품 writer로 기대값을 만들지 않는다.
function subscriberBytes(owner, slot) {
    const storage = owner.templateStorage, stream = storage.selectSection(slot, 'Subscriber', false); // 읽기 stream은 실제 같은 manager에서 선택한다.
    let result;
    storage.accessSection(stream, (fields, memory) => {
        const view = new DataView(fields.buffer, fields.byteOffset, fields.byteLength); // 예약 용량 대신 MemStream +8의 실제 end까지만 저장 내용으로 읽는다.
        result = Uint8Array.from(memory.buffer(view.getUint32(0, true)).subarray(0, view.getUint32(8, true)));
    });
    return result;
}

test('현재 Session Subscriber는 실제 Config/제목·같은 manager 파일·Notify에 쓰고 World/State/난수를 보존한다', (t) => {
    const s = netstormEditorInstallScene(t, 'TEST01'), { app, owner } = s, ui = makeNetstormEditorUi(app, owner, s.install.checkpoint); // 실제 보호 작업본과 Native Client를 설치한다.
    try {
        ui.preparePrefix(); assert.equal(s.install.install(), true);
        const world = app._campaignWorld, records = app._clientPlayers.records(), random = app._clientRandom, beforeRandom = [random.crt.state, random.game.state], sourceFile = path.join(s.sourceRoot, 'd/TEST01.fort'), beforeSource = fs.readFileSync(sourceFile); // 논리 source는 작업본도 읽으므로 실제 설치 원본 경로를 별도로 비교한다.
        const workFile = path.join(s.workRoot, 'd', fs.readdirSync(path.join(s.workRoot, 'd')).find((name) => name.toLowerCase() === 'test01.fort')), beforeWork = fs.readFileSync(workFile); // 실제 Notify의 사용자 파일 쓰기도 관측한다.
        assert.deepEqual(beforeSource, s.original);
        const blocks = app._clientLocal.state(), beforeBlocks = [blocks.old, blocks.phase, blocks.immediate, blocks.current, blocks.next].map((block) => block.slice()); // 전체 Native 물리를 보존한다.
        const title = owner.services.install.refreshWindowTitle; let titles = 0;
        owner.services.install.refreshWindowTitle = () => { titles++; title(); };
        changeSessionFortSubscriber(owner, 1, Buffer.from('Champion\0'));
        assert.equal(owner.globals.mySubscriber, 1); assert.equal(text(owner.handle), 'Champion'); assert.equal(app._gameData.get('fort.mySubHandle'), 'Champion'); assert.equal(titles, 1);
        assert.deepEqual(subscriberBytes(owner, 1), Uint8Array.from([1, 0, 0, 0, 8, 0, ...Buffer.from('Champion')]));
        assert.notDeepEqual(fs.readFileSync(workFile), beforeWork); assert.equal(fs.readFileSync(workFile).includes(Buffer.from('Champion')), true);
        owner.core.ownerMode.fort = false; changeSessionFortSubscriber(owner, 99, Buffer.from('Blocked\0')); assert.equal(owner.globals.mySubscriber, 1); assert.equal(text(owner.handle), 'Champion'); owner.core.ownerMode.fort = true;
        changeSessionFortSubscriber(owner, 17, null); assert.equal(owner.globals.mySubscriber, 17); assert.equal(text(owner.handle), 'Champion'); assert.equal(titles, 1);
        assert.deepEqual(subscriberBytes(owner, 1), Uint8Array.from([17, 0, 0, 0, 8, 0, ...Buffer.from('Champion')]));
        const configure = owner.services.install.setConfig, savedBeforeFailure = fs.readFileSync(workFile); owner.services.install.setConfig = () => { throw new Error('config-stop'); }; // 실제 선택 경계의 실패 뒤 ID/파일은 진행하지 않는다.
        assert.throws(() => changeSessionFortSubscriber(owner, 55, Buffer.from('Stopped\0')), /config-stop/u); assert.equal(text(owner.handle), 'Stopped'); assert.equal(owner.globals.mySubscriber, 17); assert.equal(titles, 1); owner.services.install.setConfig = configure;
        assert.equal(app._campaignWorld, world); assert.equal(app._clientPlayers.records(), records); assert.equal(owner.loaded, false); assert.deepEqual([random.crt.state, random.game.state], beforeRandom);
        assert.deepEqual([blocks.old, blocks.phase, blocks.immediate, blocks.current, blocks.next], beforeBlocks); assert.deepEqual(fs.readFileSync(sourceFile), beforeSource); assert.deepEqual(fs.readFileSync(workFile), savedBeforeFailure);
    } finally { cleanupNetstormStateWorld(app, 0); }
});

test('현재 Session Subscriber는 manager/fort가 막으면 외부 설정·제목 장치를 요구하지 않는다', () => {
    const owner = campaignOwners(), handle = owner.handle.slice(), my = owner.globals.mySubscriber; // 실제 생성자 장면의 아직 없는 Template manager다.
    try {
        owner.playerState.templateOwner = 8; owner.services.install = {};
        changeSessionFortSubscriber(owner, 1, Buffer.from('Unused\0')); assert.deepEqual(owner.handle, handle); assert.equal(owner.globals.mySubscriber, my);
        owner.templateStorage.install(8, { sections: Array.from({ length: 35 }, () => new Uint8Array(0)) }, 'sample.fort'); owner.core.ownerMode.fort = false;
        changeSessionFortSubscriber(owner, 2, Buffer.from('Unused\0')); assert.deepEqual(owner.handle, handle); assert.equal(owner.globals.mySubscriber, my);
        owner.playerState.templateOwner = 9; assert.throws(() => changeSessionFortSubscriber(owner, 3, null), /Template9/u);
    } finally { owner.dispose(); }
});
