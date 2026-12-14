// C++ LAN 기록의 화면 좌표와 포인터 입력을 기존 입력 큐와 폴링 상태에 재생한다.
import { InputCode } from '../../webpj/www/core/input-queue.js';

// 화면 안의 정수 좌표만 읽어 잘못된 기록이 입력 상태를 바꾸기 전에 거부한다.
function screenPoint(text, width, height) {
    const match = /^screen:(\d+),(\d+)$/u.exec(text);
    if (!match) throw new Error('C++ 화면 입력 좌표 형식 오류');
    const x = Number(match[1]), y = Number(match[2]);
    if (!Number.isSafeInteger(x) || !Number.isSafeInteger(y) || x >= width || y >= height) throw new RangeError('C++ 화면 입력 좌표 범위 오류');
    return { x, y };
}

// 실제 기록의 화면 클릭·우클릭·버튼 없는 포인터·Escape만 재생한다. 나머지는 호출자가 처리한다.
export function replayCppLanScreenInput(app, action, { width = 1024, height = 768 } = {}) {
    if (!app?._input?.pointer || typeof app?._clientInputQueue?.push !== 'function' || !action || !Number.isSafeInteger(width) || width < 1 || !Number.isSafeInteger(height) || height < 1) throw new TypeError('C++ 화면 입력의 앱/화면 계약 오류');
    const queue = app._clientInputQueue, pointer = app._input.pointer;
    if (action.operation === 'esc') {
        if (action.argument !== '') throw new Error('C++ Escape 입력 인수 오류');
        queue.push(0x1b, 0, 0); return true;
    }
    if (action.operation === 'pointer') {
        const match = /^0,(\d+),(\d+)$/u.exec(action.argument);
        if (!match) throw new Error('C++ 포인터 입력의 미지원 코드/좌표');
        const point = screenPoint(`screen:${match[1]},${match[2]}`, width, height);
        Object.assign(pointer, point, { inside: true, buttons: 0 }); return true;
    }
    if ((action.operation !== 'click' && action.operation !== 'right') || !action.argument.startsWith('screen:')) return false;
    const point = screenPoint(action.argument, width, height), code = action.operation === 'right' ? InputCode.rightButton : InputCode.leftButton;
    Object.assign(pointer, point, { inside: true, buttons: 0 });
    queue.push(code, point.x, point.y); queue.push((code | InputCode.release) >>> 0, point.x, point.y);
    return true;
}
