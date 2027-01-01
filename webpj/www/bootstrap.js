// 웹 판본의 진입 모듈이다. webpack 이 이 모듈에서 import 로 닿는 모든 스크립트를 번들 하나(`dist/netstorm.bundle.js`)로 묶으며, index.html 은 그 번들 하나만 불러온다.
// 예전에는 index.html 의 인라인 모듈 스크립트가 같은 일을 했다: Netstorm 을 만들어 `#netstorm_root` 에 붙이고 `window.netstorm` 으로 노출한다.
// 사용: DOMContentLoaded 뒤 `new Netstorm().init(root)` 를 한 번 부르고 개발자 콘솔·e2e 시험이 쓰는 전역 `window.netstorm` 을 정한다. 이 모듈은 부작용만 가지며 내보내는 것이 없다.
// (2026-11-24 WB04-E1293: webpack 도입으로 index.html 의 인라인 모듈 스크립트를 이 모듈로 옮겼다)
import { Netstorm } from './netstorm.js';
import { JAPANESE_FONT_STYLESHEET } from './assets/japanese-asset-config.js';
import { applyUpdate, installWorker, isControlled } from './platform/pwa.js';
import { createWebEditorPlatform } from './platform/web-editor.js';

// 앱을 만들어 시작한다. index.html 의 로더가 번들을 동적으로 불러오므로(재시도 때문에) 실행 시점에 DOMContentLoaded 가 이미 지났을 수 있다 — 그때는 바로 시작한다.
// debug.html 은 모듈 스크립트라 문서 파싱 뒤 실행되며 같은 코드로 시작한다. 번들 로딩 안내(#netstorm_boot)가 있으면 지운다. (2026-11-24 WB04-E1300)
function start() {
    document.getElementById('netstorm_boot')?.remove();
    const netstorm = new Netstorm({ accessibility: true, platform: createWebEditorPlatform() }); // 메인 메뉴의 Edit(23차 커스텀 맵)도 여기서 켠다(2027-01-01 WB04-E3090). 메인 메뉴·도움말의 접근성 층은 웹 페이지에서만 켠다. (2026-12-30 WB04-E3074)
    netstorm.init(document.getElementById('netstorm_root'));
    window.netstorm = netstorm; // 개발자 콘솔에서 setAspect() 등을 시험하기 위한 임시 노출이며 e2e 시험도 이 전역을 쓴다.
    installWorker(window, netstorm, () => (netstorm.options.language === 'japanese' ? JAPANESE_FONT_STYLESHEET : null)); // 시작 화면이 뜬 뒤 오프라인 실행을 준비한다. (2026-12-31 WB04-E3081)
}

// 서비스 워커가 맡은 페이지면 새 판을 먼저 적용하고 시작한다. 첫 방문과 워커를 쓸 수 없는 환경은 전과 같이 바로 시작한다. (2026-12-31 WB04-E3081)
function launch() {
    if (!isControlled(window)) { start(); return; }
    const note = document.getElementById('netstorm_boot');
    applyUpdate(window, () => { if (note) note.textContent = document.documentElement.lang === 'ko' ? '새 판을 받는 중...' : 'Updating...'; }).then((reloading) => { if (!reloading) start(); });
}
if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', launch);
else launch();
