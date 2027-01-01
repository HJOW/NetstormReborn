// 실제 메뉴 자원/Html 부품의 시작 질문을 PNG로 그린다. 게임 창/원본 실행 없이 서식·배치 확인에 사용한다.
// 사용: node elecpj/tools/render-startup-ui.mjs [PNG 경로].
import fs from 'node:fs';
import path from 'node:path';
import { encodeIndexedPng } from '../../webpj/tools/image-files.mjs';
import { netstormEditorClientScene } from '../tests/netstorm-editor-client-support.mjs';
import { makeNetstormStartupUi } from '../../webpj/www/editor/netstorm-startup-ui.js';

// 이 호출이 소유한 실제 앱 반납 목록이다. PNG는 저장소의 기존 무손실 작성기를 사용한다.
const cleanups = [];
const { app } = netstormEditorClientScene({ after: (callback) => cleanups.push(callback) });
const destination = path.resolve(process.argv[2] || 'elecpj/out/startup-question.png');
try {
    // 예·아니오 단추를 넣은 재접속 질문 창을 만드는 데 쓰는 UI 부품과 단추 문자열이다.
    const ui = makeNetstormStartupUi(app), buttons = ui.formatButtons('$Button=%s,StateReconnect,0 $Button=%s,DelStateFile,0 ', ui.translate('Yes'), ui.translate('No'));
    ui.tell(ui.formatWarning(ui.translate('A battle was started %2.1f minutes ago, but was not cleanly exited.  Attempt to reconnect?%s'), 1.5, buttons), 0, 0);
    // 메뉴를 8비트 표면에 그린 뒤 팔레트와 RGB 변환용 버퍼를 준비한다.
    app._mainMenu.render(app._surface); const surface = app._surface, palette = app._resources.palette.rgb, rgb = Buffer.alloc(surface.width * surface.height * 3);
    // 같은8비트 표면과 실제 메뉴 팔레트를 RGB PNG로 옮긴다. 게임 상태/글자 배치를 보정하지 않는다.
    for (let pixel = 0; pixel < surface.pixels.length; pixel++) { const color = surface.pixels[pixel] * 3; rgb[pixel * 3] = palette[color]; rgb[pixel * 3 + 1] = palette[color + 1]; rgb[pixel * 3 + 2] = palette[color + 2]; }
    fs.mkdirSync(path.dirname(destination), { recursive: true }); fs.writeFileSync(destination, encodeIndexedPng({ width: surface.width, height: surface.height, rgb })); console.log(destination);
} finally {
    // 반납 순서는 실제 앱 공통 시험 장면이 등록한 역순이다.
    for (const cleanup of cleanups.reverse()) cleanup();
}
