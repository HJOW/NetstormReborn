// 공통 미션 입력에서 선택적 재생 호스트와 기존 F7 동작의 순서를 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { Netstorm } from '../www/netstorm.js';
import { InputCode, InputQueue } from '../www/core/input-queue.js';

// 가상의 포인터·Gump만 제공하고 실제 Netstorm 입력 큐와 분배 함수를 사용한다.
function scene(extension = null) {
    const events = [], extensions = extension ? { 'input.buildReplayKey': extension } : {};
    const app = new Netstorm({ platform: { extensions } }); app._clientInputQueue = new InputQueue();
    app._campaignWorld = { session: () => ({ cursorDropSettings: () => ({ lockDepth: 0 }) }), inputMode: () => 0 };
    app._clientGuide = null; app._campaignUserInput = { updateCursor: () => {}, event: () => {} };
    app._clientGump = { notifyPointer: () => ({ overlay: 1 }), input: () => ({ route: () => false }) };
    app._mainMenu = { dialog: null }; app._applyPendingViewSpot = () => {}; app._prepareClientPointer = () => ({});
    app._campaignCameraDevice = () => ({ pollEdgeScroll: () => {}, pollCameraPan: () => false });
    app._campaignInputDialogOpen = () => false; app._campaignChatInputActive = () => false;
    app._viewKeyGlobals = () => ({}); app._viewKeyHooks = () => ({ paused: () => false, useBanners: () => 0, writeBanners: value => events.push(['banner', value]) });
    app._saveScreenshot = () => events.push(['capture']); app._openTell = section => events.push(['tell', section]);
    return { app, events };
}

// 실제 큐는 확장 분기, 기존 배너, Shift 스크린샷을 각각 한 번만 소비한다.
test('미션 F7은 선택된 호스트만 먼저 소비하고 기본 웹 동작을 보존한다', () => {
    const calls = [], selected = scene((_app, event) => { calls.push(event.code); return Boolean(event.code & InputCode.control); });
    selected.app._clientInputQueue.push(0x760000 | InputCode.control, 0, 0); selected.app._runCampaignInputFrame();
    assert.deepEqual(calls, [0x760000 | InputCode.control]); assert.deepEqual(selected.events, []); assert.equal(selected.app._clientInputQueue.empty, true);
    selected.app._clientInputQueue.push(0x760000, 0, 0); selected.app._runCampaignInputFrame();
    assert.deepEqual(selected.events, [['banner', 1]]);
    const web = scene(); web.app._clientInputQueue.push(0x760000 | InputCode.shift, 0, 0); web.app._runCampaignInputFrame();
    assert.deepEqual(web.events, [['capture'], ['tell', 'TellGifWritten']]);
});
