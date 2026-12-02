// 설치된 같은 Session의 다리 품질 하위를 구성한다. 별도 풀/프레임/게임 난수를 만들지 않는다.
import { RawBridgeEditor } from './raw-bridge-editor.js';
import { BRIDGE_CRACK_LIFE } from '../../../webpj/www/core/bridge-decay.js';

// 실제 loaded 수명과 현재 TYPE/표시/가상 갱신을 매 선택 시점에 사용한다.
export function makeSessionBridgeEditor(owner) {
    if (!owner?.loaded) throw new Error('설치 전 편집 다리 품질 장치');
    const core = owner.core;
    return new RawBridgeEditor(core.pool, () => core.bridgeState.bridgeType, () => BRIDGE_CRACK_LIFE, owner.random, {
        frames: (type) => { const frames = core.frames[type]; if (!frames) throw new RangeError('편집 다리의 실제 TYPE 범위'); return frames.codes; },
        flags2: (sid) => { const type = core.types[core.pool.physical(sid)[10]]; if (!type) throw new RangeError('편집 다리 순환의 실제 TYPE 범위'); return type.flags2; },
        notifySurface: (sid) => core.building.notifySurface(sid), refresh: (sid) => core.display.update(core.pool.slot(sid)),
    });
}
