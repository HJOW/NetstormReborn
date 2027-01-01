// 실제 Editor node의 약한 Source 경로·App 종료 순서·대기 배송 수명을 검사한다.
import assert from 'node:assert/strict';
import test from 'node:test';
import { spawnSync } from 'node:child_process';
import { ClientPacketSources, WeakNativeBattleSource, clientPacketSources } from '../../webpj/www/editor/client-packet-sources.js';
import { EditorLocalTransport } from '../../webpj/www/editor/editor-local-transport.js';
import { RawConnectionRegistry } from '../../webpj/www/core/raw-connection-registry.js';
import { PacketConnection } from '../../webpj/www/core/raw-packet-dispatch.js';

// 아직 열지 않은 실제 Editor를 만든다. 선택되지 않는 외부 기록/시계 장치는 고정 입력만 제공한다.
function editor(registry = new RawConnectionRegistry()) { return new EditorLocalTransport(new Uint8Array(1620), { value: true }, { now: () => 1, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} }, registry); }
// Source는 마지막까지 실제 listener/node를 명시 정리한다.
function close(source) { source.closeOwnedConnections(); source.closeListener(); source.dispose(); }

test('Client 연결표의 같은 Source 장부는 실제 node 주소만 선택하고 공개가 장치를 열지 않는다', () => {
    const registry = new RawConnectionRegistry(), sources = clientPacketSources(registry), first = editor(registry), second = editor();
    try {
        assert.equal(clientPacketSources(registry), sources); assert.notEqual(clientPacketSources(second.registry), sources); assert.throws(() => clientPacketSources({}), /실제 Client 연결표/); assert.throws(() => sources.publishEditor({ ownsConnection: () => true }), /실제 Editor Source/);
        assert.equal(sources.resolve(first.client), null); sources.publishEditor(first); assert.equal(first.clientAlive, false); assert.equal(first.listenerAlive, false);
        const selected = sources.resolve(first.client); assert.equal(selected.device, first); assert.equal(selected.network.editor, first); assert.equal(selected.meta, null); assert.deepEqual(Object.values(selected.network).filter(Boolean), [first]);
        const wrong = new PacketConnection(); wrong.id = first.client.id; assert.equal(sources.resolve(wrong), null); assert.equal(sources.resolve(second.client), null); assert.equal(sources.resolve(first.listener).device, first);
        first.open(6799); first.closeOwnedConnections(); assert.equal(sources.resolve(first.client).device, first);
    } finally { close(first); close(second); }
});

test('대기 Source는 그릇 변경과 다음 공개에 관계없이 원래 실제 device를 weak로 기억한다', () => {
    const sources = new ClientPacketSources(), first = editor(), second = editor();
    try {
        sources.publishEditor(first); const selected = sources.resolve(first.client), pending = new WeakNativeBattleSource(selected);
        selected.network.editor = second; selected.device = second; sources.publishEditor(second);
        const locked = pending.lock(); assert.equal(locked.device, first); assert.equal(locked.network.editor, first); assert.equal(locked.meta, null); locked.network.editor = second; assert.equal(pending.lock().network.editor, first);
        assert.deepEqual(new WeakNativeBattleSource({ network: {}, device: null }).lock(), { network: { tcp: null, udp: null, lifetime: null, composite: null, editor: null }, meta: null, device: null });
    } finally { close(first); close(second); }
});

