// CPP UberReconnect의 실제 장기 Client 장치를 일반 입력/감시 부모에 대여한다.
import { displayTextCodec } from '../../../webpj/www/assets/display-text.js';
import { RawUberRootLookup } from '../../../webpj/www/ui/raw-uber-root-lookup.js';

// 생성은 파일/연결/창/SP를 읽지 않는다. 각 효과는 선택된 갈래에서 현재 앱을 확인한 뒤 실행한다.
export function makeNetstormReconnectDevices(app, network, tellNotRestart) {
    const local = app._clientLocal, connections = app._clientConnections; // 같은 요청 세대의 실제 Client 소유자다.
    const live = () => { if (app._clientLocal !== local || app._clientConnections !== connections) throw new Error('교체한 재접속 Client 장치'); network.client(); }; // 새 세대에 이전 입력 효과를 쓰지 않는다.
    return {
        closeAll: () => { live(); connections.closeAll(); },
        setHandle: name => { live(); app._gameData.set('fort.mySubHandle', displayTextCodec.decode(Uint8Array.from(name, letter => letter.charCodeAt(0)))); },
        localSp: () => { live(); const player = app._clientGameplay.player; if (!player.playerKnown) return 0; const bits = new Uint32Array([app._clientSp.store().get(player.battleOwner)]); return new Float32Array(bits.buffer)[0]; },
        checking: () => { live(); return Boolean(app._clientGameplay.aiDebug().checking().value); },
        assertion: (expression, line) => { live(); app._surfaceStorage.assertDisplay(expression, '.\\State.cpp', line); },
        serialAlive: serial => { live(); return Boolean(new RawUberRootLookup(app._clientGump).reference(serial)); },
        tellNotRestart: () => { live(); if (typeof tellNotRestart !== 'function') throw new Error('재접속의 실제 NotRestart 창 미연결'); return tellNotRestart(); },
        log: text => { live(); network.client().writeDiagnosticLog(0x1d, text); },
    };
}
