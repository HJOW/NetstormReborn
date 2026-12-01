// 편집 checkpoint 뒤 실제 Client State/기한/입력 큐를 빌려 후처리와 다음 상태만 예약한다.
import { resetAmbientSoundDeadline } from '../../../webpj/www/core/raw-ambient-sound.js';

// 선택된 실제 경계에서만 누락을 거부하고 앞선 효과를 보존한다.
function need(effects, name, ...args) { if (typeof effects?.[name] !== 'function') throw new Error('Editor checkpoint 후처리 미연결: ' + name); return effects[name](...args); }

// globals는 같은 ClientLocalStateGlobals, input은 같은40칸 InputQueue다. State 확정/loaded는 바깥 부모가 맡는다.
export function applyExistingEditorAfterCheckpoint(globals, input, effects) {
    const state = globals.state();
    need(effects, 'hud', globals.hudModeCommand().value);
    const deadline = globals.activityEnd(); resetAmbientSoundDeadline({ set deadline(value) { deadline.value = value; } }, effects.wallSeconds);
    need(effects, 'requestMusic', 'ser22.mus');
    if (state.current[0] === 6) { need(effects, 'battleOver'); return; }
    need(effects, 'fortPalette'); const current = state.current[0]; state.next[0] = 4;
    if (current === 3) return;
    if (need(effects, 'islandCount') !== 0) return;
    input.pushCommand(globals.addIslandCommand().value, 0, 0);
}
