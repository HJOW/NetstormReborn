// 현재 실제 Client 연결표의 Native 대여를 UI/World 정리보다 먼저 검사한다.
import {RawConnectionRegistry} from '../../../webpj/www/core/raw-connection-registry.js';

// 효과 없는 최종 종료 예비 검사다. 깊이/패킷/성공 상태를 강제로 바꾸지 않는다.
export function assertClientConnectionIdle(registry) {
    if(!(registry instanceof RawConnectionRegistry))throw new TypeError('최종 반납의 실제 Client 연결표 누락');
    if(registry.deviceCallDepth||registry.cleanupDepth)throw new Error('Native callback 복귀 전 Client 최종 반납 금지');
    // 현재 슬롯에서 밀린 잔류 노드도 동일한 실제 배송 깊이로 검사한다.
    for(const binding of registry.bindings.values())if(!binding.node||binding.node.depth)throw new Error('Node 배송 callback 복귀 전 Client 최종 반납 금지');
}
