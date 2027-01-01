// CPP InstallPreparedFortState가 같은 Client owner를 명시 선택하는 서비스 조립이다. 실제 게임 계산/파일/UI 장치는 base가 제공한다.
import { makeExistingEditorWorldInstall } from './existing-editor-world-install.js';
import { clientPacketSources } from './client-packet-sources.js';
import { EditorLocalTransport } from './editor-local-transport.js';

// 같은1620BYTE의 주소·폭을 비교하며 새로 할당한 Player나 복사본을 원래 전송에 연결하지 않는다.
function samePlayers(first, second) { return first instanceof Uint8Array && second instanceof Uint8Array && first.length === 1620 && second.length === first.length && first.buffer === second.buffer && first.byteOffset === second.byteOffset; }

// Native prefix 뒤 같은 Client 자료만 빌린다. base의 미션 로그인은 CPP의 localLogin.reset처럼 제거하며 전송을 다시 열지 않는다.
export function makePreparedEditorClientServices(context, base = {}) {
    const { gameplay, storage, local, players, coreData, random, spGlobals, kernel, connections, templates, kencloud, activity, client } = context;
    const wire = context.editor?.transport, chat = client.chatWindowGlobals(); // 조립 시 선택한 실제 장기 전송/Chat owner를 값으로 보관한다.
    if (!(wire instanceof EditorLocalTransport) || !wire.clientAlive || wire.registry !== connections || !samePlayers(wire.players, players.records()) || clientPacketSources(connections).resolve(wire.client)?.device !== wire) throw new Error('준비 Editor 서비스의 같은 실제 Player/연결표/공개된 전송 계약');
    if (storage.authority !== gameplay.authority() || storage.gameAux !== gameplay.gameAux() || !storage.processes.usesKernel(kernel) || players.boundCoreData() !== coreData || spGlobals?.randomGlobals() !== random || spGlobals.store() !== context.sp || !context.sp.initialized || gameplay.subscribers() !== context.subscribers) throw new Error('준비 Editor 서비스의 같은 실제 Client owner 계약');
    const extension = makeExistingEditorWorldInstall({ adoptPrepared: true }); // 이 서비스만 소비할 실제 한 번의 설치 수명이다.
    return {
        ...base,
        adoptPreparedWorld: true, adoptInitializedPlayers: true, deferInstallation: true, localLogin: undefined, worldInstall: extension,
        gameplayGlobals: gameplay, surfaceStorage: storage, localStateGlobals: local, subscriberGlobals: context.subscribers, playerRecords: players, coreDataGlobals: coreData,
        randomGlobals: random, spGlobals, processKernel: kernel, templateStorage: templates, missionOptions: context.missionOptions, kencloudGlobals: kencloud, connectionRegistry: connections, connectionActivityGlobals: activity, chatGlobals: chat,
        // 실제 외곽 Player 준비 뒤 호출되어도 조립 때 선택한 같은 물리/전송만 돌려준다.
        packetTransport: ({ players: selectedPlayers, registry }) => {
            if (!samePlayers(selectedPlayers, wire.players) || registry !== connections) throw new Error('준비 Editor Session의 같은 실제 선택 전송 계약');
            return wire;
        },
    };
}
