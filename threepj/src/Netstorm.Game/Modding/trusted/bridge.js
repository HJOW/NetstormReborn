// 이 모드 인스턴스의 구독/사본/독립 RNG를 호스트 closure 안에 보관한다.
let runtime = null;
// 현재 공개 log 함수도 호스트 closure 안에서만 보관한다.
let log = null;
// C++ Json의 키 정렬을 공개 레코드의 계약 순서로 되돌린다. 미지정 필드도 보존해 원래 검증이 거절하게 한다.
function ordered(value, names) {
    if (value === null || typeof value !== 'object' || Array.isArray(value)) return value;
    const result = Object.create(null);
    // 계약 필드의 누락을 메우지 않고 실제 있는 값만 옮긴다.
    for (const name of names) if (Object.hasOwn(value, name)) result[name] = value[name];
    // 부정한 추가 필드를 지워 검증을 우회하지 않는다.
    for (const name of Object.keys(value)) if (!Object.hasOwn(result, name)) result[name] = value[name];
    return result;
}
// 공개 조회 레코드의 JSON.stringify 순서를 WB의 실제 사본 생성 순서와 맞춘다.
function orderedSnapshot(input) {
    const result = ordered(input, ['state', 'players', 'selection']);
    if (result === null || typeof result !== 'object' || Array.isArray(result)) return result;
    if (Object.hasOwn(result, 'state')) {
        result.state = ordered(result.state, ['sessionId', 'mission', 'gameSeconds', 'localOwner', 'paused', 'logicalSize', 'mapRect']);
        if (result.state !== null && typeof result.state === 'object' && !Array.isArray(result.state)) {
            if (Object.hasOwn(result.state, 'logicalSize')) result.state.logicalSize = ordered(result.state.logicalSize, ['width', 'height']);
            if (Object.hasOwn(result.state, 'mapRect')) result.state.mapRect = ordered(result.state.mapRect, ['left', 'top', 'right', 'bottom']);
        }
    }
    if (Array.isArray(result.players)) result.players = result.players.map(player => ordered(player, ['owner', 'stormPower', 'allies']));
    if (Object.hasOwn(result, 'selection')) result.selection = ordered(result.selection, ['typeId', 'owner', 'health']);
    return result;
}
// 명령 결과의 원래 요청 번호·상태 필드 순서를 보존한다.
function orderedEvent(input) {
    const result = ordered(input, ['name', 'sequence', 'sessionId', 'mission', 'gameSeconds', 'results', 'reason']);
    if (result !== null && typeof result === 'object' && Array.isArray(result.results)) result.results = result.results.map(item => ordered(item, ['eventSequence', 'commandId', 'status', 'code']));
    return result;
}
// C++이 보관한 함수다. guest 전역에는 이름/참조를 내보내지 않는다.
export default function invoke(request) {
    if (request.op === 'register') {
        runtime = new ModRuntime({ modId: request.modId, sessionSeed: request.sessionSeed });
        return runtime.register(api => { log = api.log; return withModLog(log, () => registerMod(api)); });
    }
    if (request.op === 'dispatch' && runtime) return withModLog(log, () => runtime.dispatch(orderedEvent(request.event), orderedSnapshot(request.snapshot)));
    throw new Error('모드 실행 요청 순서 오류');
}
