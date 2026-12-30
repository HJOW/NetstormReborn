// 실제 Capture 입력·BeginCapture 단추·WebM 파일·실패/반복/종료를 새 배포판에서 확인한다.
// 사용: node elecpj/tools/smoke-capture-command.mjs <압축 해제 폴더> <새 결과 폴더>
/* global window */
import fs from 'node:fs';
import path from 'node:path';
import assert from 'node:assert/strict';
import { spawnSync } from 'node:child_process';
import { createRequire } from 'node:module';
import { launchPackagedTest } from './packaged-test-session.mjs';
import { CAPTURE_COMMAND } from '../../webpj/www/core/game-menu-commands.js';
import { waitForAiUi, clickAiUiLabel } from '../../tools/testing/ai-production-ui.mjs';

// 명시한 배포판과 새 사용자 루트만 사용하며 OS 음량을 읽거나 변경하지 않는다.
const [directoryArgument, outputArgument] = process.argv.slice(2);
if (!directoryArgument || !outputArgument) throw new Error('압축 해제 폴더와 새 결과 폴더를 지정하세요.');
// 배포판 폴더, 결과 폴더, 캡처 저장 폴더 경로를 정한다.
const directory = path.resolve(directoryArgument), output = path.resolve(outputArgument), user = path.join(output, 'UserData'), captures = path.join(user, 'Captures'); fs.mkdirSync(output);
// CommonJS 모듈인 옵션 파일 저장소를 불러온다.
const require = createRequire(import.meta.url), { OptionsFileStore } = require('../main/options-file-store.js');
// 오류, 녹화 정지·트랙 사건, 파일 검사 결과를 모으는 보고서다.
const report = { directory, errors: [], console: [], externalHttp: [], stopEvents: [], trackEvents: [], files: [], normalExits: 0 }; let application, page;

