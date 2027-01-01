// Session 없이 실제 Client 전역·Config·Template·CRT·보호 파일로 등록 동기화를 확인한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import os from 'node:os';
import { createRequire } from 'node:module';
import { makeSubscriberClientServices, synchronizeClientRegisteredSubscriber } from '../../webpj/www/editor/fort-subscriber-client.js';
import { ClientSubscriberGlobals } from '../../webpj/www/core/client-subscriber-globals.js';
import { ClientGameplayGlobals } from '../../webpj/www/core/client-gameplay-globals.js';
import { ClientRandomGlobals } from '../../webpj/www/core/random.js';
import { RawSurfaceStorage } from '../../webpj/www/core/raw-surface-storage.js';
import { CampaignTemplateStorage } from '../../webpj/www/core/campaign-template-storage.js';
import { GameData } from '../../webpj/www/assets/game-data.js';
import { DATA_ROOT, readDataMap } from '../../webpj/tests/helpers.mjs';
import { configParseLong } from '../../webpj/www/assets/config.js';

// 주 프로세스의 파일 장치만 Node를 사용한다.
const { EditorFiles } = createRequire(import.meta.url)('../main/editor-files.js');
// 등록의 실제 Config.Get/Set/치환/스크립트 대입을 같은 입력 파일로 검증한다.
const manifest = JSON.parse(fs.readFileSync(path.join(DATA_ROOT, 'manifest.json'), 'utf8')), files = readDataMap(manifest.files.filter((entry) => entry.bundle === 'menu').map((entry) => entry.path));
// 원본 BYTE 경로와 실제 섹션의 독립 관측이다.
const rawName = (value) => Buffer.from(value, 'utf8').toString('latin1');
// 지정 위치에 DWORD를 리틀 엔디언으로 쓰는 검사 도구이다.
const put = (bytes, at, value) => new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).setUint32(at, value, true);
// 패킷에서 구독자 ID와 이름을 읽어 내는 함수이다.
function subscriber(bytes) { const length = bytes.readUInt16LE(2), raw = bytes.subarray(4, 2 + length); return { id: raw.readUInt32LE(0), name: raw.subarray(6, 6 + raw.readUInt16LE(4)).toString('latin1') }; }

// 사용 후 자기 임시 leaf만 정리하며 실제 원본/사용자 파일은 수정하지 않는다. Session/World는 생성하지 않는다.
function environment(t, install = true) {
    const parent = path.resolve(os.tmpdir()), root = fs.mkdtempSync(path.join(parent, 'netstorm-client-subscriber-')), work = new EditorFiles(root), file = work.resolvePath('한글 등록.fort'), original = fs.readFileSync(new URL('../../assets/original-maps/d/TEST01.fort', import.meta.url));
    t.after(() => { assert.equal(path.dirname(root), parent); assert.ok(path.basename(root).startsWith('netstorm-client-subscriber-')); fs.rmSync(root, { recursive: true }); });
    const subscribers = new ClientSubscriberGlobals(), gameplay = new ClientGameplayGlobals(subscribers), random = new ClientRandomGlobals(), surface = new RawSurfaceStorage(Array.from({ length: 188 }, () => ({})), Array.from({ length: 188 }, () => ({ codes: [] })), Array(188).fill(null), { authority: gameplay.authority(), gameAux: gameplay.gameAux() }), configuration = GameData.build({ files, language: 'english' }), storage = new CampaignTemplateStorage();
    surface.ownerMode.fort = true; surface.links.mission = false; gameplay.player.templateOwner = 1; gameplay.player.battleOwner = 1; subscribers.handle().set(Buffer.from('CurrentName\0')); configuration.set('readOnlyForts', '0');
    const diagnostics = []; surface.assertDisplay = (expression, source, line) => diagnostics.push({ expression, source, line });
    const client = { gameplay, subscribers, random, surface, configuration, readOnlyForts: () => configParseLong(configuration.get('readOnlyForts') ?? '0'), unixSeconds: () => { throw new Error('미선택 time'); }, clock: () => { throw new Error('미선택 clock'); }, diagnosticLog: () => { throw new Error('미선택 log'); } };
    if (install) { work.prepare(file, original); storage.installFile(1, { sections: [] }, original, rawName(file)); }
    return { client, storage, work, file, original, diagnostics, hidden: new Uint8Array(9) };
}

