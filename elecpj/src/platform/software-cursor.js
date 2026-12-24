// 원본 RT_CURSOR의 RGBA 그림을 게임 위의 최종 투명 Canvas에 그린다. 메뉴/모달/레터박스에서도 같은 소프트웨어 커서를 쓴다.
// Node API는 필요 없으며 브라우저의 하드웨어 커서와 F12로 전환한다.
// enhancedCursor(원본 커서)는 18차 향상된 에셋의 두 배 커서 그림({ width, height, indices, opacity }) 또는 null 을 돌려준다. (2026-12-25 E3015)
export function createSoftwareCursorExtensions({ enhancedCursor = () => null } = {}) {
    let doubled = null; // 현재 층에 그린 두 배 그림이다. 원본을 그렸으면 null 이다.
    let layer = null, owner = null, canvas = null, priorCursor = '', image = null; // renderer의 현재 루트와 커서 한 장만 소유한다.
    let shown = true, hiddenRoot = null, hiddenTarget = null, hiddenRootCursor = '', hiddenTargetCursor = ''; // Native 제목이 숨긴 양쪽 CSS 커서를 같은 수명으로 보관한다.
    let offsetX = 0, offsetY = 0; // 현재 커서 그림의 배율을 반영한 핫스폿 거리다.
    // 층의 왼쪽 위를 실제 포인터에서 핫스폿만큼 옮기고 표시 조건을 다시 적용한다. 좌표가 없거나 문서 포커스가 없으면 숨긴다.
    const place = (clientX, clientY) => {
        const known = Number.isFinite(clientX) && Number.isFinite(clientY), visible = shown && known && (owner.ownerDocument.hasFocus?.() ?? true); // OS 전환 중에는 배경 커서를 남기지 않는다.
        Object.assign(layer.style, { left: `${(Number.isFinite(clientX) ? clientX : 0) - offsetX}px`, top: `${(Number.isFinite(clientY) ? clientY : 0) - offsetY}px`, visibility: visible ? 'visible' : 'hidden' });
    };
    // 로딩·클릭하여 시작·제목 장면은 프레임이 커서를 다시 제출하지 않으므로 층이 포인터 사건을 직접 따라간다. (2026-12-20 WB04-E2811: 메인 메뉴 전에 커서가 멈추던 문제)
    const follow = (event) => { if (layer && event.isPrimary !== false) place(event.clientX, event.clientY); };
    // 창 밖(다른 모니터)으로 나가면 마지막 위치의 커서를 남기지 않는다. (2026-12-20 WB04-E2811)
    const leave = () => { if (layer) layer.style.visibility = 'hidden'; };
    // 하드웨어 커서의 직전 스타일을 돌려주고 다음 일반 커서 선택이 적용되게 한다.
    const restoreHidden = () => { if (hiddenRoot) hiddenRoot.style.cursor = hiddenRootCursor; if (hiddenTarget) hiddenTarget.style.cursor = hiddenTargetCursor; hiddenRoot = hiddenTarget = null; };
    // 재초기화·창 모드 복귀 때 자기 층만 제거하고 원래 루트 커서를 복구한다.
    const dispose = () => { restoreHidden(); owner?.removeEventListener('pointermove', follow, true); owner?.removeEventListener('pointerleave', leave); layer?.remove(); if (owner) owner.style.cursor = priorCursor; layer = owner = canvas = image = doubled = null; };
    return {
        // 카메라의 색 번호 렌더러에는 중복 커서를 제출하지 않는다. 이 모듈의 최종 RGBA 층이 원본 커서를 대신 그린다.
        'display.softwareCursorDevice': () => ({ hotspot: () => ({ x: 0, y: 0 }), softwareImage: () => null }),
        'presentation.disposeCursor': () => { dispose(); shown = true; },
        // 숨김 중 포인터 사건이 다시 그리기를 요청해도 원본 소프트웨어 층과 OS 커서 모두 숨긴다.
        'presentation.cursorVisible': (visible) => { shown = Boolean(visible); if (shown) restoreHidden(); else if (layer) layer.style.visibility = 'hidden'; },
        'presentation.cursor': ({ root, target, cursor, layout, pointer, enabled }) => {
            if (!shown) {
                if (hiddenRoot !== root || hiddenTarget !== target) { restoreHidden(); hiddenRoot = root; hiddenTarget = target; hiddenRootCursor = root.style.cursor; hiddenTargetCursor = target.style.cursor; }
                root.style.cursor = 'none'; target.style.cursor = 'none'; if (layer) layer.style.visibility = 'hidden'; return true;
            }
            if (!enabled) { dispose(); return false; }
            if (owner !== root || !layer?.isConnected) {
                dispose(); owner = root; canvas = target; priorCursor = root.style.cursor;
                layer = root.ownerDocument.createElement('canvas'); layer.dataset.netstorm = 'software-cursor'; layer.setAttribute('aria-hidden', 'true');
                Object.assign(layer.style, { position: 'fixed', pointerEvents: 'none', zIndex: '10000', imageRendering: 'pixelated' }); root.appendChild(layer);
                // 게임 화면과 전체화면 검정 여백의 이동을 모두 받도록 루트에서 먼저 듣는다. 반납은 dispose 가 한다. (2026-12-20 WB04-E2811)
                root.addEventListener('pointermove', follow, true); root.addEventListener('pointerleave', leave);
            }
            const scale = Math.max(1, Math.min(4, Math.round(layout.scale))); // 기존 하드웨어 커서와 같은 정수 논리 배율이다.
            const detail = scale > 1 ? enhancedCursor(cursor) : null; // 한 배로 표시할 때는 두 배 그림이 필요 없다.
            if (image !== cursor || doubled !== detail) {
                layer.width = detail?.width ?? cursor.width; layer.height = detail?.height ?? cursor.height;
                const context = layer.getContext('2d'), pixels = context.createImageData(layer.width, layer.height);
                // 두 배 커서의 색 번호 0은 검정, 1은 흰색이다.
                if (detail) for (let i = 0; i < detail.indices.length; i += 1) pixels.data.set(detail.opacity[i] ? (detail.indices[i] ? [255, 255, 255, 255] : [0, 0, 0, 255]) : [0, 0, 0, 0], i * 4);
                else pixels.data.set(cursor.rgba);
                context.putImageData(pixels, 0, 0); image = cursor; doubled = detail;
                layer.style.imageRendering = detail && scale % 2 ? 'auto' : 'pixelated'; // 세 배 표시는 두 배 그림의 정수 배가 아니므로 부드럽게 맞춘다.
            }
            offsetX = cursor.hotspotX * scale; offsetY = cursor.hotspotY * scale;
            Object.assign(layer.style, { width: `${cursor.width * scale}px`, height: `${cursor.height * scale}px` });
            place(pointer.clientX, pointer.clientY);
            root.style.cursor = 'none'; canvas.style.cursor = 'none'; return true;
        },
    };
}
