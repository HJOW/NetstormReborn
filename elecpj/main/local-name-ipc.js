// Player 메뉴의 동기 이름 조회를 현재 PC 이름·localhost로 제한한다. DNS나 네트워크를 호출하지 않는다.
'use strict';

// 신뢰한 문서의 짧은 이름만 기존 OS 로컬 이름 장치로 넘기고 실패는 null로 반환한다.
function makeLocalNameHandler({ resolve, isTrustedSender }) {
    if (typeof resolve !== 'function' || typeof isTrustedSender !== 'function') throw new TypeError('로컬 이름 장치 누락');
    return (event, name) => {
        try {
            if (!isTrustedSender(event)) throw new Error('허용하지 않은 로컬 이름 호출자입니다.');
            if (typeof name !== 'string' || !name.length || Buffer.byteLength(name, 'utf8') > 79 || name.includes('\0')) throw new Error('로컬 이름 형식 오류');
            const value = resolve(name);
            if (value !== null && (!(value instanceof Uint8Array) || value.length !== 4)) throw new Error('로컬 이름 주소 형식 오류');
            event.returnValue = { ok: true, value };
        } catch (error) { event.returnValue = { ok: false, error: String(error?.message ?? error).slice(0, 2048) }; }
    };
}

module.exports = { makeLocalNameHandler };
