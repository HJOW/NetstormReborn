// 배포 시험용 종료 관측이다. 제품 종료 기한과 요청 방법은 packaged-test-session의 close가 정한다.
import { performance } from 'node:perf_hooks';

// 종료 요청부터 실제 자식의 exit, 창과 검사 연결의 반납, close 호출의 완료를 같은 시계로 잰다.
// inspect는 자기 창 프로세스 비동기 조회, saveDelay는 반환이 지연될 때에도 남길 중간 기록 저장에 쓴다.
export async function observePackagedExit(session, page, { slowMs, inspect, saveDelay }) {
    const browser = page.context().browser(); // 이 페이지에 연결한 CDP 클라이언트다.
    const sample = { pid: session.pid, pageClosedMs: null, disconnectedMs: null, closeMs: null, ms: null };
    const start = performance.now(); // 음수 보정이나 벽시계 조정을 피하는 경과 시각 원점이다.
    const elapsed = () => Math.round(performance.now() - start); // 한 요청에서 지난 밀리초를 돌려준다.
    const pageClosed = () => { sample.pageClosedMs = elapsed(); }; // 렌더러 페이지의 close 관측값이다.
    const disconnected = () => { sample.disconnectedMs = elapsed(); }; // 브라우저 검사 연결의 disconnected 관측값이다.
    page.once('close', pageClosed);
    browser.once('disconnected', disconnected);
    // 게임이 먼저 끝나도 Playwright 연결 반납이 멈추면 느린 표본에 포함한다.
    const exited = session.exited.then(result => { sample.ms = elapsed(); sample.result = result; });
    let pending; // 제품과 연결이 모두 끝난 뒤에만 느린 조회의 수거를 기다린다.
    // 중간 기록 실패는 정상 종료 요청의 흐름을 끊지 않고 최종 실패 판정에 전달한다.
    const record = () => {
        try { saveDelay(sample); } catch (error) { sample.recordError = error.message; }
    };
    const watch = setTimeout(() => {
        sample.delay = { atMs: elapsed(), exited: sample.ms !== null, pageClosed: page.isClosed(), connected: browser.isConnected(), closeReturned: sample.closeMs !== null };
        record();
        // OS 조회를 기다리는 동안에도 창·소켓·exit 콜백이 계속 동작해야 한다.
        pending = Promise.resolve().then(() => inspect(session.pid)).then(rows => {
            sample.alive = rows;
        }).catch(error => { sample.inspectionError = error.message; }).finally(() => {
            sample.inspectedMs = elapsed();
            record();
        });
    }, slowMs);
    try {
        try { await session.close(); } catch (error) { sample.error = error.message; }
        sample.closeMs = elapsed();
        await exited;
    } finally {
        clearTimeout(watch);
        page.off('close', pageClosed);
        browser.off('disconnected', disconnected);
    }
    await pending;
    return sample;
}
