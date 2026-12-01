// cpppj ScreenResolutions.h의 일반/업스케일 출력 목록과 옛 설정 정규화를 공유하는 순수 모듈이다.
// 각 항목의 width/height는 표시 크기다. 업스케일 출력의 실제 논리 크기는 폭1280으로 환산한다.
export const SCREEN_RESOLUTIONS = Object.freeze([[640,480],[800,600],[1024,768],[1280,720],[1280,800],[1280,960],[1280,1024]].map(([width,height]) => Object.freeze({ width, height })));
// 업스케일 제공자가 연결된 뒤에만 선택/저장을 허용한다(EL-6).
export const UPSCALE_RESOLUTIONS = Object.freeze([[1920,1080],[1920,1200],[1920,1440],[1920,1536],[2560,1440],[2560,1600],[2560,1920],[2560,2048],[3840,2160],[3840,2400],[3840,2880],[3840,3072]].map(([width,height]) => Object.freeze({ width, height })));

// 두 축이 함께 일치해야 하며 문자열/소수/범위 밖 값은 허용하지 않는다.
export function supportedResolution(width, height, upscale = false) {
    return [...SCREEN_RESOLUTIONS, ...(upscale ? UPSCALE_RESOLUTIONS : [])].some((size) => size.width === width && size.height === height);
}

// 잘못된 작은 크기는1024x768, 옛 큰 크기는 가장 가까운1280폭 화면비로 복구한다. 동률은 CPP 목록 순서다.
export function normalizeResolution(width, height, upscale = false) {
    if (supportedResolution(width, height, upscale)) return { width, height };
    if (!Number.isSafeInteger(width) || !Number.isSafeInteger(height) || width <= 0 || height <= 0 || (width <= 1280 && height <= 1024)) return { width: 1024, height: 768 };
    let best = SCREEN_RESOLUTIONS[3], distance = Infinity; // 지금까지 가장 가까운 화면비와 거리다.
    for (const size of SCREEN_RESOLUTIONS.slice(3)) { // CPP와 같이1280폭에서 세로 차이를 비교한다.
        const next = Math.abs(height * 1280 / width - size.height);
        if (next < distance) { best = size; distance = next; }
    }
    return { ...best };
}

// 일반 출력은 같은 논리 크기이고 업스케일 출력은 같은 화면비의1280폭이다.
export function logicalResolution({ width, height }) {
    return width > 1280 ? { width: 1280, height: height * 1280 / width } : { width, height };
}
