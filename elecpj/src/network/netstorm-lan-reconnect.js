// CPP UberGump::PollConnectionHealth + RequestBattleReconnect(false)의 제품 조립을 옮긴다.
// 끊김 감시→서버 장애 저장→재접속 읽기→후보 선택의 조립을 제공한다.
// 서버 인수는 World의 Session.takeServerForState()로 연결했고(EL-9e3c1a), 원격 요청은 대기실 반납·Zone 보존 뒤 공통 호스트 큐에 게시한다(EL-9e3c1b).
// 출하 복구·일반 입력/시작 질문 Yes·입력 뒤 감시 caller를 연결했다. 두 Client 전체 복원은 후속 단위다.
// (2026-12-09: EL-9e3c1 진행 중)
import { pollClientConnectionHealth } from '../../../webpj/www/core/client-connection-health.js';
import { reconnectBattle } from './raw-battle-reconnect.js';
import { ReconnectReadRejected, rejectColdReconnectTakeover } from './raw-reconnect-request.js';

// 선택된 실제 장치만 요구한다. 호출 전 상태를 되돌리지 않는다.
function need(devices, name) {
    if (!devices || typeof devices[name] !== 'function') throw new Error(`재접속 제품 장치 미연결:${name}`);
    return devices[name];
}

// CPP RequestBattleReconnect(reloadFile)의 자동/저장 재접속 상당이다. 끊긴 서버의 takeover 인계와 원격 후보 요청을 만든다.
// app: 제품 앱(로컬/구독자/Player 전역 읽기). network: 제품 Client(복구 owner·전송·저장). world: 현재 전투 World|null.
// reloadFile: StateReconnect는 true, ForceServerDeath·자동 연결 감시는 false다.
// savedState: { fileNames, device } — 결과별 삭제 거래용이며 fallthrough에서만 사용한다.
// routes: 대기실 광고 경로(LanBattleRoutes)|null — 준비 캡슐 routes가 있으면 그것을 우선한다.
// devices: { closeAll(), setHandle(name), gamePort(), localSp(), checking(), assertion(expr, line),
//   serialAlive(serial), tellNotRestart(), log(line), remoteSelected(owner, subscriber), modBattle }.
//   closeAll/setHandle/localSp/assertion/serialAlive/tellNotRestart는 호출된 갈래에서만 요구한다. 서버 인수는 World의 Session.takeServerForState()를 쓴다(주입 없음).
//   checking은 없으면 거짓이며, log는 없으면 버리고, remoteSelected/modBattle은 없어도 된다.
// 반환: { remote:false, rejected:false } (인계·일반 실패) | { remote:false, rejected:true, failure } (거절·복구) |
//   { remote:true, rejected:false, request, next } (원격 요청 인계).
export function requestLanBattleReconnect({ app, network, world, reloadFile = false, savedState = null, routes = null, devices = {} }) {
    if (typeof reloadFile !== 'boolean') throw new TypeError('재접속 reloadFile은 boolean이어야 함');
    if (!app || !network) throw new TypeError('재접속 요청의 실제 앱/Client 누락');
    if (world?.session().connectionCallbackActive()) throw new Error('재접속 요청의 callback 재진입');
    const recovery = network.lanRecovery();
    const battleContext = network.lanBattleContext?.() ?? null; // 현재 World의 합의 사본을 읽기 전에 캡처한다.
    const modBattle = battleContext?.modBattle ?? devices.modBattle ?? null, battleRoutes = battleContext?.routes ?? routes;
    const local = app._clientLocal, subscriber = app._clientSubscriber, players = app._clientPlayers;
    if (!local || !subscriber || !players) throw new TypeError('재접속 요청의 실제 로컬/구독자/Player 누락');
    const state = local.state();
    const beforeCurrent = state.current.slice();
    let takeover = null; // 실제 State15 OS 완료를 상위 입력/프레임에 반환한다.
    const hooks = {
        battleFinished: () => Boolean(world && world.session().battleFinished()),
        closeAll: () => need(devices, 'closeAll')(),
        readSaved: () => {
            if (!network.hasRealLanRecovery()) { recovery.reject('missingNativeCheckpoint'); throw new ReconnectReadRejected('missingNativeCheckpoint'); }
            const value = recovery.readSaved(modBattle?.diagnostics() ?? null, battleContext?.battleId ?? 0, battleRoutes);
            if (recovery.absent()) recovery.reject('missingNativeCheckpoint');
            if (recovery.rejected()) throw new ReconnectReadRejected('readSaved 거부');
            return value;
        },
        takeServer: () => {
            const session = world?.session?.() ?? null;
            const owns = Boolean(world) && Boolean(app._surfaceStorage.ownerMode.battle) && !app._clientGuide?.current?.() && session !== null && session.localConnectionReady();
            if (!owns) rejectColdReconnectTakeover(recovery);
            if (!world) throw new Error('현재15 서버 인수의 실제 World 없음');
            // EL-9e3c1a: 주입 장치 대신 실제 Session의 State15 진입을 쓴다. 반납된 Session은 여기서 거부된다.
            takeover = world.session().takeServerForState(() => { if (app._campaignWorld !== world || app._clientLocal !== local) throw new Error('재접속 인수 중 앱/World 교체'); });
        },
        deleteSaved: () => {
            if (!savedState) throw new Error('재접속 제품 장치 미연결:deleteSaved');
            return network.deleteSavedStateCheckpoint(savedState.fileNames, savedState.device);
        },
        setHandle: (name) => need(devices, 'setHandle')(name),
        gamePort: () => (typeof devices.gamePort === 'function' ? devices.gamePort() : network.client().gameplayGlobals().gameServerPort().value),
        localSp: () => need(devices, 'localSp')(),
        checking: () => (typeof devices.checking === 'function' ? devices.checking() : false),
        assertion: (expression, line) => need(devices, 'assertion')(expression, line),
        serialAlive: (serial) => need(devices, 'serialAlive')(serial),
        tellNotRestart: () => need(devices, 'tellNotRestart')(),
        log: (...args) => { if (typeof devices.log === 'function') devices.log(...args); },
    };
    let remoteSubscriber = null;
    hooks.remoteSelected = (owner, subscriberId) => { remoteSubscriber = subscriberId; if (typeof devices.remoteSelected === 'function') devices.remoteSelected(owner, subscriberId); };
    const globals = {
        state: { current: state.current, next: state.next },
        abortPending: local.abortPending().value,
        scriptBreak: local.scriptBreak(),
        sourceType: local.sourceType(),
        mySubscriber: subscriber.mySubscriber(),
        // CPP BattleReconnectGlobals의 const 참조처럼 저장 읽기(readSaved) 뒤 같은 복구 슬롯을 다시 읽는다. 값 사본이면 냉시작 재접속이 읽기 전 값(미설정)을 쓴다. (2026-12-23 EL-9-85)
        get restoreOwner() { return local.restoreOwner().value; },
        get restoreSubscriber() { return local.restoreSubscriber().value; },
        previousHandle: local.previousHandle(),
        handle: subscriber.handle(),
        noRestartSerial: local.noRestartSerial(),
        players: () => players.records(),
    };
    let remote;
    try {
        remote = reconnectBattle(reloadFile, globals, hooks);
    } catch (error) {
        if (!(error instanceof ReconnectReadRejected)) throw error;
        state.current.set(beforeCurrent);
        state.next[0] = 0;
        const failure = network.postRecoveryReadFailure();
        return { remote: false, rejected: true, failure };
    }
    if (!remote) return takeover?.then ? takeover.then(() => ({ remote: false, rejected: false })) : { remote: false, rejected: false };
    const { next, request } = network.postReconnectBattleWorld({ prepared: recovery.prepared, routes: battleRoutes, remoteSubscriber, modBattle });
    return { remote: true, rejected: false, request, next };
}

