// 편집기의 기존 아이스 타워 삭제만 섬 정리 플래그를 추가하는 입력 계약을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { InputCode } from '../../webpj/www/core/input-queue.js';
import { editorIceDeleteInput } from '../../webpj/www/editor/ice-tower-delete-input.js';

// 같은 SID 풀·현재 타워 역할·표면과 실제 입력 순서 관찰 장치를 만든다.
function scene() {
    const slots = Array.from({ length: 4 }, () => new Uint8Array(50)), raw = slots[1], data = new DataView(raw.buffer);
    data.setUint32(0, 0x50e940, true); data.setFloat32(14, 10, true); data.setFloat32(18, 20, true); raw[10] = 147; slots[2][10] = 157;
    const calls = [], core = { pool: { capacity: slots.length, physical: sid => slots[sid] }, hash: { cell: (layer, x, y) => { calls.push(['cell', layer, x, y]); return 2; } }, bridgeState: { noIslandType: 157 } };
    const session = { loaded: true, core: () => core, world: () => ({ destroy: (sid, flags) => calls.push(['destroy', sid, flags]) }), commandObject: (sid, code) => calls.push(['original', sid, code]) };
    const world = { session: () => session }, app = { _campaignWorld: world, _clientGameplay: { world: { editor: 1 } }, _surfaceStorage: { gameAux: { rainBlockerType: 147 } }, _clientGuide: { current: () => null }, _clientGump: { input: () => ({ route: () => false }) } };
    return { slots, raw, data, calls, core, session, world, app, event: { code: 0x03000015, x: 0, y: 1 } };
}

test('편집기의 NoIsland 위 정상 완성 타워만 원본 섬 정리 플래그를 받는다', () => {
    const s = scene(); const command = editorIceDeleteInput(s.app, s.event); assert.equal(typeof command, 'function'); command();
    assert.deepEqual(s.calls, [['cell', 0, 10, 20], ['destroy', 1, 0x08000000]]);
    const edge = scene(); edge.data.setFloat32(14, -0.5, true); editorIceDeleteInput(edge.app, edge.event)();
    assert.equal(edge.calls[0][0], 'cell'); assert.equal(edge.calls[0][2], 0); assert.deepEqual(edge.calls.at(-1), ['destroy', 1, 0x08000000]);
});

test('다른 표면·TYPE·가상 표·건설 상태는 원래 공통 객체 명령으로 보낸다', () => {
    // 각 입력은 별도 풀을 사용해 앞 사례의 변경이 뒤 사례에 남지 않는다.
    for (const change of [s => { s.slots[2][10] = 97; }, s => { s.raw[10] = 148; }, s => { s.data.setUint32(0, 0x501dd0, true); }, s => { s.raw[40] = 1; }, s => { s.data.setFloat32(14, -1, true); }]) {
        const s = scene(); change(s); editorIceDeleteInput(s.app, s.event)(); assert.deepEqual(s.calls.at(-1), ['original', 1, s.event.code]); assert.ok(!s.calls.some(call => call[0] === 'destroy'));
    }
});

test('일반 게임·다른 명령·Guide/Gump 우선·키 뗌·대상 0은 기존 입력 순서를 지킨다', () => {
    const normal = scene(); normal.app._clientGameplay.world.editor = 0; assert.equal(editorIceDeleteInput(normal.app, normal.event), null);
    const other = scene(); assert.equal(editorIceDeleteInput(other.app, { ...other.event, code: 0x030000af }), null);
    const consumed = scene(); consumed.app._clientGump.input = () => ({ route: () => true }); editorIceDeleteInput(consumed.app, consumed.event)(); assert.deepEqual(consumed.calls, []);
    const release = scene(); editorIceDeleteInput(release.app, { ...release.event, code: release.event.code | InputCode.release })(); assert.deepEqual(release.calls, []);
    const empty = scene(); editorIceDeleteInput(empty.app, { ...empty.event, y: 0 })(); assert.deepEqual(empty.calls, []);
});