// 같은 사용자 Captures의 실제 파일 목록만 읽는다.
function captureFiles() { return fs.existsSync(captures) ? fs.readdirSync(captures).filter(name => name.endsWith('.webm')).sort() : []; }
// 실제 일반 입력 큐를 사용하고 원래 고정 프레임이 명령을 소비하게 한다.
async function command(argument) { await page.evaluate(({ code, argument }) => window.netstorm._clientInputQueue.pushCommand(code, 0, argument), { code: CAPTURE_COMMAND, argument }); await page.evaluate(() => window.netstorm.stepFixedFrames(5)); }
// 벽시각 동안 실제25ms 프레임을 계속 그려 영상 트랙에 움직이는 게임을 제공한다.
async function animate(milliseconds) {
    const until = Date.now() + milliseconds;
    // 지정한 시간 동안 게임 프레임을 진행해 녹화에 움직임을 담는다.
    while (Date.now() < until) { await page.evaluate(() => window.netstorm.stepFixedFrames(10)); await page.waitForTimeout(40); }
}
// 완료 파일의 영상/게임 소리 트랙과 실제 PCM의 비영 신호를 확인한다.
function verifyMedia(name) {
    const file = path.join(captures, name), probe = spawnSync('ffprobe', ['-v', 'error', '-count_frames', '-show_streams', '-show_format', '-of', 'json', file], { encoding: 'utf8', windowsHide: true });
    assert.equal(probe.status, 0, probe.stderr); const info = JSON.parse(probe.stdout), video = info.streams.find(row => row.codec_type === 'video'), audio = info.streams.find(row => row.codec_type === 'audio');
    assert.ok(video); assert.ok(audio); assert.equal(audio.codec_name, 'opus'); assert.ok(Number(video.nb_read_frames) > 1);
    const decoded = spawnSync('ffmpeg', ['-v', 'error', '-i', file, '-map', '0:a:0', '-f', 'f32le', '-acodec', 'pcm_f32le', '-'], { windowsHide: true, maxBuffer: 16 * 1024 * 1024 });
    assert.equal(decoded.status, 0, decoded.stderr.toString()); let peak = 0, square = 0; const samples = decoded.stdout.length / 4;
    for (let index = 0; index < samples; index += 1) { const value = decoded.stdout.readFloatLE(index * 4); peak = Math.max(peak, Math.abs(value)); square += value * value; } // 실제 게임 출력이 무음 트랙만 있는 경우를 구분한다.
    const rms = Math.sqrt(square / samples), audioDuration = samples / (Number(audio.sample_rate) * audio.channels); assert.ok(samples > 0 && peak > 0.000001 && rms > 0.000001);
    // 무음 구간은 오디오 패킷이 없을 수 있어 녹화 길이는 실제 영상 타임스탬프로 검사한다.
    const timeline = spawnSync('ffprobe', ['-v', 'error', '-select_streams', 'v:0', '-show_packets', '-show_entries', 'packet=pts_time,duration_time', '-of', 'json', file], { encoding: 'utf8', windowsHide: true }); assert.equal(timeline.status, 0, timeline.stderr);
    const packets = JSON.parse(timeline.stdout).packets, last = packets.at(-1), duration = Number(last.pts_time) + Number(last.duration_time ?? 0) - Number(packets[0].pts_time); assert.ok(duration > 1);
    assert.equal(video.width, report.audio.canvas.width); assert.equal(video.height, report.audio.canvas.height);
    return { name, bytes: fs.statSync(file).size, video: { codec: video.codec_name, width: video.width, height: video.height, frames: Number(video.nb_read_frames) }, audio: { codec: audio.codec_name, sampleRate: audio.sample_rate, channels: audio.channels, samples, peak, rms, decodedSeconds: audioDuration }, duration, containerDuration: info.format.duration ?? null };
}
// 완료 다운로드가 디스크에 게시될 때까지 기다리며 기존 파일을 덮지 않는다.
async function awaitFile(count) {
    // 완료된 캡처 파일이 기대 개수만큼 생길 때까지 최대 10초 기다린다.
    for (let attempt = 0; attempt < 100; attempt += 1) { const files = captureFiles(); if (files.length === count && files.every(name => fs.statSync(path.join(captures, name)).size > 0)) return files; await page.waitForTimeout(100); }
    throw new Error('Capture 완료 파일 게시 시간 초과');
}

