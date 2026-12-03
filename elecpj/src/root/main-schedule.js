// R의 현재 예약/즉시 종료·리셋 요청을 같은 장기 시계·라우터에 연결한다. 근거: cpppj/src/root/MainSchedule.cpp.
import { truncateRootSeconds } from './clock.js';

// 현재 예약이 없을 때만 원문 로그/초 절삭/로그인 차단/전체 안내를 완료 순서대로 실행한다. 실제 비동기 직접 receiver를 기다린다.
export async function requestRootSchedule(clock, state, routing, goingDown, seconds, log) {
    if (state.scheduledAt !== 0) return;
    if (typeof log !== 'function') throw new Error('R 예약 요청의 현재 로그 장치 미연결');
    log(0, 'Starting ' + (goingDown ? 'shutdown' : 'reset') + ' in ' + (truncateRootSeconds(seconds / 60) | 0) + ' minutes\n');
    if (!(truncateRootSeconds(seconds) | 0)) {
        await routing.broadcastText('~r~3~EServer is ' + (goingDown ? 'going down' : 'resetting') + ' NOW!!!\n');
        if (goingDown) state.stopRequests = (state.stopRequests + 1) >>> 0; else state.resetRequests = (state.resetRequests + 1) >>> 0;
        return; // 즉시 요청은 예약/차단/마지막 안내 시각을 쓰지 않는다.
    }
    state.scheduledAt = clock.game + seconds; state.goingDown = goingDown; await routing.setLoginBlocked(1); state.lastWarning = clock.game;
    const text = '~r~3~EServer is ' + (state.goingDown ? 'going down' : 'resetting') + ' in ' + (truncateRootSeconds(seconds / 60) | 0) + ' minutes.\n'; // 차단 callback 뒤 현재 선택을 다시 읽는다.
    await routing.broadcastText(text); log(29, text);
}

// MainLoop 생성 전에도 같은 상태를 참조하는 예약 callback만 설치한다. 호출 전에는 로그/시각/연결을 실행하지 않는다.
export function bindRootSchedule(hooks, clock, state, routing, log) { hooks.schedule = (goingDown, seconds) => requestRootSchedule(clock, state, routing, goingDown, seconds, log); }
