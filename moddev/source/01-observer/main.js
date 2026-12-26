// 미션 시작과 게임 시간만 관찰하는 등록 함수다.
export default function registerMod(ns) {
    // 최초 경고로 네이티브 로그 파일을 열고 현재 미션 사본을 기록한다.
    ns.on('sessionStart', () => ns.log('warn', 'tutorial-01 ' + JSON.stringify({event: 'start', state: ns.getState(), players: ns.getPlayers()})));
    // 게임 시계 사건은 벽시계 타이머를 대신한다.
    ns.on('tick', event => ns.log('info', 'tutorial-01 ' + JSON.stringify({event: 'tick', gameSeconds: event.gameSeconds})));
}