try {
    new OptionsFileStore(user).setItem('netstorm.settings', JSON.stringify({ version: 1, values: { language: 1, welcomeGiven: 1, tellTips: 0, sound: 1, music: 1, autoDemo: 0 } }));
    application = await launchPackagedTest(directory, user); page = await application.firstWindow(); page.setDefaultTimeout(120000);
    page.on('pageerror', error => report.errors.push(error.stack ?? error.message));
    page.on('console', message => { if (message.type() === 'error') report.errors.push(message.text()); report.console.push({ type: message.type(), text: message.text() }); if (message.text().startsWith('CAPTURE_STOP ')) report.stopEvents.push(JSON.parse(message.text().slice(13))); if (message.text().startsWith('CAPTURE_TRACKS_END ')) report.trackEvents.push(JSON.parse(message.text().slice(19))); });
    page.on('request', request => { if (/^https?:/iu.test(request.url())) report.externalHttp.push(request.url()); });
    await page.goto('netstorm-app://game/index.html?fixed=25&aspect=4:3&lang=english');
    await page.waitForFunction(() => ['title', 'clickToStart'].includes(window.netstorm?.state)); await waitForAiUi(page, () => window.netstorm.state === 'clickToStart'); await page.locator('canvas').click({ position: { x: 1, y: 1 } }); await waitForAiUi(page, () => window.netstorm.state === 'mainMenu');
    await page.evaluate(() => window.netstorm._prepareCampaignAudio());
    await page.evaluate(() => window.netstorm._beginCampaignFromDialog('TheWarBegins')); await waitForAiUi(page, () => window.netstorm._mainMenu.dialog?.buttons?.some(button => button.label === 'Play Mission')); await clickAiUiLabel(page, 'Play Mission');
    report.audio = await page.evaluate(() => ({ state: window.netstorm._audio.context.state, gain: window.netstorm._audio.output.gain?.value ?? null, canvas: { width: window.netstorm._canvas.width, height: window.netstorm._canvas.height } })); assert.equal(report.audio.state, 'running');
    // 실제 인코더/스트림을 관찰한다. 실패 한 건은 생성자 예외 입력이며 성공 장치/결과를 대체하지 않는다.
    await page.evaluate(() => {
        const Original = window.MediaRecorder, observation = { streams: [], recorders: [], failNext: false, warnings: [], finished: [] }; window.netstormCaptureObservation = observation;
        window.MediaRecorder = new Proxy(Original, { construct(target, args, newTarget) {
            const id = observation.streams.push(args[0]) - 1;
            for (const track of args[0].getTracks()) { // 실제 정리의 Track.stop 호출 뒤 상태를 읽는다. DOM stop 사건의 리스너 간 microtask 순서에 기대지 않는다.
                const stop = track.stop; track.stop = function (...values) { const result = stop.apply(this, values); if (!observation.finished[id] && args[0].getTracks().every(current => current.readyState === 'ended')) { observation.finished[id] = true; console.info('CAPTURE_TRACKS_END ' + JSON.stringify({ id, tracks: args[0].getTracks().map(current => ({ kind: current.kind, state: current.readyState })) })); } return result; };
            }
            if (observation.failNext) { observation.failNext = false; throw new Error('Capture test encoder failure'); }
            const recorder = Reflect.construct(target, args, newTarget); observation.recorders.push({ id, recorder });
            recorder.addEventListener('stop', () => console.info('CAPTURE_STOP ' + JSON.stringify({ id, state: recorder.state }))); return recorder;
        } });
        const app = window.netstorm, run = app._runScriptCommand;
        app._runScriptCommand = function (command, ...args) { if (String(command.name).toLowerCase() === 'warning') observation.warnings.push(command.argument); return run.call(this, command, ...args); };
    });
    await command(0);
    report.beginButtons = await page.evaluate(() => window.netstorm._mainMenu.dialog?.buttons?.map(button => ({ label: button.label, command: button.command })) ?? []);
    // 대화창 단추 중 Capture를 시작하는 단추를 찾는다.
    const begin = report.beginButtons.find(button => button.command?.name?.toLowerCase() === 'capture'); assert.ok(begin, 'BeginCapture의 실제 시작 단추');
    await page.screenshot({ path: path.join(output, 'begin-capture.png') }); await clickAiUiLabel(page, begin.label);
    await waitForAiUi(page, () => window.netstormCaptureObservation.recorders.at(-1)?.recorder.state === 'recording');
    // 3.5초 녹화한 뒤 멈추고 첫 파일의 영상과 소리를 검증한다.
    await animate(3500); await command(0); const first = await awaitFile(1); report.files.push(verifyMedia(first[0]));
    // 같은 실제 녹화기를 다시 시작/종료해 중복 다운로드·트랙 누수를 확인한다.
    await command(0); await clickAiUiLabel(page, begin.label); await animate(2500); await command(1); const second = await awaitFile(2); report.files.push(verifyMedia(second.find(name => !first.includes(name))));
    report.afterRepeats = await page.evaluate(() => window.netstormCaptureObservation.streams.map(stream => stream.getTracks().map(track => track.readyState))); assert.ok(report.afterRepeats.flat().every(state => state === 'ended'));
    // 실제 장치가 먼저 종료한 경우도 다음 Capture 명령이 완료 파일을 한 번만 저장한다.
    await command(0); await clickAiUiLabel(page, begin.label); await animate(2000); await page.evaluate(() => window.netstormCaptureObservation.recorders.at(-1).recorder.stop());
    await waitForAiUi(page, () => window.netstormCaptureObservation.streams.at(-1).getTracks().every(track => track.readyState === 'ended'));
    // 세 번째 녹화 파일을 검증하고 안내 창을 닫는다.
    await command(0); const third = await awaitFile(3); report.files.push(verifyMedia(third.find(name => !second.includes(name)))); await clickAiUiLabel(page, 'Cancel');
    await command(0); await clickAiUiLabel(page, 'Cancel'); assert.equal(captureFiles().length, 3, '자동 종료 파일의 중복 저장 금지');
    // 인코더 생성 실패는 원래 Warning 표시와 부분 생성 스트림 반납으로 끝나야 한다.
    await page.evaluate(() => { window.netstormCaptureObservation.failNext = true; }); await command(1);
    report.failureHandling = await page.evaluate(() => ({ warnings: window.netstormCaptureObservation.warnings, board: window.netstorm._campaignProduction.ui.warnings().report(), dialog: window.netstorm._mainMenu.dialog?.content?.styleText ?? '', buttons: window.netstorm._mainMenu.dialog?.buttons?.map(button => button.label) ?? [], tracks: window.netstormCaptureObservation.streams.at(-1).getTracks().map(track => track.readyState), audio: window.netstorm._audio.context.state }));
    assert.ok(report.failureHandling.warnings.includes('Capture test encoder failure')); assert.ok(report.failureHandling.dialog.includes('Capture failed')); assert.ok(report.failureHandling.tracks.every(state => state === 'ended')); assert.equal(report.failureHandling.audio, 'running'); assert.equal(captureFiles().length, 3);
    await page.screenshot({ path: path.join(output, 'capture-warning.png') });
    await clickAiUiLabel(page, report.failureHandling.buttons[0]);
    // 실패 뒤 다시 시작한 활성 녹화를 원래 게임 종료에 맡긴다. 미완료 녹화는 저장하지 않는다.
    await command(1); await animate(1200);
    report.beforeQuit = await page.evaluate(() => ({ id: window.netstormCaptureObservation.recorders.at(-1).id, state: window.netstormCaptureObservation.recorders.at(-1).recorder.state, gain: window.netstorm._audio.output.gain?.value ?? null })); assert.equal(report.beforeQuit.state, 'recording'); assert.equal(report.beforeQuit.gain, report.audio.gain);
    await application.close(); application = null; page = null; report.normalExits += 1;
    // 종료 뒤 파일 수와 녹화 중이던 녹화기의 정지·트랙 반납을 확인한다.
    assert.equal(captureFiles().length, 3); const quitStop = report.stopEvents.find(row => row.id === report.beforeQuit.id), quitTracks = report.trackEvents.find(row => row.id === report.beforeQuit.id); assert.ok(quitStop, '활성 Capture의 실제 종료 사건'); assert.ok(quitTracks?.tracks.every(track => track.state === 'ended'), '실제 녹화 트랙 반납');
    assert.deepEqual(report.errors, []); assert.deepEqual(report.externalHttp, []);
} catch (error) {
    report.failure = error.stack ?? error.message; if (page) { report.failureState = await page.evaluate(() => ({ recorders: window.netstormCaptureObservation?.recorders.map(row => ({ id: row.id, state: row.recorder.state })), tracks: window.netstormCaptureObservation?.streams.map(stream => stream.getTracks().map(track => track.readyState)), warnings: window.netstormCaptureObservation?.warnings, dialog: window.netstorm._mainMenu.dialog?.buttons?.map(button => button.label) ?? [] })).catch(() => null); await page.screenshot({ path: path.join(output, 'failure.png') }).catch(() => {}); } throw error;
} finally {
    if (application) await application.close();
    fs.writeFileSync(path.join(output, 'report.json'), JSON.stringify(report, null, 2) + '\n', 'utf8');
}
