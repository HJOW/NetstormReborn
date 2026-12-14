// 실제 Native Content 설치의 수입 최초 할당만 같은 C++ 기록 공급원으로 대여한다.
import { RawSurfaceStorage } from '../../webpj/www/core/raw-surface-storage.js';
import { buildProductNativeClientDevices } from '../../webpj/www/core/product-native-client-devices.js';
import { currentAllocationBytes } from '../../webpj/www/core/current-allocation-bytes.js';

// 동기 설치 중 같은 저장소의 Content 장치만 교체하고 설치 메서드는 예외에도 즉시 복구한다.
export function installCppIncomeReplay(app, source, initialize) {
    if (!app || typeof source?.fill !== 'function' || typeof initialize !== 'function') throw new TypeError('C++ 수입 재생의 앱/공급원/설치 필요');
    const prototype = RawSurfaceStorage.prototype, original = prototype.bindContentDevices;
    let active = true, installations = 0; // 설치 범위와 장기 수입 closure의 대여 수명은 구분한다.
    prototype.bindContentDevices = function (devices) {
        if (++installations !== 1) throw new Error('C++ 수입 재생의 중복 Content 설치');
        const replacement = buildProductNativeClientDevices(app, this, bytes => active ? source.fill(bytes) : currentAllocationBytes(bytes));
        return original.call(this, { ...devices, effects: { ...devices.effects, remoteNotice: replacement.content.effects.remoteNotice } });
    };
    try {
        const result = initialize();
        if (result?.then || installations !== 1) throw new Error('C++ 수입 재생의 동기 Content 설치 누락');
        return { result, release: () => { active = false; } };
    } catch (error) { active = false; throw error; }
    finally { prototype.bindContentDevices = original; }
}
