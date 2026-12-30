// cpppj가 options.cfg에서 읽는 LAN 키(게임·대기실 포트, 서버 주소)를 elecpj가 같은 파일에서 읽고 쓰는지 검사한다. (2026-12-22 EL-9-40)
import test from 'node:test';
import assert from 'node:assert/strict';
import * as codec from '../src/host/options-codec.js';
import { CONFIG_SIGNATURE } from '../../webpj/www/assets/config.js';
import { createNetworkClientExtensions } from '../src/platform/network-client.js';

// 코덱의 인코더에 의존하지 않는 고정 XOR 입력이다. (2026-12-22 EL-9-40)
const nativeBytes = (text) => { const key = Buffer.from('mydoghasfleas'); return Uint8Array.from(Buffer.from(text, 'utf8'), (byte, index) => byte ^ key[index % key.length]); };
// options.cfg 바이트를 코덱으로 읽어 netstorm.lan 항목의 값 객체를 돌려준다.
const read = (bytes) => JSON.parse(codec.readOptions(bytes, 'netstorm.lan')).values;

test('LAN 키를 읽고 범위 밖 포트와 빈 주소는 뺀다', () => {
    assert.deepEqual(read(nativeBytes(CONFIG_SIGNATURE + '\r\ngameServerPort=6798\r\nlanLobbyPort=7000\r\nlanServerAddress=10.0.0.5\r\n')), { gameServerPort: 6798, lanLobbyPort: 7000, lanServerAddress: '10.0.0.5' });
    assert.deepEqual(read(nativeBytes(CONFIG_SIGNATURE + '\r\ngameServerPort=0\r\nlanLobbyPort=70000\r\nlanServerAddress=\r\n')), {});
    assert.deepEqual(read(null), {});
});

test('서버 주소만 쓰고 다른 키는 보존한다', () => {
    const before = nativeBytes(CONFIG_SIGNATURE + '\r\ngameServerPort=6798\r\nfsr1=1\r\n');
    const after = codec.writeOptions(before, 'netstorm.lan', JSON.stringify({ version: 1, values: { lanServerAddress: '192.168.0.2' } }));
    assert.deepEqual(read(after), { gameServerPort: 6798, lanServerAddress: '192.168.0.2' });
    assert.equal(codec.readUpscaleOption(after), true);
    // 포트 쓰기와 줄바꿈이 든 주소는 거부한다.
    for (const values of [{ gameServerPort: 1 }, { lanServerAddress: 'a\nb' }]) assert.throws(() => codec.writeOptions(before, 'netstorm.lan', JSON.stringify({ version: 1, values })));
});

test('첫 Client 준비 전에 저장한 LAN 값을 현재 설정과 게임 포트에 반영하고 주소를 저장한다', () => {
    const stored = [], settings = new Map(), port = { value: 6799 };
    const host = { lan: { open() {} }, rootServers: { load() {}, save() {} }, packetRecord: { open() {}, write() {}, close() {} }, storage: { getItem: (key) => key === 'netstorm.lan' ? JSON.stringify({ version: 1, values: { gameServerPort: 6798, lanServerAddress: '10.1.1.1' } }) : null, setItem: (...pair) => stored.push(pair) } };
    const app = { _gameData: { setInt: (name, value) => settings.set(name, value), set: (name, value) => settings.set(name, value) }, _clientGameplay: { gameServerPort: () => port } };
    const extensions = createNetworkClientExtensions(host);
    // Client 생성자는 이 최소 대역으로 만들 수 없으므로 그 앞의 설정 반영만 본다.
    assert.throws(() => extensions['client.ready'](app));
    assert.equal(port.value, 6798);
    assert.deepEqual([...settings], [['gameServerPort', 6798], ['lanServerAddress', '10.1.1.1']]);
    extensions['lan.saveServerAddress'](app, '10.2.2.2');
    assert.deepEqual(stored, [['netstorm.lan', JSON.stringify({ version: 1, values: { lanServerAddress: '10.2.2.2' } })]]);
});
