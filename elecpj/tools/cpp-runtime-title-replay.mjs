// 같은 실제 앱의 Native42 대기를 원문 제목 루프·파일·Screen·입력 큐로 실행하는 창 없는 대조 장치다.
import { runTitleBitmaps } from '../../webpj/www/core/title-bitmap-lifetime.js';
import { decodeGif } from '../../webpj/www/assets/gif.js';
import { GamePalette } from '../../webpj/www/assets/palette.js';
import { netstormNativeTitle } from '../../webpj/www/editor/netstorm-native-title.js';

// 제목 종료를 직접 합성하지 않는다. 실제 시각의 세 기한 또는 같은 입력 큐가 루프를 끝낸 뒤에만 Native 꼬리를 예약한다.
export function replayCppRuntimeTitle(app) {
    const title = netstormNativeTitle(app), screen = app._clientPaletteScreen, clock = app._gameClock;
    if (!title?.waiting() || !screen || !clock || !app._clientInputQueue || !app._gameData) throw new Error('C++ 제목 재생의 실제 Native42/Screen/Clock/입력 수명 누락');
    const images = new Map(), frame = clock.time(), presentations = []; // 살아 있는 실제 그림과 같은 장기 프레임만 빌린다.
    let next = 0x73000000, pumps = 0, walls = 0;
    const globals = { bitmaps: new Uint32Array(8), current: 0, paintDepth: 0, width: screen.width, height: screen.height,
        get gameSeconds() { return frame.game; }, set gameSeconds(value) { frame.game = value; } }; // CPP ClientTitleBitmaps::Globals의 FrameTime.game 참조다.
    runTitleBitmaps(globals, {
        pump: () => { clock.advanceWithoutCapture(); pumps++; }, input: () => app._clientInputQueue.pop(true).code,
        game: () => clock.gameSeconds(), wall: () => { walls++; return clock.wallSeconds(); },
        load: (name, size) => {
            const bytes = app._gameData.files.read('d/' + name); if (!bytes) throw new Error('제목의 실제 파일 누락:' + name);
            const image = decodeGif(bytes), token = next++; size.width = image.width; size.height = image.height; images.set(token, image); return token;
        },
        palette: name => {
            const bytes = app._gameData.files.read('d/' + name); if (!bytes) throw new Error('제목의 실제 색표 누락:' + name);
            screen.loadPalette(GamePalette.parse(bytes), 1);
        },
        clip: rect => screen.setClip(rect.left, rect.top, rect.right, rect.bottom), lock: () => screen.lock(), unlock: () => screen.unlock(),
        present: () => { screen.presentPaletteClear(); presentations.push(app._surface.pixels.slice()); }, flip: () => screen.flip(),
        copy: copy => { const image = images.get(copy.bitmap); if (!image) throw new Error('제목의 살아 있는 그림 토큰 누락'); screen.blitBuffer(copy.x, copy.y, image.indices, copy.stride, copy.source); },
        fill: (rect, color) => screen.fillRect(rect, color), release: token => { if (!images.delete(token)) throw new Error('제목의 같은 그림 이중 반납'); },
    });
    if (globals.paintDepth || images.size) throw new Error('제목의 정상 표시/반납 미완료');
    app._finishTitleScreens();
    if (!title.completed()) throw new Error('제목 종료 뒤 같은 Native42의 꼬리 예약 실패');
    return { pumps, walls, presentations, current: globals.current, frame: { ...frame } };
}
