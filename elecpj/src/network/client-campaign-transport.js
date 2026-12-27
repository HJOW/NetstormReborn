// CPP MakeClientCampaignTransport의 같은 Client/World·세 장기 owner와 실제 LAN coordinator 인계를 연결한다.
// 생성은 소켓/기록 파일/World를 열지 않는다. 호출자는 반환 뒤 같은 World의 Session에 전송을 대여한다.
import { installClientPacketDefaults } from '../../../webpj/www/core/client-campaign-transport.js';
import { samePointer } from '../../../webpj/www/core/raw-player-core-data.js';
import { ClientFrameClock } from '../../../webpj/www/core/client-frame-clock.js';
import { inheritCompositeMissionTransport } from './composite-mission-transport.js';
import { MissionNetwork } from './mission-network.js';
import { installNativeLoginPacketReceivers, bindNativeLoginPacketReceiver } from './native-login-packet-receivers.js';
import { installClientMetaBattleOptionsReceiver } from './client-meta-battle-options.js';
import { installClientMetaGeometryReceiver } from './client-meta-geometry.js';
import { installClientMetaParticipantObserver } from './client-meta-participant-observer.js';
import {installClientMetaParticipantAddReceiver} from './client-meta-participant-add.js';
import {installClientMetaBattleAddReceiver} from './client-meta-battle-add.js';
import {installClientMetaBattleRemoveReceiver} from './client-meta-battle-remove.js';
import {installClientMetaParticipantNameReceiver} from './client-meta-participant-name.js';
import {installClientMetaBattleDescriptionReceiver} from './client-meta-battle-description.js';
import {installClientMetaSailErrorReceiver} from './client-meta-sail-error.js';
import {installClientMetaParticipantMoveReceiver} from './client-meta-participant-move.js';
import {installClientMetaParticipantRemoveReceiver} from './client-meta-participant-remove.js';
import {installClientMetaPeerAddressReceiver} from './client-meta-peer-address.js';
import {installClientStateBattleStartReceivers} from './client-state-battle-start.js';
import { installNativeGameplayPacketReceivers, bindNativeGameplayPacketReceiver } from './native-gameplay-packet-receivers.js';
import { installNativeConstructionPacketReceivers, bindNativeConstructionPacketReceiver } from './native-construction-packet-receivers.js';
import { installNativeCarrierPacketReceivers, bindNativeCarrierPacketReceiver } from './native-carrier-packet-receivers.js';

