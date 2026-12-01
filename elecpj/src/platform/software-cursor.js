// 원본 RT_CURSOR의 RGBA 그림을 게임 위의 최종 투명 Canvas에 그린다. 메뉴/모달/레터박스에서도 같은 소프트웨어 커서를 쓴다.
// Node API는 필요 없으며 브라우저의 하드웨어 커서와 F12로 전환한다.
export function createSoftwareCursorExtensions() {
    let layer = null, owner = null, canvas = null, priorCursor = '', image = null; // renderer의 현재 루트와 커서 한 장만 소유한다.
    // 재초기화·창 모드 복귀 때 자기 층만 제거하고 원래 루트 커서를 복구한다.
    const dispose = () => { layer?.remove(); if (owner) owner.style.cursor = priorCursor; layer = owner = canvas = image = null; };
    return {
        // 카메라의 색 번호 렌더러에는 중복 커서를 제출하지 않는다. 이 모듈의 최종 RGBA 층이 원본 커서를 대신 그린다.
        'display.softwareCursorDevice': () => ({ hotspot: () => ({ x: 0, y: 0 }), softwareImage: () => null }),
        'presentation.disposeCursor': dispose,
        'presentation.cursor': ({ root, target, cursor, layout, pointer, enabled }) => {
            if (!enabled) { dispose(); return false; }
            if (owner !== root || !layer?.isConnected) {
                dispose(); owner = root; canvas = target; priorCursor = root.style.cursor;
                layer = root.ownerDocument.createElement('canvas'); layer.dataset.netstorm = 'software-cursor'; layer.setAttribute('aria-hidden', 'true');
                Object.assign(layer.style, { position: 'fixed', pointerEvents: 'none', zIndex: '10000', imageRendering: 'pixelated' }); root.appendChild(layer);
            }
            const scale = Math.max(1, Math.min(4, Math.round(layout.scale))); // 기존 하드웨어 커서와 같은 정수 논리 배율이다.
            if (image !== cursor) {
                layer.width = cursor.width; layer.height = cursor.height;
                const context = layer.getContext('2d'), pixels = context.createImageData(cursor.width, cursor.height);
                pixels.data.set(cursor.rgba); context.putImageData(pixels, 0, 0); image = cursor;
            }
            const visible = Number.isFinite(pointer.clientX) && Number.isFinite(pointer.clientY) && (root.ownerDocument.hasFocus?.() ?? true); // OS 전환 중에는 배경 커서를 남기지 않는다.
            Object.assign(layer.style, { width: `${cursor.width * scale}px`, height: `${cursor.height * scale}px`, left: `${(Number.isFinite(pointer.clientX) ? pointer.clientX : 0) - cursor.hotspotX * scale}px`, top: `${(Number.isFinite(pointer.clientY) ? pointer.clientY : 0) - cursor.hotspotY * scale}px`, visibility: visible ? 'visible' : 'hidden' });
            root.style.cursor = 'none'; canvas.style.cursor = 'none'; return true;
        },
    };
}
