// 편집 설치 뒤 옵션·저장 시각·엄격 경과분에 따른 재접속 질문 부모다. 실제 reader/UI는 호출자가 빌린다.

// 원본 double 분 변환 상수와 번역/서식에 전달하는 원문 키다.
const SECONDS_TO_MINUTES = 1 / 60, BUTTONS = '$Button=%s,StateReconnect,0 $Button=%s,DelStateFile,0 ', QUESTION = 'A battle was started %2.1f minutes ago, but was not cleanly exited.  Attempt to reconnect?%s';
// 선택된 실제 장치만 도달한 원문 위치에서 요구한다.
function need(hooks, name, ...args) { if (typeof hooks?.[name] !== 'function') throw new Error('시작 상태 검사의 실제 장치 미연결:' + name); return hooks[name](...args); }

// 옵션0은 다른 장치를 요구하지 않으며 saved0도 wallSeconds/계산 뒤에 판정한다.
export function checkStartupState(hooks) {
    if (!need(hooks, 'configInt', 'startupStateCheck')) return 0;
    const saved = need(hooks, 'readSavedState') | 0, elapsed = need(hooks, 'wallSeconds') - saved, minutes = Math.fround(elapsed * SECONDS_TO_MINUTES);
    if (!saved || !(minutes > 0 && minutes < 45)) return 0;
    const yes = need(hooks, 'translate', 'Yes'), no = need(hooks, 'translate', 'No'), buttons = need(hooks, 'formatButtons', BUTTONS, yes, no);
    const question = need(hooks, 'translate', QUESTION), text = need(hooks, 'formatWarning', question, minutes, buttons);
    need(hooks, 'tell', text, 0, 0); return 1;
}
