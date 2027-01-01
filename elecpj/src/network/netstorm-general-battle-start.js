import { readClientCrtClock } from '../../../webpj/www/core/client-crt-clock.js'; // Subscriber도 게임 밀리초와 독립된 실제 CRT 장치를 사용한다.
// 제품 Client의 같은 파일/장기 자료로 일반 World를 만들고 외부 비동기 State7/8 부모에 연결한다.
import { CampaignGameWorld } from '../../../webpj/www/core/campaign-game-world.js';
import { runCampaignMissionStartingAsync, runCampaignCurrentStartingAsync } from '../../../webpj/www/core/campaign-client-services.js';
import { refreshClientChatRankPrefix, initializeClientChatManager } from '../../../webpj/www/core/client-chat-runtime.js';
import { installGeneralBattleRecoveryContext, generalBattleRecoveryContext, freezePreparedGeneralBattleSeed } from './general-battle-recovery-context.js'; // 같은 실제 전투 캡처/seed/오류 수명을 연결한다.
import { endGeneralBattleModsForState } from './end-general-battle-mods.js'; // 이전 VM의 마지막 오류를 실제 lease 반납 앞에 보존한다.
import { makeGeneralBattleWorldInstall } from './general-battle-world-install.js';
import { makeSavedStateFileWriteHooks } from './saved-state-file-writer.js';
import { makeSubscriberClientServices } from '../../../webpj/www/editor/fort-subscriber-client.js';
import { decodeEditorManagerName } from '../../../webpj/www/editor/new-fort-manager-devices.js';
import { bindNetstormWorldCursor } from '../../../webpj/www/editor/netstorm-editor-ui.js';
import { bindSessionFortFileSave } from '../../../webpj/www/editor/session-fort-file-save.js'; // 일반 Login의 실제 Notify도 같은 보호 Fort writer에 저장한다.

// 공유 Template은 UTF-8 std::string의 각 BYTE를 한 글자로 받으며 실제 OS 경로는 별도 Unicode 문자열이다.
function rawPath(value) { return String.fromCharCode(...new TextEncoder().encode(value)); }
// 제품 진단을 기존 콘솔/공통 로그 경계에 남기며 실패를 빈 성공으로 대체하지 않는다.
function diagnostic(kind, value) { console.info('Netstorm General Battle:', kind, value); }

// 원본에 고정된 기본 BattleFortSpec만 게임 상대 경로로 바꿔 사용자 namespace에 연결한다. 다른 설정 경로의 보호 검사는 그대로 유지한다.
function remoteFortWorkPath(files, data, configured) {
    const shipped = 'c:/ns/d/{local.1}.player{local.2}'; // 원본 기본 서식의 정확한 ASCII 별칭이다. 임의 절대 경로를 축약하지 않는다.
    const spec = String(data.get('BattleFortSpec') ?? '').replaceAll('\\', '/').toLowerCase();
    return files.resolve(spec === shipped && /^c:\\ns\\d\\/iu.test(configured) ? configured.slice(5) : configured);
}

