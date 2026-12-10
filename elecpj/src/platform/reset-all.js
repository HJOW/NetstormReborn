// 파일 초기화 성공 뒤 종료하며 확인 창의 마지막 안내 줄도 같은 동작으로 맞춘다. Node API는 사용하지 않는다.

// C++가 사용하는 확정된 종료 문장이다. 기존 웹 번역/모드 삭제 안내/확정·취소 단추는 유지한다.
const CLOSING_LINES = Object.freeze({ english: 'The game will close after resetting.', korean: '초기화 후 게임을 종료합니다.', japanese: 'リセット後にゲームを終了します。', german: 'Das Spiel wird nach dem Zurücksetzen geschlossen.', french: 'Le jeu se fermera après la réinitialisation.', spanish: 'El juego se cerrará después de reiniciarse.' });

// ResetAll 본문에서 첫 단추 바로 앞의 재로딩 안내만 종료 안내로 바꾼다. 다른 Tell은 호출자가 전달하지 않는다.
export function presentResetAll(body, language) {
    const lines = body.split('\n'), button = lines.findIndex((line) => line.startsWith('$Button='));
    if (button < 1) throw new Error('전체 초기화 확인 창의 단추가 없습니다.');
    lines[button - 1] = CLOSING_LINES[language] || CLOSING_LINES.english;
    return lines.join('\n');
}

// 종료는 동기 파일 초기화의 성공 뒤에만 요청한다. main의 쓰기 가드가 늦은 모드 저장을 차단한다.
export function createResetExtensions(host, beforeReset = null) {
    if (typeof host.resetAll !== 'function' || typeof host.quit !== 'function') throw new TypeError('초기화/종료 호스트 계약이 필요합니다.');
    if (beforeReset !== null && typeof beforeReset !== 'function') throw new TypeError('초기화 전 반납 장치 계약 위반');
    // 호스트 삭제/종료는 같은 앱의 MOD/복구 반납이 실제로 끝난 뒤에만 수행한다.
    const finish = () => { host.resetAll(); return host.quit(); };
    return { 'settings.resetAll': app => { const pending = beforeReset?.(app); return pending?.then ? pending.then(finish) : finish(); }, 'presentation.resetAll': presentResetAll };
}

