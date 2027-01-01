// Login 없는 Native Fort 전송에 건설 8개와 운반 15개의 고정 수신기를 설치하고 대여 장치를 붙인다.
// 사용: 편집 장치 묶음의 devices.installNativePacketReceivers = installNativeFortPacketReceivers. editor/native-fort-state.js가 전송을 만든 직후 부른다.
// 편집기 코드가 LAN 모듈을 import하지 않도록 native-fort-state.js에서 옮겼다. 설치 순서는 그대로다. (2027-01-01 E3088 WB-CMAP-1)
import { installNativeConstructionPacketReceivers, bindNativeConstructionPacketReceiver } from './native-construction-packet-receivers.js';
import { installNativeCarrierPacketReceivers, bindNativeCarrierPacketReceiver } from './native-carrier-packet-receivers.js';

// 같은 실제 전송의 배송표에만 설치하고 그 전송에 대여 함수를 둔다.
export function installNativeFortPacketReceivers(client, transport) {
    installNativeConstructionPacketReceivers(client, transport.dispatch);
    transport.bindConstructionPacketReceiver = type => bindNativeConstructionPacketReceiver(transport.dispatch, type); // 생성 시 선택한 같은 wire/표의 F만 대여한다.
    installNativeCarrierPacketReceivers(client, transport.dispatch);
    transport.bindCarrierPacketReceiver = type => bindNativeCarrierPacketReceiver(transport.dispatch, type); // 같은 Fort 전송의 Carrier15F를 대여한다.
}