// 앞단 정리가 끝난 현재7에서만 호출한다. 파일 선택/읽기는 실제 Login의 선택 위치까지 지연한다.
export function createNetstormGeneralBattleWorld(app, context, files, savedState, request, network, progress, actions) {
    if (app._campaignWorld || app._clientLocal !== context.local || context.local.state().current[0] !== 7 || !request.starting || request.consumed) throw new Error('제품 일반 World의 같은 현재 State7/정리/요청 계약');
    const paths = context.editor.paths, conversion = context.editor.fortTypeConversion, names = context.editor.fileNames, base = app._campaignGameplayServices();
    if (!paths || !conversion || !names || !app._clientFortBadges) throw new Error('제품 일반 World의 현재 Fort 파일/변환표/장부/이름 고리 누락');
    const subscriber = makeSubscriberClientServices({ configuration: app._gameData, random: app._clientRandom, surface: app._surfaceStorage, unixSeconds: () => app._gameClock.unixSeconds(), clock: () => readClientCrtClock(app, () => app._gameClock.milliseconds()), diagnosticLog: diagnostic });
    // CPP CampaignClientServices.cpp:337처럼 Login reconnectFile을 LanRecovery().NewSession()의 hooks로 바꾼다. 세션이 없으면(Legacy) 원래 파일 factory를 유지한다. (2026-12-09 WB04-E1869)
    const baseReconnect = { wallSeconds: () => app._gameClock.wallSeconds(), assertion: (expression, line) => diagnostic(line, expression) };
    let reconnectFile = null, recoverySession = null;
    try {
        const lease = network.lanRecovery?.().newSession() ?? null;
        if (lease) {
            recoverySession = lease;
            const { hooks } = lease.hooks({ fileNames: names, device: savedState, currentFort: () => app._clientFort.currentBytes() });
            reconnectFile = { ...hooks, ...baseReconnect };
        }
    } catch (error) { recoverySession?.retire(); if (network.hasRealLanRecovery()) throw error; recoverySession = null; reconnectFile = null; } // 출하 IPC 실패를 Legacy 직접 쓰기로 우회하지 않는다.
    if (!reconnectFile) reconnectFile = { ...makeSavedStateFileWriteHooks(names, savedState, () => app._clientFort.currentBytes()), ...baseReconnect };
    // LAN 로그인 타이머는 공통 입력 뒤 프레임에서만 실행하고 Pump는 실제 송수신/시계 동기화만 처리한다.
    const login = { ...app._campaignLoginServices(), ...progress.services(), abortBattle: actions.abortBattle, frameLoginTimer: true, reconnectFile, initializeChat: () => initializeClientChatManager(network.client()), selectReconnectFort: () => network.selectReconnectFort(), // 복구 pending 이름을 고른다(CPP SelectReconnectFortForState, 2026-12-23 EL-9-85)
        queueAlliance: packed => app._clientInputQueue.pushCommand(0x02000122, packed | 0, packed | 0) }; // 같은 입력 DWORD를 원문처럼 두 인자에 쓴다.
    const install = makeGeneralBattleWorldInstall(request), configure = install.configureOwner; let owner = null, world = null; // 실제 생성자가 준비한 같은 전체 owner와 World만 파일·전송 결선까지 빌린다.
    install.configureOwner = current => { configure(current); owner = current; };
    const services = { ...base, ...app._campaignSharedServices(), install: app._campaignInstallServices(), localLogin: login,
        // 이동·줍기·회수는 설치 때 송신 함수를 보관하므로 Login 준비 전부터 같은 World의 실제 Login으로 지연 전달한다.
        carrierRequest: (target, packet) => { if (!world || app._campaignWorld !== world) throw new Error('일반 전투 요청의 현재 World 미연결'); world.session().sendLocalPacket(target, packet); },
        adoptPreparedWorld: true, adoptInitializedPlayers: true, worldInstall: install, missionFortRequest: undefined, recoverySession,
        fortBadges: app._clientFortBadges, fortTypeConversion: conversion, subscriber: { ...subscriber, clock: () => readClientCrtClock(app, () => app._gameClock.milliseconds()) | 0 },
        fortTechnologyUi: () => refreshClientChatRankPrefix(app._campaignChatClient(), app._gameAssets, app._surfaceStorage), cameraCommit: camera => app._commitCampaignCamera(camera),
        missionFortFileSelect: () => { const path = paths.prepareCurrent(); return { fileName: rawPath(path), read: () => paths.read(path) }; },
        missionFortLoad: paths.bindLoad({ wrongName: () => diagnostic('load', '파일명 불일치'), tooManyTypes: () => diagnostic('load', 'TYPE 개수'), rejectFile: raw => files.work.remove(decodeEditorManagerName(raw)) }),
        remoteFortFiles: files.work, remoteFortPath: owner => remoteFortWorkPath(files, app._gameData, network.remoteFortPath(owner)),
    };
    world = new CampaignGameWorld(app._gameAssets, app._gameData.files, {}, app._clientFort.current(), services, { x: app._layout.logicalWidth, y: app._layout.logicalHeight });
    app._campaignWorld = world; // 캡처 설치가 실패해도 실제 부분 World/lease를 기존 정리 경로가 반납한다.
    // 원본 공장의 임시 y400 배치는 비동기 LAN 대기 중에도 그려진다. 호스트 화면 높이의 도킹만 먼저 끝내고 World/입력/생산 대여는 실제 Ready까지 보류한다.
    app._campaignProduction.hud.dockForWorld(); app._campaignProduction.hud.refresh();
    installGeneralBattleRecoveryContext(world, request, recoverySession);
    bindSessionFortFileSave(owner, { get value() { return network.client().readOnlyForts(); } }, files.work.writer()); // 실제 Notify가 선택되기 전 파일/이미지를 만들지 않는다.
    app._campaignWorld = world; app._campaignWorldMissionToken = 0; app._campaignProduction.ui.routeHudModeCommands(true); return world;
}

