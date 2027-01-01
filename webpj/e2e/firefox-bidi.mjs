// 이 PC 에 설치된 Firefox 를 창 없이 띄워 WebDriver BiDi 소켓으로 모는 도구이다. pwa-firefox.mjs 와 map-editor-firefox.mjs 가 함께 쓴다.
// 사용: const browser = await launch(새폴더); const tab = await newTab(browser); await tab.open(주소); … await browser.close(). 사용자의 Firefox 프로필은 읽지도 쓰지도 않는다.
// (2027-01-01 WB04-E3090: pwa-firefox.mjs 에서 나눔)
import fs from 'node:fs';
import path from 'node:path';
import { spawn } from 'node:child_process';

const FIREFOX = 'C:\\Program Files\\Mozilla Firefox\\firefox.exe'; // 따로 지정하지 않을 때의 실행 파일이다.
// 임시 프로필의 설정이다. 첫 실행 안내, 자동 갱신, 사용 통계처럼 시험과 관계없는 외부 접속을 끄고, 비보안 주소 확인용 이름을 이 PC 로 돌린다.
const PREFERENCES = {
  'browser.shell.checkDefaultBrowser': false, 'browser.startup.homepage_override.mstone': 'ignore', 'browser.aboutwelcome.enabled': false, 'browser.newtabpage.enabled': false,
  'app.update.enabled': false, 'app.normandy.enabled': false, 'datareporting.policy.dataSubmissionEnabled': false, 'toolkit.telemetry.enabled': false, 'browser.safebrowsing.malware.enabled': false,
  'browser.safebrowsing.phishing.enabled': false, 'network.captive-portal-service.enabled': false, 'network.connectivity-service.enabled': false, 'services.settings.server': 'data:,', 'extensions.update.enabled': false,
  'network.dns.localDomains': 'netstorm.example',
};

// 정해진 밀리초를 쉰다.
export const sleep = (milliseconds) => new Promise((resolve) => { setTimeout(resolve, milliseconds); });

// Firefox 를 창 없이 띄우고 BiDi 세션을 연다. output 은 임시 프로필과 화면을 둘 폴더다. call 은 명령 하나를 보내 결과를 받고, errors 는 페이지에서 처리되지 않은 오류의 목록이다. on(이름, 함수)는 그 밖의 사건을 받는다.
export async function launch(output, firefox = FIREFOX) {
  const profile = path.join(output, 'profile'); fs.mkdirSync(profile, { recursive: true });
  fs.writeFileSync(path.join(profile, 'user.js'), Object.entries(PREFERENCES).map(([name, value]) => `user_pref(${JSON.stringify(name)}, ${JSON.stringify(value)});\n`).join(''));
  const child = spawn(firefox, ['--headless', '--no-remote', '--profile', profile, '--remote-debugging-port', '0', '--width', '1024', '--height', '768', 'about:blank'], { stdio: ['ignore', 'ignore', 'pipe'] });
  const address = await new Promise((resolve, reject) => {
    let text = ''; const timer = setTimeout(() => reject(new Error('Firefox 원격 소켓이 열리지 않음: ' + text)), 30000);
    child.stderr.on('data', (bytes) => { text += bytes; const found = /WebDriver BiDi listening on (ws:\/\/\S+)/u.exec(text); if (found) { clearTimeout(timer); resolve(found[1]); } });
  });
  const socket = new WebSocket(`${address}/session`), waiting = new Map(), errors = [], listeners = new Map(); let serial = 0;
  await new Promise((resolve, reject) => { socket.onopen = resolve; socket.onerror = () => reject(new Error('Firefox BiDi 연결 실패')); });
  socket.onmessage = ({ data }) => {
    const message = JSON.parse(data);
    if (message.method === 'log.entryAdded' && message.params.type === 'javascript' && message.params.level === 'error') errors.push(message.params.text);
    listeners.get(message.method)?.(message.params);
    if (message.id) { const { resolve, reject } = waiting.get(message.id); waiting.delete(message.id); if (message.type === 'error') reject(new Error(`${message.error}: ${message.message}`)); else resolve(message.result); }
  };
  const call = (method, params = {}) => new Promise((resolve, reject) => { serial += 1; waiting.set(serial, { resolve, reject }); socket.send(JSON.stringify({ id: serial, method, params })); });
  // 탭을 떠날지 묻는 창은 시험이 직접 답한다. 기본값은 곧바로 승인한다.
  const session = await call('session.new', { capabilities: { alwaysMatch: { unhandledPromptBehavior: { beforeUnload: 'ignore' } } } }); await call('session.subscribe', { events: ['log.entryAdded'] });
  // 모든 페이지에서 게임보다 먼저 첫 실행 안내와 소리를 끈 설정을 넣는다.
  await call('script.addPreloadScript', { functionDeclaration: `() => { try { if (!localStorage.getItem('netstorm.settings')) localStorage.setItem('netstorm.settings', JSON.stringify({ version: 1, values: { welcomeGiven: 1, tellTips: 0, sound: 0, music: 0, autoDemo: 0 } })); } catch { /* 빈 페이지다. */ } }` });
  const close = async () => { await call('browser.close').catch(() => {}); if (child.exitCode === null) await Promise.race([new Promise((resolve) => { child.once('exit', resolve); }), sleep(10000)]); if (child.exitCode === null) child.kill(); };
  const on = async (name, listener) => { listeners.set(name, listener); await call('session.subscribe', { events: [name] }); };
  return { call, on, errors, close, output, version: session.capabilities.browserVersion };
}

