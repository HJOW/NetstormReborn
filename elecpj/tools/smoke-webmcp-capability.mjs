// 실제 Electron 앱의 기본·Chromium 기능 플래그별 Document WebMCP 지원을 관찰한다.
// 사용: node elecpj/tools/smoke-webmcp-capability.mjs 새결과폴더. 실제 창 실행 규칙을 따른다.
/* global window, document, location */
import assert from 'node:assert/strict';
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';
import { fileURLToPath } from 'node:url';
import { enterMainMenu } from '../../tools/testing/enter-main-menu.mjs';

// 테스트에 사용한 Electron·게임 경로와 격리된 결과 경로다.
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const require = createRequire(path.join(root, '../webpj/package.json'));
const { _electron: electron } = require('playwright');
const executablePath = createRequire(path.join(root, 'package.json'))('electron');
const output = path.resolve(process.argv[2] || path.join(root, 'out', 'webmcp-capability-' + Date.now()));
const headerApplication = process.env.NETSTORM_WEBMCP_HEADER_APP ? path.resolve(process.env.NETSTORM_WEBMCP_HEADER_APP) : null;
if (fs.existsSync(output)) throw new Error('새 WebMCP 관측 폴더가 필요합니다.');
fs.mkdirSync(output, { recursive: true });
// 설정별 WebMCP 지원 관찰 결과를 담는 보고서이다.
const report = { output, configurations: [], ok: false };
// 명시적으로 켠 기능과 기본값을 각각 별도 프로세스·사용자 자료에서 확인한다.
const variants = [
    { name: 'default', args: [] },
    { name: 'testing', args: ['--enable-features=WebMCPTesting'] },
    { name: 'origin-default', args: ['--enable-features=WebMCPTesting,OriginAgentClusterDefaultEnabled'] },
    ...(headerApplication ? [{ name: 'testing-header', args: ['--enable-features=WebMCPTesting'], app: headerApplication }] : []),
    { name: 'webmcp', args: ['--enable-features=WebMCP'] },
    { name: 'both', args: ['--enable-features=WebMCP,WebMCPTesting'] },
    { name: 'experimental', args: ['--enable-experimental-web-platform-features'] },
];
try {
    // 각 실험은 이전 창을 종료한 다음에만 새 앱을 실행한다.
    for (const variant of variants.filter(item => !process.env.NETSTORM_WEBMCP_CASE || item.name === process.env.NETSTORM_WEBMCP_CASE)) {
        // 이번 실행 설정의 결과 폴더와 오류, 도구 목록 기록이다.
        const directory = path.join(output, variant.name), state = { name: variant.name, args: variant.args, errors: [], consoleErrors: [], external: [], tools: [] };
        // 설정별 폴더를 만들고 기록을 보고서에 넣은 뒤 앱 핸들을 선언한다.
        fs.mkdirSync(directory); report.configurations.push(state); let application;
        try {
            application = await electron.launch({ executablePath, args: [...variant.args, variant.app ?? root], env: { ...process.env, NETSTORM_USER_DATA: path.join(directory, 'UserData') }, timeout: 30000 });
            // 첫 창을 받아 기본 제한 시간을 90초로 늘린다.
            const page = await application.firstWindow(); page.setDefaultTimeout(90000);
            page.on('pageerror', error => state.errors.push(error.stack ?? error.message));
            page.on('console', message => { if (message.type() === 'error') state.consoleErrors.push(message.text()); });
            page.on('request', request => { if (/^https?:/iu.test(request.url())) state.external.push(request.url()); });
            state.versions = await application.evaluate(() => ({ electron: process.versions.electron, chrome: process.versions.chrome }));
            await enterMainMenu(page);
            state.page = await page.evaluate(() => ({ secure: window.isSecureContext, originAgentCluster: window.originAgentCluster, scheme: location.protocol, documentContext: typeof document.modelContext, registerTool: typeof document.modelContext?.registerTool, navigatorContext: typeof navigator.modelContext, host: Boolean(window.netstorm._agentHost), bridge: window.netstorm._agentBridge?.supported ?? null, node: typeof window.process, require: typeof window.require }));
            // CDP 세션을 열어 WebMCP 도구 등록 알림을 받아 모은다.
            const cdp = await page.context().newCDPSession(page); cdp.on('WebMCP.toolsAdded', event => state.tools.push(...event.tools.map(tool => ({ name: tool.name, frameId: tool.frameId }))));
            try { await cdp.send('WebMCP.enable'); state.cdpEnabled = true; await page.waitForTimeout(500); }
            catch (error) { state.cdpEnabled = false; state.cdpError = error.message; }
            state.page = { ...state.page, ...await page.evaluate(() => ({ host: Boolean(window.netstorm._agentHost), bridge: window.netstorm._agentBridge?.supported ?? null })) };
            await page.screenshot({ path: path.join(directory, 'main-menu.png') });
            assert.deepEqual(state.errors, []); assert.deepEqual(state.external, []); // 등록 오류는 가능성 판정을 위해 원문 그대로 보관한다.
            assert.deepEqual([state.page.node, state.page.require], ['undefined', 'undefined']);
            await cdp.detach();
        } finally { if (application) await application.close(); }
    }
    report.ok = true;
} catch (error) { report.failure = error.stack ?? String(error); process.exitCode = 1; console.error(report.failure); }
finally { fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2), 'utf8'); console.log(JSON.stringify({ output, ok: report.ok, configurations: report.configurations })); }
