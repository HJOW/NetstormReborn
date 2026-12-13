// 실제 Client의 World 없는 메뉴에서 Kernel/원문 진단을 진행하고 설치된 World의 중복 실행을 거부한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { netstormEditorClientScene } from './netstorm-editor-client-support.mjs';
import { pollNetstormMenuConnectionHealth, pollNetstormNonBattleCompletion, runNetstormMenuBridgeDecay, runNetstormMenuKernelFrame } from '../../webpj/www/core/netstorm-menu-frame.js';
import { replayCppRuntimeMenuFrame } from '../tools/cpp-runtime-menu-frame.mjs';

test('World 없는 실제 메뉴도 등록된 Kernel 프로세스와 Player SID 진단을 실행한다', t => {
    const { app } = netstormEditorClientScene(t); let frames = 0, diagnostics = 0;
    app._clientKernel.add({ runFrame: () => { frames++; } }); // 기존 실제 슬롯 실행기에 관측 프로세스를 등록한다.
    const records = app._clientPlayers.records(), at = 180 + 0x7c, bytes = new DataView(records.buffer, records.byteOffset, records.byteLength);
    bytes.setUint32(at, (bytes.getUint32(at + 4, true) + 1) >>> 0, true); // 첫 신전 SID 쌍의 의도한 오류를 실제 진단에서 확인한다.
    const original = app._surfaceStorage.assertDisplay;
    app._surfaceStorage.assertDisplay = (expression, file, line) => { assert.equal(expression, 'p->firstTempleSid == p->debugFirstTempleSid'); assert.equal(file, '.\\Dais.cpp'); assert.equal(line, 0x69e); diagnostics++; };
    try {
        runNetstormMenuBridgeDecay(app); runNetstormMenuKernelFrame(app); assert.equal(frames, 1); assert.equal(diagnostics, 1); assert.equal(app._campaignWorld, null);
        app._campaignWorld = {}; pollNetstormNonBattleCompletion(app); assert.equal(diagnostics, 2); // 비전투 진단은 World의 유무와 독립적으로 같은 실제 Player를 읽는다.
    } finally { app._campaignWorld = null; app._surfaceStorage.assertDisplay = original; }
});

test('설치된 World를 메뉴 경로로 실행하거나 표시 장치 없는 앱을 재생하면 선행 효과 전에 거부한다', t => {
    const { app } = netstormEditorClientScene(t); let frames = 0; app._clientKernel.add({ runFrame: () => { frames++; } });
    app._campaignWorld = {};
    try { assert.throws(() => runNetstormMenuBridgeDecay(app), /수명 누락/u); assert.throws(() => runNetstormMenuKernelFrame(app), /수명 누락/u); assert.equal(frames, 0); }
    finally { app._campaignWorld = null; }
    assert.throws(() => replayCppRuntimeMenuFrame({}), /수명 누락/u);
});

test('일반 메뉴 감시는 실제 벽시각 한 번으로 heartbeat를 갱신하고 전투 중복은 선행 조회 전에 거부한다', t => {
    const { app } = netstormEditorClientScene(t), clock = app._gameClock, original = clock.wallSeconds, reads = [];
    clock.wallSeconds = function () { const value = original.call(this); reads.push(value); return value; };
    try {
        pollNetstormMenuConnectionHealth(app); assert.equal(reads.length, 1); assert.equal(app._clientConnectionActivity.heartbeatEnd().value, reads[0] + 1);
        app._surfaceStorage.ownerMode.battle = true;
        assert.throws(() => pollNetstormMenuConnectionHealth(app), /중복/u); assert.throws(() => pollNetstormNonBattleCompletion(app), /중복/u); assert.equal(reads.length, 1);
    } finally { clock.wallSeconds = original; app._surfaceStorage.ownerMode.battle = false; }
});
