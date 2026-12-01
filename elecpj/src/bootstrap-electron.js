// elecpj 렌더러의 진입 모듈이다. webpack 이 이 모듈에서 import 로 닿는 스크립트(webpj 공유 소스 포함)를 번들 하나(app/dist/netstorm-electron.bundle.js)로 묶는다.
// 사용: app/index.html 이 번들을 불러오면 문서 준비 뒤 webpj 와 같은 방식으로 `new Netstorm().init(root)` 를 한 번 부른다.
// 지금은 webpj 게임을 그대로 띄우는 단계(EL-0/EL-1)다. 플랫폼 어댑터(파일 저장·종료·해상도)와 Edit·멀티플레이 확장은 EL-2 이후 이 진입에서 주입한다.
// 이 모듈은 부작용만 가지며 내보내는 것이 없다. webpj 쪽 코드는 이 파일이나 elecpj 의 어떤 모듈도 import 하지 않는다(webpj/tests/elecpj-separation.test.mjs).
// (2026-12-01 WB04-E1506: elecpj 구조 신설 때 추가)
import { Netstorm } from '../../webpj/www/netstorm.js';
import { electronHost } from './platform/host-bridge.js';
import { createElectronPlatform } from './platform/game-platform.js';

// 게임 앱을 만들어 시작하고, 호스트 실행 환경을 콘솔에 한 번 기록한다. 개발자 콘솔·향후 e2e 가 쓰도록 window.netstorm 으로 노출한다. (2026-12-01 WB04-E1506)
function start() {
    document.getElementById('netstorm_boot')?.remove();
    const netstorm = new Netstorm({ platform: createElectronPlatform() });
    netstorm.init(document.getElementById('netstorm_root'));
    window.netstorm = netstorm;
    electronHost()?.info().then((info) => console.info('[elecpj] 호스트 실행 환경', info), (error) => console.warn('[elecpj] 호스트 정보를 읽지 못했습니다.', error));
}

if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start);
else start();
