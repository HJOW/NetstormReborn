// 메인 프로세스의 처리되지 않은 예외/Promise 거부를 동기 기록한 뒤 종료한다. renderer 프레임 오류는 기존 복귀 정책을 쓴다.
'use strict';

// runtime/exit 주입은 실제 프로세스를 끝내지 않는 단위 검사용이다. 반환 함수는 자신이 설치한 두 핸들러만 해제한다.
function installCrashLogging({ log, runtime = process, exit }) {
    let handling = false; // 종료 처리 중의 추가 예외가 재귀 로그/게임 재개로 이어지지 않게 한다.
    // 오류 객체를 그대로 보존하며 값형 거부는 cause로 감싼다. 동기 파일 처리가 끝난 다음 종료한다.
    const fatal = (scope, error, context) => {
        if (handling) { exit(2); return; }
        handling = true;
        try { log.record('fatal', scope, '처리되지 않은 메인 프로세스 오류', { error: error instanceof Error ? error : new Error('오류 객체가 아닌 거부 값', { cause: error }), context }); }
        finally { exit(1); }
    };
    // Node가 제공한 발생 경로도 남긴다.
    const uncaught = (error, origin) => fatal('main.uncaught', error, { origin });
    // 거부 원인을 버리지 않고 같은 종료 경계에 기록한다.
    const rejection = (reason) => fatal('main.unhandled-rejection', reason, { origin: 'unhandledRejection' });
    runtime.on('uncaughtException', uncaught); runtime.on('unhandledRejection', rejection);
    return () => { runtime.removeListener('uncaughtException', uncaught); runtime.removeListener('unhandledRejection', rejection); };
}

module.exports = { installCrashLogging };
