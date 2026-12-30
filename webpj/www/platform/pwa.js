// 서비스 워커(`../service-worker.js`)의 등록과 새 판 적용을 맡는 웹 페이지 전용 모듈이다. 웹 진입 모듈(bootstrap.js)만 부르며 elecpj 번들에는 들어가지 않는다.
//  - 워커가 맡은 페이지(두 번째 방문부터)는 게임을 시작하기 전에 새 판을 확인해, 있으면 받아 바꾼 뒤 한 번 새로고침한다.
//  - 첫 방문과 워커를 쓸 수 없는 환경은 곧바로 시작한다. 등록은 시작 화면이 준비된 뒤에 해서 첫 적재와 겨루지 않는다.
//  - 여기서 생긴 오류는 게임을 막지 않는다. 확인·적용에 실패하면 지금 판으로 계속한다.
// 근거: docs/webpj-pwa-3081-20261231.md (2026-12-31 WB04-E3081: PWA 설정 요청으로 추가)

// 문서 기준 워커 파일 이름이다. 범위가 문서 폴더가 되도록 index.html 과 같은 폴더에 있다. (2026-12-31 WB04-E3081)
export const SERVICE_WORKER_FILE = 'service-worker.js';

// 새 판이 있는지 묻는 응답을 기다리는 한도(밀리초)이다. 느린 연결에서 시작이 오래 멈추지 않게 한다. (2026-12-31 WB04-E3081)
export const UPDATE_CHECK_TIMEOUT_MS = 3000;

// 찾은 새 판을 받는 동안 기다리는 한도(밀리초)이다. 넘으면 지금 판으로 시작하고 새 판은 다음에 열 때 적용한다. (2026-12-31 WB04-E3081)
export const UPDATE_INSTALL_TIMEOUT_MS = 60000;

// 새 판으로 넘어간 신호를 기다리는 한도(밀리초)이다. 신호가 없어도 새로고침하면 바뀐 판으로 열린다. (2026-12-31 WB04-E3081)
export const TAKE_OVER_TIMEOUT_MS = 5000;

// 새 판 적용을 다시 시도하지 않는 시간(밀리초)과 그 시각을 적는 sessionStorage 이름이다. 서버들이 서로 다른 판을 내줄 때 새로고침이 되풀이되는 것을 막는다. (2026-12-31 WB04-E3081)
export const UPDATE_RETRY_MS = 30000;
const UPDATE_MARK = 'netstorm.pwa.updatedAt';

// 시작 화면이 준비됐는지 다시 보는 간격(밀리초)이다. (2026-12-31 WB04-E3081)
const READY_POLL_MS = 500;

// 이 페이지에서 쓸 수 있는 서비스 워커 관리자를 돌려준다. file://·비보안 HTTP·앱 전용 주소·미지원 브라우저에서는 null 이다. (2026-12-31 WB04-E3081)
export function workerContainer(view) {
    try {
        if (!/^https?:$/u.test(view.location.protocol) || view.isSecureContext !== true) return null;
        return view.navigator.serviceWorker ?? null;
    } catch { return null; }
}

// 이 페이지를 이미 워커가 맡고 있으면 참이다. 참일 때만 시작 전에 새 판을 확인한다. (2026-12-31 WB04-E3081)
export const isControlled = (view) => Boolean(workerContainer(view)?.controller);

// 정해진 시간 안에 끝나지 않으면 fallback 으로 이행하는 Promise 를 만든다. (2026-12-31 WB04-E3081)
function within(view, promise, milliseconds, fallback) {
    return new Promise((resolve, reject) => {
        const timer = view.setTimeout(() => resolve(fallback), milliseconds);
        promise.then((value) => { view.clearTimeout(timer); resolve(value); }, (error) => { view.clearTimeout(timer); reject(error); });
    });
}

// 설치 중인 워커가 설치를 마치거나 실패할 때까지 기다린다. 마치면 참이다. (2026-12-31 WB04-E3081)
function installed(worker) {
    return new Promise((resolve) => {
        // 상태가 바뀔 때마다 끝났는지 본다.
        const check = () => {
            if (worker.state === 'installing') return;
            worker.removeEventListener('statechange', check); resolve(worker.state !== 'redundant');
        };
        worker.addEventListener('statechange', check); check();
    });
}

