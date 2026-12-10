/* global NETSTORM_LAN_TRUSTED_SOURCES, NETSTORM_RECOVERY_PARSE */
// 복구 패키지는 현재 빌드의 신뢰 API/수학과 정적 구문 분석기로만 검증한다. guest 코드는 평가하지 않는다.
import { readModPackage } from '../../../webpj/www/modding/mod-package.js';

// Node 독립 검사는 명시 장치를 주입하고 제품 main/renderer는 webpack이 넣은 동일 원문/분석기를 사용한다.
export function builtLanRecoveryValidation(optional = false) {
    if (typeof NETSTORM_LAN_TRUSTED_SOURCES === 'undefined' || typeof NETSTORM_RECOVERY_PARSE !== 'function') {
        if (optional) return {};
        throw new Error('빌드의 복구 신뢰 자료/정적 분석기 누락');
    }
    return { trusted: NETSTORM_LAN_TRUSTED_SOURCES, validatePackage: text => {
        const value = readModPackage(text, { parse: NETSTORM_RECOVERY_PARSE });
        return { succeeded: true, package: value, normalized: JSON.stringify(value) };
    } };
}
