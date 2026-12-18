// cpppj 객체 덤프/프로세스 요약(Ctrl+Shift+F7)을 실제 일반 Fort World에서 만든다(2026-12-18 E2804).
import assert from 'node:assert/strict';
import test from 'node:test';
import { multiplayerFortScene, acceptPlayerName } from './netstorm-multiplayer-connect-support.mjs';
import { collectObjectDump, dumpClientDiagnostics } from '../src/platform/diagnostic-dump.js';

test('현재 World의 객체는 squids.txt에, 프로세스는 procSumm.txt에 쓰고 진단 전역을 되돌린다', async (t) => {
    const s = multiplayerFortScene(t), { app } = s;
    try {
        app._gameData.set('registeredSubId', 12345); app._gameData.set('lastMultiplayerFort', 'GeneralStart');
        app._runScriptCommand({ name: 'Connect', argument: '0' }); app.platform.extensions.invoke('input.frame', () => assert.fail('실제 입력'), app); s.poll(); acceptPlayerName(app, 'DumpOwner');
        const trace = app._clientTrace, level = trace.log.level, suppress = trace.suppress;
        const text = collectObjectDump(app);
        assert.ok(text.length > 0); assert.ok(!text.includes('~'));
        assert.equal(trace.log.level, level); assert.equal(trace.suppress, suppress);
        const files = new Map();
        dumpClientDiagnostics(app, (name, body) => files.set(name, body));
        assert.deepEqual([...files.keys()], ['squids.txt', 'procSumm.txt']);
    } finally { await s.finish(); }
});