// 준비/OS 접속의 실제 완료를 기다리며 State 확정·실패 앞의 부분 World를 그대로 보존한다. HUD 완료는 다음 공개 부모가 맡는다.
export function runNetstormLanBattleStarting(app, context, files, savedState, request, network, preparePrefix, publish, createProgress, actions = {}) {
    const local = app._clientLocal; let world = null, progress = null; // 새 HUD의 같은 글자/버퍼를 앞단 정리 뒤에만 빌린다.
    const current = () => { if (app._clientLocal !== local || (world && app._campaignWorld !== world)) throw new Error('제품 일반 State7 대기 중 Client/World 교체'); if (world) void world.session().loaded; }; // 실제 다섯 블록의 추가 검사는 공통 비동기 부모가 수행한다.
    // 1bh 직접 실행은 next 없이 이미 current7이므로 Run하고, 그 밖의 예약은 next7을 Poll한다. source는 메타 인계의 실제 전송 소유자다. (2026-12-18 WB04-E2801)
    const state = context.local.state(), source = actions.source ?? {};
    const starting = state.next[0] !== 7 && state.current[0] === 7 ? runCampaignCurrentStartingAsync : runCampaignMissionStartingAsync;
    return starting(app._campaignStateClient(), async () => {
        const ending = endGeneralBattleModsForState(app); if (ending) { await ending; current(); } // 미실행 MOD 경로는 불필요한 양보 없이 기존 동기 접두를 유지한다.
        preparePrefix(request, source); current(); progress = createProgress(); world = createNetstormGeneralBattleWorld(app, context, files, savedState, request, network, progress, actions); publish(world);
        // MOD 구성이 있으면 고정 seed·입장 정책을 같은 전투 전송에 묶는다. 없으면 기존 no-policy 경로 그대로 둔다. (2026-12-09 WB04-E1848)
        const battleContext = generalBattleRecoveryContext(world), modBattle = battleContext.modBattle, host = request.host ?? Boolean(request.starting.zonePending);
        const wire = await network.createBattleTransport(host ? 'LanHost' : 'LanClient', world, { network: source.network ?? {}, meta: source.meta ?? null, ...(modBattle ? { modAdmission: modBattle.policy() } : {}) }); current(); world.session().bindConnectionTransport(wire, world);
        let preparing; try { preparing = world.prepareLocalConnectionForState(); }
        finally { if (world.session().hasCursorRuntimeForState()) bindNetstormWorldCursor(app, world, false); } // OS 대기/실패에서도 이미 만든 실제 커서는 같은 Renderer/Gump로 반납할 수 있어야 한다.
        await preparing; current();
        freezePreparedGeneralBattleSeed(battleContext, host, () => app._clientRandom.game.state);
    }, (address, port) => { current(); if (!world) throw new Error('제품 State8의 같은 일반 World 누락'); return world.session().connectLocalConnectionForState(address, port); }, current, { progress: (kind, remaining) => { if (!progress) throw new Error('제품 일반 State의 실제 진행 창 미설치'); progress.progress(kind, remaining); } });
}
