// 8비트 논리 화면에 그리는 내용을 호스트가 함께 볼 수 있게 하는 관찰 지점이다. 호스트가 관찰자를 넣지 않으면 모든 함수가 아무 일도 하지 않아 기존 표시와 같다.
// 웹은 관찰자를 넣지 않는다. 데스크톱 호스트가 같은 그리기를 다른 해상도로 한 번 더 할 때 쓴다. 관찰자는 논리 화면의 색 번호를 바꾸지 않아야 한다.
// 관찰자 계약(모두 동기):
//  - layerFor(pixels) → 그 표면의 층 또는 null. 독립 버퍼(판정·측정용)에는 null 을 돌려준다.
//  - watch(pixels, pitch, height): 실제 화면 표면이 새로 만들어졌다.
//  - copy(source, sourcePitch, target, targetPitch, rect): 한 표면의 사각형을 다른 표면으로 옮겼다.
//  - nameImage(image, path) · nameShape(image, database, block, frame): 해독한 그림의 출처다.
//  - pictureFor(image) → 그 그림 대신 표시할 캔버스 또는 null.
//  - trackBuffer(buffer, path, length) → 색 번호가 실행 중에 자리를 옮기는 버퍼의 "각 칸이 처음에 있던 위치" 배열이다. 옮기는 쪽이 같은 이동을 이 배열에도 한다.
// 층 계약: image·map/mapped·bitmap·named·title·blit·scroll 은 같은 이름의 그리기 직전 또는 직후에, cover·forget 은 덮거나 다시 그릴 사각형에 부른다.
// (2026-12-25 WB04-E3015: elecpj 18차 향상된 에셋의 표시 층을 위해 추가. 웹 동작은 바뀌지 않는다)

// 현재 관찰자다. 없으면 null 이다. (2026-12-25 WB04-E3015)
let observer = null;

// 관찰자를 넣거나 null 로 뺀다. 이전 관찰자를 돌려준다. 사용: const previous = setDrawObserver(mine). (2026-12-25 WB04-E3015)
export function setDrawObserver(value) {
    const previous = observer;
    observer = value ?? null;
    return previous;
}

// 이 표면에 그리는 내용을 받을 층이다. 관찰자가 없거나 독립 버퍼면 null 이다. 사용: drawLayerFor(pixels)?.cover(rect). (2026-12-25 WB04-E3015)
export function drawLayerFor(pixels) { return observer === null ? null : observer.layerFor(pixels); }

// 실제로 표시할 색 번호 표면을 만들었음을 알린다. (2026-12-25 WB04-E3015)
export function watchDrawSurface(pixels, pitch, height) { observer?.watch(pixels, pitch, height); }

// 표면 사이의 사각형 복사를 알린다. 논리 화면을 복사한 뒤에 부른다. (2026-12-25 WB04-E3015)
export function copyDrawSurface(source, sourcePitch, target, targetPitch, rect) { observer?.copy(source, sourcePitch, target, targetPitch, rect); }

// 해독한 그림이 어느 파일에서 왔는지 알리고 같은 그림을 돌려준다. 경로는 데이터 폴더 기준이다. (2026-12-25 WB04-E3015)
export function nameDrawImage(image, path) { observer?.nameImage(image, path); return image; }

// 해독한 셰이프 그림의 저장소·블록·프레임을 알리고 같은 그림을 돌려준다. (2026-12-25 WB04-E3015)
export function nameDrawShape(image, database, block, frame) { observer?.nameShape(image, database, block, frame); return image; }

// 실행 중에 자리를 옮기는 색 번호 버퍼를 등록한다. 관찰자가 없으면 null 이다. (2026-12-25 WB04-E3015)
export function trackDrawBuffer(buffer, path, length) { return observer === null ? null : observer.trackBuffer(buffer, path, length); }

// 해독한 그림을 대신해 표시할 고해상도 그림(캔버스)이다. 없으면 null 이며 호출자는 원본을 그린다. 크기는 원본과 다르므로 원본의 폭·높이로 그려야 한다. (2026-12-25 WB04-E3015)
export function drawPictureFor(image) { return observer?.pictureFor(image) ?? null; }
