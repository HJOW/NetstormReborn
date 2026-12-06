# E1794 제품 기본표와 Front의 고정 수신기 대여

2026-12-06, `EL-9e1c3b3a` 완료. E1789의 Native Login14F와 E1792의 장기 Client67h를 실제 전투 전송 공장에 설치하고 Front가 같은 F를 대여하도록 연결했다. 현재 Session을 호출 시점에 빌리는 본문은 기존 검증된 API를 사용한다. 상위 c3b3의 실제 TCP 지연 배송/수명은 b3b에 남고, 실제 두 Client의 전체 TCP Ready는 c3c에서 이어서 확인한다.

## 연결

`makeClientCampaignTransport`는 공통 기본표 뒤 Native14F/67h를 채운다. 실제 설치된 기본표의 `bindLoginPacketReceiver` 장치만 복합 전송 서비스로 전달한다. Front는 원문 순서의27/63·Client8종·metadata72와 동맹3d/78에서 같은 장치를 부른다. CPP의 실제 Native 전송 장치 선택을 JS에서는 공장이 제공한 대여 장치로 표현한다. 독립 내부 전송은 이 장치가 없으므로 기존 typed 등록을 사용한다. 실제 기본표가 손상된 경우 Native API가 같은 F/metadata 불일치를 거부하며 typed 성공으로 넘어가지 않는다.

CPP `CampaignTransportServices.cpp`(현재 `eabbe0df2bb47241c91d092d7d35583eb417aba6`)의 종료2/기술69 canonical 우선 재대여도 공유했다. `RawConnectionActivity.cpp`(`eeae45c69171943ad99db6c2930574ee7747ba76`)의 Native64h 보존 분기와 `RawMissionSettingsPacket.cpp`(`ae0e58b3ac0f34697eac6954cce7913a759247e3`)의32h 전역 F 보존을 추가했다.52h의 기존 Native 보존은 그대로 사용한다. 원문32h는 F가 있으면 target을 읽기 전 같은 값을 대여하고,64h는 version/길이/observer가 어긋나면 거부한다.

이전 대응표에 남은 ‘Native 대여 제외’ 기록에는 이번 하위의 해소를 덧붙였다. 행 base/상태 수치는 유지한다. 다른 Gameplay/Carrier/Construction/메타 기본 수신기는 남아 `ClientCampaignTransport.cpp`의 partial을 유지한다.

## 검증

실제 공장/World/보호 OS 전송 검사에서15개 Native 진입값·길이, 같은 F의 Session 대여/반납,2/69의 같은 F 정체성,67h metadata 파손 거부를 확인했다. 실제 메뉴 Start→단독 Ready 뒤의 제품 검사에서는 수동 설치를 제거하고 Front 이후15개 F/전체 metadata와32h가 유지되는지 검사했다. 기존 현재 Session pin/오류 뒤 반납·Fort 복귀 뒤 옛 F의 새 Session 선택·67h 저장 전투 HUD 교체 검사가 실제 제품 설치를 사용한다.

- 관련 Electron66/66,38.1425184초가 통과했다. 최초 관련26/26과 제품17/17도 통과했으나 최종 관련 수에 중복 합산하지 않는다.
- 웹 typed/공통 전송·Front·활동·설정 관련83/83,4.4646891초가 통과했다. 설정의 기존 CPP164행과 Login/상태 사례를 포함한다.
- Node22 v22.23.5 제품 집중2/2,11.7413646초가 통과했다. 양쪽 lint와 대응표/경계 검사도 통과했다.
- 양쪽 빌드와 번들 신선도1/1(89.916455초)이 통과했다. 웹 번들은5,931,454BYTE, Electron은6,861,267BYTE다. 웹 대응표7/7(17.4639263초)도 통과했다. 정기 전체는 E1792 결과를 유지하며 다음 Electron E1795·웹 Node26 E1796/Node22 E1800이다.

창·게임 루프는 열지 않았다. 실제 TCP 접속 재시도/현재 로그인10까지와 단독 Ready를 확인했으며 두 Client 전체 Ready·실제 두 창 Start/전투·메타/복구를 완료로 합산하지 않는다. 사용자 제한에 따른 공격/포획·희생·승리 검사는 이번 단위에 포함하지 않았다.
