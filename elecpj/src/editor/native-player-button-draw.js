// PlayerInfo 특수 버튼의 배경·단색·표식을 현재 그리기 장치에 전달한다.

// 선택된 장치만 원문 호출 위치에서 요구한다.
function call(hooks, name, ...args) {
    if (typeof hooks?.[name] !== 'function') throw new Error('PlayerInfo 버튼의 실제 Draw 장치 미연결');
    return hooks[name](...args);
}

// DWORD 덧셈을 signed 좌표로 되돌린다.
function add(value, amount) { return (value + amount) | 0; }

// 폭이 음수여도 0 방향으로 나누고 DWORD 감김을 보존한다.
function center(lower, upper) { return add(lower, Math.trunc(((upper - lower) | 0) / 2)); }

// cpppj DrawPlayerInfoButton: 활성 상태를 먼저 캡처하고 배경·채우기·현재 TYPE·표식 순으로 그린다.
export function drawNativePlayerButton(token, hooks) {
    const rectangle = { ...call(hooks, 'bounds', token) };
    const node = call(hooks, 'node', token);
    const active = node.value !== 0 || node.pressed !== 0;
    const frame = call(hooks, 'read', 0x5ca924);
    const backgroundType = call(hooks, 'read', 0x5ca920);
    call(hooks, 'background', { ...rectangle }, 0x03e40000, backgroundType, frame);
    const color = node.untouchedC0;
    rectangle.left = add(rectangle.left, 2); rectangle.top = add(rectangle.top, 2);
    rectangle.right = add(rectangle.right, -2); rectangle.bottom = add(rectangle.bottom, -2);
    call(hooks, 'fill', { ...rectangle }, color);
    const type = call(hooks, 'type', call(hooks, 'read', 0x5411c8));
    const entry = node.entry;
    const first = call(hooks, 'firstL', type);
    if (!active) return;
    const selected = (first + (entry ? 7 : 6)) >>> 0;
    call(hooks, 'shape', type, selected, { x: center(rectangle.left, rectangle.right), y: center(rectangle.top, rectangle.bottom) });
}