test('App 최종 종료는 같은 실제 Node를 먼저 닫고 모든 listener를 마무리한 뒤 경로를 지운다', () => {
    const sources = new ClientPacketSources(), first = editor(), second = editor(), events = [];
    try {
        first.open(6799); second.open(6800); sources.publishEditor(first); sources.publishEditor(second);
        // 실제 close 본체를 감싸 listener와 경로의 관측 순서만 기록한다.
        for (const [name, source] of [['first', first], ['second', second]]) {
            const original = source.closeListener.bind(source); source.closeListener = () => { assert.equal(first.clientAlive, false); assert.equal(second.clientAlive, false); assert.ok(sources.resolve(first.client)); events.push(name); original(); };
        }
        sources.shutdown(() => { assert.equal(first.listenerAlive, true); assert.equal(second.listenerAlive, true); events.push('nodes'); first.registry.closeAll(); second.registry.closeAll(); });
        assert.deepEqual(events, ['nodes', 'first', 'second']); assert.equal(first.listenerAlive, false); assert.equal(second.listenerAlive, false); assert.equal(sources.resolve(first.client), null); assert.equal(sources.resolve(second.client), null);
        // 관측 wrapper는 이미 종료한 경로를 검사하므로 종료 후 명시 정리는 원래 메서드로 돌린다.
        delete first.closeListener; delete second.closeListener;
    } finally { delete first.closeListener; delete second.closeListener; close(first); close(second); }
});

test('App 종료 중단은 장부를 보존하고 종료 진입 snapshot은 중간에 새로 공개한 Source를 닫지 않는다', () => {
    const sources = new ClientPacketSources(), first = editor(), second = editor();
    try {
        first.open(6799); second.open(6800); sources.publishEditor(first);
        assert.throws(() => sources.shutdown(null), /최종 Node/); assert.throws(() => sources.shutdown(() => { throw new Error('Node 중단'); }), /Node 중단/); assert.equal(first.listenerAlive, true); assert.ok(sources.resolve(first.client));
        sources.shutdown(() => { first.registry.closeAll(); sources.publishEditor(second); });
        assert.equal(first.listenerAlive, false); assert.equal(second.listenerAlive, true); assert.equal(second.clientAlive, true); assert.equal(sources.resolve(second.client), null);
    } finally { close(first); close(second); }
});

test('같은 실제 Source의 중복 공개는 원문 경로별 종료 호출을 보존하고 실패 뒤 재시도할 수 있다', () => {
    const sources = new ClientPacketSources(), source = editor(); let calls = 0; const original = source.closeListener.bind(source);
    try {
        sources.publishEditor(source); sources.publishEditor(source);
        source.closeListener = () => { calls += 1; if (calls === 1) throw new Error('listener 중단'); original(); };
        assert.throws(() => sources.shutdown(() => {}), /listener 중단/); assert.ok(sources.resolve(source.client)); sources.shutdown(() => {}); assert.equal(calls, 3); assert.equal(sources.resolve(source.client), null);
        delete source.closeListener;
    } finally { close(source); }
});

test('실제 GC 뒤 대기/Client 경로는 Source를 강하게 보유하지 않고 빈 배송값을 돌려준다', () => {
    // 별도 Node 콘솔은 GC 지원만 켜고 창/게임/외부 네트워크를 열지 않는다.
    const script = `
        const { ClientPacketSources, WeakNativeBattleSource } = await import(${JSON.stringify(new URL('../../webpj/www/editor/client-packet-sources.js', import.meta.url).href)});
        const { EditorLocalTransport } = await import(${JSON.stringify(new URL('../../webpj/www/editor/editor-local-transport.js', import.meta.url).href)});
        const routes = new ClientPacketSources(); let source = new EditorLocalTransport(new Uint8Array(1620), true, { now: () => 1, record: () => {}, terminate: () => {}, close: () => {}, release: () => {} });
        routes.publishEditor(source); const pending = new WeakNativeBattleSource(routes.resolve(source.client)); source = null;
        // WeakRef의 현재 job 보유를 끝낸 뒤 실제 GC와 다음 job에서 만료를 확인한다.
        for (let attempt = 0; attempt < 40; attempt += 1) { await new Promise(setImmediate); global.gc(); await new Promise(setImmediate); if (!pending.lock().device) break; }
        if (pending.lock().device) throw new Error('실제 Source가 weak 경로에 잔류');
        routes.shutdown(() => {}); process.stdout.write('expired');
    `;
    const result = spawnSync(process.execPath, ['--expose-gc', '--input-type=module', '-e', script], { encoding: 'utf8', timeout: 30000 });
    assert.equal(result.status, 0, result.stderr); assert.equal(result.stdout, 'expired');
});
