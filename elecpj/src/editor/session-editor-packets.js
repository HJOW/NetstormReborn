// CPP CommitExistingEditorInstall의 수신 충돌 검사/실제 Session 명령 등록을 같은 최종 State 확정 경계에 연결한다.
import { withCampaignInstallingPacketRegistration } from '../../../webpj/www/core/raw-campaign-packet-transport.js';
import { registerConnectionActivity } from '../../../webpj/www/core/raw-connection-activity.js';
import { registerChatPacket } from '../../../webpj/www/ui/raw-chat-relay.js';
import { registerBattleLeavePacket } from '../../../webpj/www/core/raw-battle-leave.js';
import { isExistingFortEntry } from './existing-fort-entry.js';

// CPP의 현재50개 Session 게임 수신 타입이다. Chat/활동/전투 이탈은 별도 고정 본문 조건으로 확인한다.
export const EDITOR_GAMEPLAY_MESSAGES = Object.freeze([0x77, 0x79, 0x6f, 0x51, 0x5b, 0x40, 0x4f, 0x50, 0x60, 0x61, 0x5c, 0x5f, 0x7d, 0x6d, 0x75, 0x76, 0x3e, 0x3f, 0x54, 0x58, 0x6b, 0x6c, 0x70, 0x2f, 0x2c, 0x7a, 0x4a, 0x4b, 0x2d, 0x2e, 0x53, 0x62, 0x6a, 0x65, 0x7e, 0x3a, 0x38, 0x73, 0x74, 0x39, 0x86, 0x3b, 0x3c, 0x37, 0x30, 0x33, 0x34, 0x35, 0x31, 0x32]);
// 장기 기본 Chat/활동/전투 이탈 수신기에만 허용할 원문 주소다.
const GLOBAL_RECEIVERS = Object.freeze([[0x41, 0x0042dc90], [0x64, 0x004b6180], [0x52, 0x004a71a0]]);

// 같은 실제 전역/Registry와 현재 UI 수신만 빌린다. 다른 subscriber LAN 중계는 기존 공유 구현의 후속 경계를 유지한다.
function chatDevices(owner, session, registry) {
    return {
        address: (sender) => { session.world(); return registry.address(sender | 0); },
        read: (address) => {
            session.world();
            if (address === 0x594fbc) return Number(owner.core.ownerMode.battle);
            if (address === 0x540bc0) return Number(owner.core.processState.server);
            if (address === 0x540c74) return owner.globals.mySubscriber;
            throw new RangeError('Chat 중계의 실제 Session 전역 없음');
        },
        receive: (packet) => { session.world(); if (typeof owner.services.chatReceive !== 'function') throw new Error('Chat 중계의 실제 UI 수신 미연결'); owner.services.chatReceive(packet); },
        assertion: (line) => console.error(`Chat 패킷 원본 진단: ${line}`),
    };
}

// UI helper가 실제36DWORD ret 증빙을 확인한 뒤 호출한다. loaded는 이 함수가 정상 복귀한 뒤 caller만 쓴다.
export function registerSessionEditorPackets(owner) {
    const session = owner.gameplayGlobals.requireSession(), channel = owner.packetTransport, state = owner.localStateGlobals.state();
    if (!channel?.active || owner.loaded || session.world() !== owner.world || !isExistingFortEntry(state.phase[0], owner.services.adoptMainMenuFort) || state.current[0] || state.immediate[0] || state.next[0] !== (state.phase[0] === 6 ? 0 : 4)) throw new Error('편집 수신 등록의 같은 실제 Session/State ret/편집 다음4·일반 복귀 다음0 계약');
    const dispatch = channel.dispatch, table = dispatch.registrations;
    // 모든 충돌은 첫 등록 쓰기 전에 검사한다. 다른 짧은 owner와 임대된 수신기는 덮지 않는다.
    for (const type of EDITOR_GAMEPLAY_MESSAGES) {
        const entry = dispatch.registration(type);
        if (entry.receive && (entry.leased || !entry.canonicalReceive)) throw new Error('편집 현재 수신 등록표의 다른 소유자 존재');
    }
    // 실제 장기 전역 F의 정체성까지 별도로 확인한다.
    for (const [type, nativeEntry] of GLOBAL_RECEIVERS) {
        const entry = dispatch.registration(type);
        if (entry.receive && (entry.leased || entry.canonicalReceive?.nativeEntry !== nativeEntry)) throw new Error('편집 전역 수신 등록표의 다른 소유자 존재');
    }
    const previous = Array.from({ length: table.lastType + 1 }, (_, type) => table.registration(type).clone());
    try {
        withCampaignInstallingPacketRegistration(owner, dispatch, () => {
            session.registerCarrierCommandPrefix(dispatch);
            session.registerConstructionCommands(dispatch);
            session.registerFactoryResearchCommands(dispatch);
            registerConnectionActivity(dispatch, owner.state.connectionActivity);
            const mask = { get value() { return owner.chatGlobals.receivedMask; }, set value(value) { owner.chatGlobals.receivedMask = value >>> 0; } }; // 별도 Chat 마스크 사본을 만들지 않는다.
            registerChatPacket(dispatch, mask, chatDevices(owner, session, owner.services.connectionRegistry));
            registerBattleLeavePacket(dispatch, owner.players);
        });
    } catch (error) {
        // typed 등록 중단에는 이미 빌린 Session closure만 제거하고 앞선 World/UI/State 효과는 보존한다.
        for (let type = 0; type <= table.lastType; type += 1) Object.assign(table.entry(type), previous[type]);
        throw error;
    }
}