// 탭 하나를 다룬다. run 은 페이지에서 함수를 실행해 JSON 으로 된 값을 받고, until 은 참이 될 때까지 되풀이해 묻는다.
export async function newTab(browser) {
  const { context } = await browser.call('browsingContext.create', { type: 'tab' });
  await browser.call('browsingContext.setViewport', { context, viewport: { width: 1024, height: 768 } });
  const run = async (body, ...values) => {
    const answer = await browser.call('script.evaluate', { expression: `(async () => JSON.stringify(await (${body})(...${JSON.stringify(values)})) ?? 'null')()`, target: { context }, awaitPromise: true });
    if (answer.type === 'exception') throw new Error(answer.exceptionDetails.text); return JSON.parse(answer.result.value);
  };
  const until = async (name, body, timeout = 60000) => {
    // 새로고침하는 순간에는 실행 문맥이 사라지므로 그 오류는 아직 거짓으로 본다.
    for (const end = Date.now() + timeout; Date.now() < end; await sleep(200)) if (await run(body).catch(() => false)) return;
    throw new Error(`기다림 초과: ${name} ${JSON.stringify(await run('() => ({ url: location.href, state: window.netstorm?.state })').catch((error) => error.message))}`);
  };
  const ready = () => until('시작 화면', () => window.netstorm?.state === 'clickToStart');
  return {
    run, until, ready, context,
    open: async (url) => { await browser.call('browsingContext.navigate', { context, url, wait: 'none' }); await sleep(300); await ready(); },
    reload: async () => { await browser.call('browsingContext.reload', { context, wait: 'none' }); await sleep(300); await ready(); },
    shot: async (name) => { const { data } = await browser.call('browsingContext.captureScreenshot', { context }); fs.writeFileSync(path.join(browser.output, `${name}.png`), Buffer.from(data, 'base64')); },
    click: (x, y) => browser.call('input.performActions', { context, actions: [{ type: 'pointer', id: 'mouse', actions: [{ type: 'pointerMove', x, y }, { type: 'pointerDown', button: 0 }, { type: 'pause', duration: 80 }, { type: 'pointerUp', button: 0 }] }] }),
    close: () => browser.call('browsingContext.close', { context }),
  };
}