// World의 실제 Player base·현재 Client 판본/초기화와 장기 시계를 검사한 뒤 같은 Source를 게시한다.
export function makeClientCampaignTransport(client, role, world, clock, channel, { network = {}, meta = null, modAdmission = null } = {}) {
    if (!world || client.edition !== 'patch1078' || !client.playerRecords().initialized() || !samePointer(world.session().playerRecords(), client.playerRecords().records())) throw new TypeError('현재 Client/World/Player 물리의 복합 전송 수명 계약 오류');
    if (!(clock instanceof ClientFrameClock)) throw new TypeError('일반 전투 전송의 같은 실제 Client 시계 필요');
    const players = client.playerRecords(), game = client.gameplayGlobals(), registry = client.connectionGlobals(), record = client.packetRecordOwner(), runtime = new WeakRef(world), globals = { players, game, clock };
    const log = client.log ?? (text => console.debug(text)); // 현재 Client 진단만 보유하며 지난 World/Front를 보유하지 않는다.
    const hooks = {
        // 새/상속 TCP와 UDP도 같은 실행 장부·실제 지연 분포를 사용한다.
        execution: client.executionLedger(), executionChannel: 'game', delay: client.packetDelays(),
        // 각 송신은 현재 Player base를 다시 빌리고 프레임 고정 사본 대신 현재 벽시각을 읽는다.
        players: () => players.records(), now: () => clock.wallSeconds() >>> 0,
        // 송신 본문 복사 뒤 같은 기록 FILE에 방향1을 쓴다.
        sent: (connection, packet, length) => record.write(true, connection, packet, length),
        // 방향0 기록을 먼저 실행하고 그 뒤 현재 전체 World/Session만 배송 구간에 빌린다. 전투를 떠난 뒤에도 같은 서버 연결을 메타가 이어 쓰므로 반납한 World는 건너뛴다(cpppj의 weak_ptr, 2026-12-28 E3043).
        record: (connection, packet, length) => { record.write(false, connection, packet, length); const current = runtime.deref(); if (current?.isLive()) current.session().recordConnectionPacket(connection, packet); },
        // 원문 종료 표시/진단만 수행하고 물리 close/free는 실제 하위 owner에 남긴다.
        terminate: connection => { connection.flags |= 0x40; log('로컬 미션 연결 종료'); },
        // 노드 owner가 실제 큐/소켓을 닫은 위치의 진단이다.
        close: () => log('로컬 연결 큐/소켓 종료'),
        // 같은 노드가 실제 반납된 위치의 진단이다.
        release: () => log('로컬 연결 반납'),
    };
    const inherited = new MissionNetwork(network), inheritedTcp = Boolean(inherited.tcp), existing = Boolean(inherited.composite);
    const transport = inheritCompositeMissionTransport(role, players.records(), game.server(), hooks, registry, globals, channel, inherited);
    if (!existing && modAdmission && !inheritedTcp) transport.setModAdmission(modAdmission); // 기존 coordinator/TCP의 고정 정책을 덮지 않는다.
    transport.bindMetaSource(meta); registry.packetSources().publishComposite(transport);
    installClientPacketDefaults(client, transport.dispatch); // bindSession보다 먼저 공통 기본 F/관찰기/metadata를 채운다.
    installClientMetaBattleOptionsReceiver(client, transport.dispatch);
    installClientStateBattleStartReceivers(client, transport.dispatch); // 1ah/1bh 전투 시작 수신(2026-12-18 E2801).
    installClientMetaGeometryReceiver(client, transport.dispatch);
    installClientMetaParticipantObserver(client, transport.dispatch);installClientMetaParticipantAddReceiver(client, transport.dispatch);installClientMetaBattleAddReceiver(client, transport.dispatch);installClientMetaBattleRemoveReceiver(client, transport.dispatch);installClientMetaParticipantNameReceiver(client, transport.dispatch);installClientMetaPeerAddressReceiver(client, transport.dispatch);installClientMetaBattleDescriptionReceiver(client, transport.dispatch);installClientMetaSailErrorReceiver(client, transport.dispatch);installClientMetaParticipantMoveReceiver(client, transport.dispatch);installClientMetaParticipantRemoveReceiver(client, transport.dispatch);
    // 원문처럼 Native 장기 장치가 없는 저장소의 제품 전송에는 Native 수신기를 설치하지 않으며 typed 기본표만 둔다. (2026-12-09 WB04-E1840)
    if (client.surfaceStorage()?.usesNativeTransmissionDevices?.() ?? false) {
        installNativeLoginPacketReceivers(client, transport.dispatch);
        // 실제 Native 기본표를 설치한 공장만 같은 F의 대여 장치를 제공한다. 독립 typed 전송에는 이 장치를 합성하지 않는다.
        transport.bindLoginPacketReceiver = type => bindNativeLoginPacketReceiver(transport.dispatch, type);
        installNativeGameplayPacketReceivers(client, transport.dispatch);
        transport.bindGameplayPacketReceiver = type => bindNativeGameplayPacketReceiver(transport.dispatch, type); // 실제 설치한26F의 같은 대여 장치다.
        installNativeConstructionPacketReceivers(client, transport.dispatch);
        transport.bindConstructionPacketReceiver = type => bindNativeConstructionPacketReceiver(transport.dispatch, type); // 실제 설치한 같은8F만 caller가 대여한다.
        installNativeCarrierPacketReceivers(client, transport.dispatch);
        transport.bindCarrierPacketReceiver = type => bindNativeCarrierPacketReceiver(transport.dispatch, type); // 같은 장기 표의 Carrier15F만 대여한다.
    }
    return transport;
}
