// 원본 DataManager 파일 저장의 이미지/현재 전역/두 이름 조회·포인터/길이 캡처·반납 순서를 보존한다.

// 선택된 실제 장치를 도달한 위치에서 요구한다.
function need(hooks, name, ...args) { if (typeof hooks[name] !== 'function') throw new Error('DataManager 실제 파일 저장의 하위 장치 미연결: ' + name); return hooks[name](...args); }
// 같은 MarkStream의 지정 DWORD만 현재 물리에서 읽는다.
const read = (bytes, offset) => new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength).getUint32(offset, true);

// state는 현재 readOnlyForts/localOwner getter와 실제 hiddenPlayers 뷰다. 저장 억제 여부와 관계없이 이미지를 먼저 만든다.
export function saveDataManagerFile(manager, state, hooks) {
    if (!(manager instanceof Uint8Array) || manager.length < 12) throw new TypeError('DataManager 실제 파일 저장의 manager 누락');
    const image = new Uint8Array(20); image.fill(0xff, 16); let pointer = 0, captured = false, released = false;
    // 생성 중 예외면 현재 포인터를, 생성 복귀 뒤면 캡처 포인터를 한 번만 반납한다.
    const release = () => { if (released) return; released = true; const current = captured ? pointer : read(image, 0); if (current) need(hooks, 'release', current); };
    try {
        need(hooks, 'image', manager, image); pointer = read(image, 0); captured = true;
        if (!state.readOnlyForts) {
            if ((state.localOwner >>> 0) >= state.hiddenPlayers.length) throw new RangeError('DataManager 저장의 현재 숨김 표 물리 인덱스 범위');
            if (!state.hiddenPlayers[state.localOwner >>> 0]) {
                need(hooks, 'permissions', need(hooks, 'fileName', manager), 0x180);
                const length = read(image, 8), name = need(hooks, 'fileName', manager); need(hooks, 'write', name, pointer, length);
            }
        }
        release();
    } catch (error) { release(); throw error; }
}
