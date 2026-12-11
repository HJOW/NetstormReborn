// 실제 공통 프레임이 호스트 입력 뒤·Ambient/Wind 앞에서 감시를 한 번 호출하는지 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import { Netstorm, AppState } from '../www/netstorm.js';

test('공통 프레임의 호스트 연결 감시는 입력 뒤·주변음 앞에서 정확히 한 번 실행한다', () => {
    const calls = [], app = { _state: AppState.LOADING, _campaignWorld: null, _campaignDisplayActive: () => false,
        _clientGuide: { run: () => calls.push('guide') }, _mods: { beforeInput: () => calls.push('modsInput'), afterFrame: () => calls.push('modsAfter') },
        _updateLongPress: () => calls.push('longPress'), // 새 물리 변환도 Guide 뒤·실제 입력 앞의 같은 공통 단계다.
        platform: { extensions: { invoke: (name, fallback) => { if (name === 'input.frame') { calls.push('input'); return true; } if (name === 'battle.pollConnectionHealth') { calls.push('health'); return false; } return fallback(); } } },
        _onFrameAfterConnectionHealth: Netstorm.prototype._onFrameAfterConnectionHealth,
        _runAmbientFrame: () => calls.push('ambient'), _syncDialogToMapView: () => {}, _render: () => {}, _startFrameLoop: () => {} };
    Netstorm.prototype._onFrameAfterNetworkPump.call(app, 100, false);
    assert.deepEqual(calls, ['guide', 'modsInput', 'longPress', 'input', 'health', 'ambient', 'modsAfter']);
});