test('실제 같은 Client/Template/Config로 알려진 ID를 저장하고 이름 대입/제목/CRT를 선택하지 않는다', (t) => {
    const env = environment(t), before = env.client.configuration.get('fort.mySubHandle'), crt = env.client.random.crt.state; let writers = 0;
    assert.equal(env.client.surface.authority, env.client.gameplay.authority()); assert.equal(env.client.surface.gameAux, env.client.gameplay.gameAux());
    synchronizeClientRegisteredSubscriber(env.client, env.storage, 0x12345678, env.hidden, () => { writers++; return env.work.writer(); });
    assert.equal(env.client.subscribers.mySubscriber().value, 0x12345678); assert.deepEqual(subscriber(env.work.read(env.file)), { id: 0x12345678, name: 'CurrentName' }); assert.equal(env.client.configuration.get('fort.mySubHandle'), before); assert.equal(env.client.random.crt.state, crt); assert.equal(env.client.random.subscriberIdInitialized, 0); assert.equal(writers, 2); assert.deepEqual(env.diagnostics, []);
});

test('현재 Config.ReadInt 변경 없음은 같은 실제 CRT를 소비하고 원문 오탈자 키에 쓰며 캡처 파일 ID를 보존한다', (t) => {
    const env = environment(t); env.client.configuration.set('registeredSubId', '4294967295'); env.client.random.crt.setState(1); env.client.random.subscriberIdInitialized = 1;
    synchronizeClientRegisteredSubscriber(env.client, env.storage, 0xffffffff, env.hidden, () => env.work.writer());
    assert.equal(env.client.subscribers.mySubscriber().value, 87625992); assert.equal(env.client.random.crt.state, 75413397); assert.equal(env.client.random.subscriberIdInitialized, 1); assert.equal(env.client.configuration.get('registerdSubId'), '87625992'); assert.equal(env.client.configuration.get('registeredSubId'), '4294967295'); assert.equal(subscriber(env.work.read(env.file)).id, 0xffffffff);
});

test('manager/fort·isMine/preventSave·설정/숨김 관문은 실제 파일 장치 선택을 늦추고 메모리 부분 효과를 남긴다', (t) => {
    const absent = environment(t, false); absent.client.surface.ownerMode.fort = false; synchronizeClientRegisteredSubscriber(absent.client, absent.storage, 9, absent.hidden, undefined); assert.equal(absent.client.subscribers.mySubscriber().value, 0xffffffff);
    for (const gate of ['fort', 'mine', 'prevent', 'readonly', 'hidden']) { // 각 자연 관문을 같은 실제 장기 저장소로 독립 확인한다.
        const env = environment(t); if (gate === 'fort') env.client.surface.ownerMode.fort = false; if (gate === 'mine') put(env.storage.headers(), 28, 1); if (gate === 'prevent') put(env.storage.headers(), 36, 1); if (gate === 'readonly') env.client.configuration.set('readOnlyForts', '1'); if (gate === 'hidden') env.hidden[1] = 1;
        synchronizeClientRegisteredSubscriber(env.client, env.storage, 55, env.hidden, undefined); assert.deepEqual(env.work.read(env.file), env.original); assert.equal(env.client.subscribers.mySubscriber().value, gate === 'fort' ? 0xffffffff : 55);
        if (gate !== 'fort') assert.equal(env.storage.readSubscriberName(1), 'CurrentName');
    }
});

test('등록 ReadInt는 Config.Get 뒤 현재 ID를 비교하고 파일 오류 뒤 메모리 변경/다음 저장을 보존한다', (t) => {
    const env = environment(t), target = { subscriber: 0xffffffff }, originalGet = env.client.configuration.get.bind(env.client.configuration);
    env.client.configuration.get = (key) => { if (key === 'registeredSubId') { target.subscriber = 7; return '7'; } return originalGet(key); };
    assert.equal(makeSubscriberClientServices(env.client).readRegistered('registeredSubId', target), false); assert.equal(target.subscriber, 7);
    let calls = 0; assert.throws(() => synchronizeClientRegisteredSubscriber(env.client, env.storage, 61, env.hidden, () => { calls++; return { permissions: () => {}, write: () => { throw new Error('write-stop'); } }; }), /write-stop/u);
    assert.equal(calls, 2); assert.equal(env.client.subscribers.mySubscriber().value, 61); assert.equal(env.storage.readSubscriberName(1), 'CurrentName'); assert.deepEqual(env.work.read(env.file), env.original);
    synchronizeClientRegisteredSubscriber(env.client, env.storage, 62, env.hidden, () => env.work.writer()); assert.equal(subscriber(env.work.read(env.file)).id, 62);
});
