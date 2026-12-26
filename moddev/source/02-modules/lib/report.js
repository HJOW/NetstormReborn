// 공개 사본과 모드 전용 난수만 읽고 게임 입력은 만들지 않는 보고 함수다.
export function report(ns, event, level) {
    const state = ns.getState(); // 이 사건 경계의 논리 화면과 게임 시각 사본이다.
    ns.log(level, 'tutorial-02 ' + JSON.stringify({event, gameSeconds: state.gameSeconds, selection: ns.getSelection(), sample: ns.randomInt(100)}));
}