// CPP UberGump::PollConnectionHealth의 제품 감시 상당이다. 끊기면 위 요청 조립까지 한 번에 수행한다.
// world: 현재 전투 World|null. devices: 위 요청 조립의 장치와 감시 status(kind, player)를 함께 받는다.
// 반환 { triggered, requested }: triggered가 거짓이면 requested는 null이며, 참이면 위 요청 결과가 든다.
export function pollLanBattleReconnect({ app, network, world, devices = {}, savedState = null, routes = null }) {
    if (!app || !network) throw new TypeError('연결 감시의 실제 앱/Client 누락');
    const client = network.client();
    // 공유 감시는 판본 함수와 프레임 시계를 요구하므로 제품 Client의 값과 같은 시계를 연결한다.
    const healthClient = { ...client, edition: () => client.edition, time: () => network.time() };
    const currentWorld = () => world;
    let requested = null;
    let triggered = false;
    const pending = pollClientConnectionHealth(healthClient, currentWorld, {
        status: devices.status,
        saveServerFailure: () => { const current = world; if (!current) throw new Error('서버 장애 저장의 실제 World 없음'); current.session().saveServerFailure(); },
        reconnect: () => { triggered = true; const result = requestLanBattleReconnect({ app, network, world, savedState, routes, devices }); return result?.then ? result.then(value => { requested = value; }) : (requested = result); },
    });
    return pending?.then ? pending.then(() => ({ triggered, requested })) : { triggered, requested };
}
