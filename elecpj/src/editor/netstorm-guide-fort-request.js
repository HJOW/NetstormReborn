// 파일 설치 뒤 살아 있는 같은 Guide 요청을 소유하고 다음 Poll에서 부분 Fort를 실제 미션으로 인계한다.
import { captureMissionFortZone } from '../../../webpj/www/core/mission-fort-request.js';
import { writeCurrentGuideFortRequest } from './guide-fort-request.js';
import { changeSessionFortSubscriber } from './session-fort-subscriber-change.js';
import { runNetstormFortMissionStarting } from './netstorm-fort-mission.js';

// World 적재를 건너뛴 파일 범위의 현재 Template만 저장한다. 같은 미완료 owner/실제 manager를 확인하며 이미 읽은 Objects/Deck을 유지한다.
function preservePreparedFort(app, active, slot) {
    const owner = active.owner, checkpoint = active.install.checkpoint; // State7 정리의 Runtime 반납 전 같은 소유자를 빌린다.
    if (active.world !== app._campaignWorld || !checkpoint.owns(owner) || !checkpoint.state.started || checkpoint.state.ready || checkpoint.state.running || owner.loaded || slot !== owner.playerState.templateOwner || owner.headers !== app._clientTemplates.headers()) throw new Error('현재 Guide 파일 보존의 같은 미완료 Fort/Template 수명 계약');
    const headers = owner.templateStorage.headers(); // 원문이 캡처한 같은 현재 manager가 실제로 남아 있어야 한다.
    if (!Number.isInteger(slot) || slot < 0 || slot >= 9 || new DataView(headers.buffer, headers.byteOffset, headers.byteLength).getUint32(slot * 20, true) === 0) throw new Error('현재 Guide 파일 보존의 실제 Template manager 누락');
    owner.templateState.changed(slot);
}

// 같은 실행 중 checkpoint의 파일/Subscriber를 빌린다. 실패한 작성은 Guide의 이전 요청을 교체하지 않는다.
export function requestNetstormGuideFort(app, active, session) {
    if (!active || active.world !== app._campaignWorld || session !== active.world.session() || !active.install.checkpoint.owns(active.owner) || !active.install.checkpoint.state.running || session.world() !== active.owner.world) throw new Error('현재 Guide 요청의 같은 실제 부분 Fort/checkpoint 수명 계약');
    const guide = app._clientGuide, local = app._clientLocal, owner = active.owner; // 실제 장기 Client와 현재 준비 owner다.
    if (!guide) throw new Error('현재 Guide Fort 요청의 실제 소유자 누락');
    const request = guide.queueFortRequest((image) => {
        const address = Uint8Array.of(122, 108, 111, 99, 97, 108, 44, 42, 0); // 원문의 zlocal,* NUL 포함9BYTE다.
        writeCurrentGuideFortRequest({ next: local.state().next, sequence: local.zonePending(), localAddress: address, port: () => app._clientGameplay.gameServerPort().value }, {
            subscriber: (id, name) => changeSessionFortSubscriber(owner, id, name), handle: () => owner.handle, duplicate: (packet) => captureMissionFortZone(image, packet),
        });
        image.next.set(local.state().next); image.sequence = local.zonePending().value; image.fort = app._clientFort.current();
    });
    active.guideRequest = request; return request;
}

// 완료 공개 전 조기 반환한 같은 부분 Fort만 정리한다. 임의 미설치 World나 다른 요청을 정상 전투로 취급하지 않는다.
export function runNetstormPreparedGuideFortStarting(app, request, active) {
    if (!active || active.world !== app._campaignWorld || active.guideRequest !== request || !active.install.checkpoint.owns(active.owner) || !active.install.checkpoint.state.started || active.install.checkpoint.state.running || active.install.checkpoint.state.ready || active.world.session().loaded || active.world.session().world() !== active.owner.world) throw new Error('현재 Guide State7의 같은 미완료 Fort/요청 수명 계약');
    runNetstormFortMissionStarting(app, request, { saveFort: (slot) => preservePreparedFort(app, active, slot) });
}
