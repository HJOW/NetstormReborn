// World 없는 메인 메뉴도 CPP 주루프의 장기 다리 스캔·Gump·Kernel·자원/종료 진단을 같은 Client에서 실행한다.
import { runClientBridgeDecay } from './client-bridge-decay.js';
import { runBattleResourceFrame } from './raw-battle-resource-frame.js';
import { worldGeyserBudget } from './raw-world-geyser-bounds.js';
import { pollClientBattleCompletion } from './client-battle-completion.js';

// 현재 장기 소유자만 빌린다. 설치된 World의 세션 프레임을 메뉴 경로로 중복 실행하지 않는다.
function client(app) {
    if (app._campaignWorld || !app._surfaceStorage || !app._clientGameplay || !app._clientLocal || !app._clientPlayers || !app._clientKernel || !app._clientGump || !app._gameClock || !app._gameData) throw new Error('메뉴 프레임의 실제 World 없는 Client 수명 누락');
    return {
        edition: () => app._surfaceStorage.pool.edition, surfaceStorage: () => app._surfaceStorage, surfaceStorageIfInitialized: () => app._surfaceStorage,
        gameplayGlobals: () => app._clientGameplay, localStateGlobals: () => app._clientLocal, playerRecords: () => app._clientPlayers,
        connectionGlobals: () => app._clientConnections, time: () => app._gameClock.time(), paused: () => app._gameClock.paused(), wallSeconds: () => app._gameClock.wallSeconds(), input: () => app._clientInputQueue,
    };
}

// 주변음/바람 뒤·SceneMusic 앞의 원래 위치다. 실제 후보만 현재 gameplay의 Session 칸 처리기에 전달한다.
export function runNetstormMenuBridgeDecay(app) { runClientBridgeDecay(client(app)); }

// SceneMusic 뒤의 공통 삭제·Idle·Kernel과 자원/종료 프레임이다. 선택되지 않은 World 생성 효과를 빈 성공으로 채우지 않는다.
export function runNetstormMenuKernelFrame(app) {
    const current = client(app), game = app._clientGameplay, storage = app._surfaceStorage, local = app._clientLocal, options = game.battleOptionsOwner(), aux = game.gameAux();
    app._clientGump.lifetime().cleanup(); app._clientGump.idle(); app._clientKernel.runFrame();
    runBattleResourceFrame({ aux, loginEnd: () => local.loginEnd().value, now: () => app._gameClock.time().game, boss: () => game.authority().boss,
        battle: () => storage.ownerMode.battle, single: () => game.world.missionPost, editor: () => game.world.editor, owner: () => game.player.battleOwner, options, players: () => app._clientPlayers.records() }, {
        predictable: () => app._gameData.readInt('predictableGeysers', 0).value === 1, wallSeconds: () => app._gameClock.wallSeconds(),
        budget: () => worldGeyserBudget(storage.ownerMode.battle, app._clientPlayers.records(), options, 0, true), geyserCount: () => storage.sidLists.geysers.readCount(),
        typeCost: () => { if (aux.geyserType >= storage.types.length) throw new RangeError('메뉴 자원 프레임의 현재 TYPE 범위'); return storage.types[aux.geyserType].cost; },
    });
    pollClientBattleCompletion(current); // 비전투 메뉴도 실제 Player 네 쌍의 SID 진단을 먼저 실행한다.
}
