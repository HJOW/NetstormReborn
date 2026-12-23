// 실제 배포 실행 파일의 격리된 로컬 CDP 렌더러에 검사 프로세스를 연결한다.
/* global window */
import { spawn } from 'node:child_process';
import { createRequire } from 'node:module';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { verifyPackage } from './package.mjs';
import {readNativeTestWindow,positionNativeTestWindow} from './native-test-window.mjs';

// 앱 Worker 준비 전 자동 부착을 피하고 실제 렌더러 준비만 로컬 CDP로 조회한다.
async function waitForRenderer(endpoint, child) {
    const socket = new WebSocket(endpoint), pending = new Map(); let sequence = 0;
    await new Promise((resolve, reject) => { socket.addEventListener('open', resolve, { once: true }); socket.addEventListener('error', reject, { once: true }); });
    socket.addEventListener('message', event => { const message = JSON.parse(event.data), entry = pending.get(message.id); if (!entry) return; pending.delete(message.id); message.error ? entry.reject(new Error(message.error.message)) : entry.resolve(message.result); });
    // 각 요청은 독립 제한 시간을 갖고 자신의 소켓에만 전송한다.
    const request = (method, params = {}, sessionId) => new Promise((resolve, reject) => {
        const id = ++sequence, timer = setTimeout(() => { pending.delete(id); reject(new Error('배포 렌더러 조회 시간 초과')); }, 60000);
        pending.set(id, { resolve: value => { clearTimeout(timer); resolve(value); }, reject: error => { clearTimeout(timer); reject(error); } });
        socket.send(JSON.stringify({ id, method, params, ...(sessionId ? { sessionId } : {}) }));
    });
    try {
        const deadline = Date.now() + 180000;
        // 첫 문서 교체 동안에는 같은 앱 페이지의 준비 상태를 다시 읽는다.
        while (Date.now() < deadline && child.exitCode === null) {
            const targets = await request('Target.getTargets'), page = targets.targetInfos.find(target => target.type === 'page' && (!target.url || target.url.startsWith('netstorm-app://game/')));
            if (page) {
                const { sessionId } = await request('Target.attachToTarget', { targetId: page.targetId, flatten: true });
                try {
                    const result = await request('Runtime.evaluate', { expression: "({ready:Boolean(window.netstorm?._mods?.store?.loaded),error:window.netstorm?.state==='error'?String(window.netstorm?._loadError?.message):null})", returnByValue: true }, sessionId);
                    const state = result.result?.value; if (state?.error) throw new Error(state.error); if (state?.ready) return;
                } catch (error) { if (!/context.*destroyed|context.*not found|navigat/iu.test(error.message)) throw error; }
                finally { await request('Target.detachFromTarget', { sessionId }); }
            }
            await new Promise(resolve => setTimeout(resolve, 250));
        }
        throw new Error('배포 렌더러 준비 시간 초과');
    } finally { socket.close(); }
}

// 검증된 압축 해제 배포판과 별도 사용자 폴더만 받아 게임 창 및 종료 경계를 돌려준다.
export async function launchPackagedTest(directory, user) {
    const verified = verifyPackage(path.resolve(directory), process.platform), root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
    const { chromium } = createRequire(path.join(root, '../webpj/package.json'))('playwright');
    const env = { ...process.env, NETSTORM_USER_DATA: path.resolve(user) }; delete env.NODE_OPTIONS; delete env.ELECTRON_RUN_AS_NODE; // IDE의 Node 실행 모드를 게임 프로세스에 전파하지 않는다.
    const child = spawn(verified.executable, ['--remote-debugging-port=0', '--remote-debugging-address=127.0.0.1'], { env, stdio: ['ignore', 'pipe', 'pipe'], windowsHide: false });
    let browser, stderr = '', nativeIdentity = null; child.stdout.on('data', () => {}); // 자기 창 배치 때 확인한 OS 시작 정체성도 보관한다.
    const exited = new Promise(resolve => { child.once('exit', (code, signal) => resolve({ code, signal })); child.once('error', error => resolve({ error: error.message })); });
    try {
        const endpoint = await new Promise((resolve, reject) => {
            const timer = setTimeout(() => reject(new Error('배포 CDP 시작 시간 초과: ' + stderr)), 60000);
            child.stderr.on('data', bytes => { stderr = (stderr + bytes).slice(-32768); const found = /DevTools listening on (ws:\/\/[^\s]+)/u.exec(stderr); if (found) { clearTimeout(timer); resolve(found[1]); } });
            exited.then(result => { clearTimeout(timer); reject(new Error('배포 게임 조기 종료: ' + JSON.stringify(result))); });
        });
        // CDP 기본 다운로드 허용은 Electron의 실제 Captures 저장 대신 검사 임시 경로로 파일을 가져간다. 앱 정책을 그대로 빌린다.
        await waitForRenderer(endpoint, child); browser = await chromium.connectOverCDP(endpoint, { noDefaults: true });
        const page = browser.contexts()[0].pages()[0];
        return {
            // 자기 배포 자식 프로세스의 PID와 OS 종료 결과 Promise다(소켓 소유 판정·종료 시간 측정용, 2026-12-23 E2968).
            pid: child.pid, exited,
            // 개발 실행과 같은 창 조회 인터페이스다.
            firstWindow: async () => page,
            // 자기 ChildProcess의 실제 정체성을 재조회한 뒤 창을 이동해 완전 가림을 피한다.
            positionWindow: async (left,top) => { nativeIdentity??=await readNativeTestWindow(child);return positionNativeTestWindow(child,nativeIdentity,left,top); },
            // 장애 시험에만 자기 소유 호스트를 중단하고 실제 OS 종료를 돌려준다. 정상 종료와 구별한다.
            terminateOwn: async () => {
                const current=await readNativeTestWindow(child);
                if(!nativeIdentity||current.started!==nativeIdentity.started||current.executable!==nativeIdentity.executable)throw new Error('시험 호스트의 실제 프로세스 정체성 변경');
                if(!child.kill())throw new Error('시험 소유 호스트 중단 요청 실패');
                let timer;try{const result=await Promise.race([exited,new Promise((resolve,reject)=>{timer=setTimeout(()=>reject(new Error('시험 호스트 OS 종료15초 초과')),15000);})]);await browser.close().catch(()=>{});return result;}finally{clearTimeout(timer);}
            },
            // 게임의 원래 종료를 먼저 요청하고 이번 자식 프로세스만 정리한다.
            close: async () => {
                if (child.exitCode === null) await page.evaluate(() => window.netstorm.quit()).catch(() => {});
                await browser.close().catch(() => {});
                const result = await Promise.race([exited, new Promise(resolve => { const timer = setTimeout(() => resolve({ timeout: true }), 30000); exited.then(() => clearTimeout(timer)); })]);
                if (result.timeout && child.exitCode === null) { child.kill(); await exited; }
                if (result.code !== 0) throw new Error('배포 게임 정상 종료 실패: ' + JSON.stringify(result));
            },
        };
    } catch (error) { await browser?.close().catch(() => {}); if (child.exitCode === null) child.kill(); await exited; throw error; }
}