// 방금 새 판을 적용했으면 참이다. 저장소를 쓸 수 없으면 반복을 막을 수 없으므로 역시 참으로 본다. (2026-12-31 WB04-E3081)
function recentlyUpdated(view) {
    try { const at = Number(view.sessionStorage.getItem(UPDATE_MARK)); return at > 0 && Math.abs(Date.now() - at) < UPDATE_RETRY_MS; } catch { return true; }
}

// 게임을 시작하기 전에 새 판을 확인하고 적용한다. 새로고침을 시작했으면 참이며 이때 호출자는 게임을 시작하지 않는다.
// onDownload 는 새 판을 받기 시작할 때 한 번 부른다(안내 문구용). 오류를 던지지 않는다. (2026-12-31 WB04-E3081)
export async function applyUpdate(view, onDownload = () => {}) {
    try {
        const container = workerContainer(view);
        if (!container?.controller || recentlyUpdated(view)) return false;
        const registration = await container.getRegistration();
        if (!registration) return false;
        if (!registration.waiting && view.navigator.onLine !== false) await within(view, registration.update().catch(() => {}), UPDATE_CHECK_TIMEOUT_MS);
        if (registration.installing) { onDownload(); await within(view, installed(registration.installing), UPDATE_INSTALL_TIMEOUT_MS, false); }
        const { waiting } = registration;
        if (!waiting) return false;
        const changed = new Promise((resolve) => container.addEventListener('controllerchange', () => resolve(), { once: true }));
        const { port1, port2 } = new view.MessageChannel();
        const reply = new Promise((resolve) => { port1.onmessage = (event) => resolve(event.data); });
        view.sessionStorage.setItem(UPDATE_MARK, String(Date.now()));
        waiting.postMessage({ type: 'netstorm:activate' }, [port2]);
        // 다른 창이 옛 판으로 게임 중이면 이 창도 옛 판으로 시작한다. 답이 없으면 늦게 바뀔 수 있으므로 새로고침한다.
        if (await within(view, reply, TAKE_OVER_TIMEOUT_MS, 'ok') === 'busy') return false;
        await within(view, changed, TAKE_OVER_TIMEOUT_MS);
        view.location.reload();
        return true;
    } catch { return false; }
}

// 시작 화면이 준비되면 워커를 등록하고, 오프라인에 필요한 나머지 자료를 배경에서 받게 한다. 끝까지 받으면 { stored, failed }, 할 수 없으면 null 이다.
// japanese 는 일본어로 시작했을 때 쓰는 글꼴 스타일시트 주소를 돌려주는 함수다(다른 언어는 null). (2026-12-31 WB04-E3081)
export async function installWorker(view, app, japanese = () => null) {
    try {
        const container = workerContainer(view);
        if (!container) return null;
        // 로딩과 오류 화면에서는 기다린다. 앱이 사라지면 그만둔다.
        while (['idle', 'loading', 'error'].includes(app.state)) await new Promise((resolve) => { view.setTimeout(resolve, READY_POLL_MS); });
        if (app.state === 'destroyed') return null;
        const address = new URL(SERVICE_WORKER_FILE, view.document.baseURI);
        const registration = await container.register(address.href, { scope: new URL('./', address).pathname, updateViaCache: 'none' });
        if (!registration) return null; // 자동화 도구가 등록을 막으면 값이 없다.
        const { active } = await container.ready;
        const { port1, port2 } = new view.MessageChannel();
        const reply = new Promise((resolve) => { port1.onmessage = (event) => resolve(event.data); });
        active.postMessage({ type: 'netstorm:warm', japanese: japanese() }, [port2]);
        return await reply;
    } catch (error) {
        view.console?.info?.('Netstorm: 오프라인 실행을 준비하지 못했습니다. 게임은 그대로 할 수 있습니다.', error);
        return null;
    }
}
