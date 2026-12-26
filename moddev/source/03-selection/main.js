// 사제 선택 입력 한 번의 예약·수용·실제 효과를 따로 확인하는 등록 함수다.
export default function registerMod(ns) {
    let pending = false; // 명령 결과를 기다리는 동안 중복 예약을 막는다.
    let accepted = false; // 큐 수용 뒤에는 다시 p를 요청하지 않는다.
    let stopped = false; // 재시도할 수 없는 거부 뒤에는 요청을 멈춘다.
    let reported = false; // 실제 사제 선택은 한 번만 보고한다.

    // 네이티브 파일과 브라우저 Console에서 같은 JSON 접두어를 사용한다.
    function record(value) { ns.log('warn', 'tutorial-03 ' + JSON.stringify(value)); }
    // 입력 소비 후 선택이 자기 소유인지 별도 조회하여 명령 수용과 구별한다.
    function reportSelection() {
        if (!accepted || reported) return;
        const selection = ns.getSelection(); // 개체 ID를 포함하지 않는 대표 선택 사본이다.
        if (selection && selection.owner === ns.getState().localOwner) {
            record({event: 'selection', selection});
            reported = true;
        }
    }
    // 최초 사건에서 이 모드의 실제 적재를 로그로 확인한다.
    ns.on('sessionStart', () => record({event: 'start', state: ns.getState()}));
    // 입력이 가능할 때까지 재시도하되 한 번 큐에 들어간 요청은 반복하지 않는다.
    ns.on('tick', () => {
        reportSelection();
        if (pending || accepted || stopped) return;
        const commandId = ns.commands.selectPriest(); // 일반 p 키의 누름·뗌을 다음 입력 경계에 예약한다.
        pending = true;
        record({event: 'request', commandId});
    });
    // 현재 사건에서는 하나의 명령만 요청하므로 결과 한 건을 검사한다.
    ns.on('commandResult', event => {
        record({event: 'result', results: event.results});
        pending = false;
        const result = event.results[0]; // 앞 사건에서 만든 유일한 명령 결과다.
        if (event.results.length !== 1 || !result) throw new Error('selection-result-count');
        accepted = result.status === 'queued';
        stopped = !accepted && result.code !== 'inputBlocked';
        reportSelection();
    });
}
