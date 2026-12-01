# Client 공통 기본 수신기의 장기 F — WB04-E1575

CPP `ClientCampaignTransport.cpp`(9580902335535eccdfbb32b25b04b32f8f108d2a)·`ClientChatPacketReceiver.cpp`(16431ec18a3f7518d7aaa55929b280ab1cc6a8fb)·`RawTechnologyTypesPacket.cpp`(3f766a97f7c4d5b290c195754be66a7ee5b929be)의 이미 이식한 공통 본문에 canonical 주소/고정 F를 연결했다. 원문 metadata·관찰기·수신 계산과 Client/현재 Runtime 조회 위치는 바꾸지 않았다.

| 공통 본문 | 원본 고정 주소 |
| --- | --- |
| 기존 표의7개 빈 C3 ret | 004437f0 |
| 연결 종료2 | 004b6660 |
| Chat41h | 0042dc90 |
| 현재 설정32h | 0044dc20 |
| 기술 목록69h | 004b49e0 |
| 버전 조회0bh | 004b3af0 |

총12개가 `snapshotReceiver`로 같은 본문을 보존한다. 빈 C3는 원본의 실제 ret이며 ACK/게임 성공을 만들어 주는 임시 stub이 아니다. Client 기본값은 기존처럼 Session 대여 전에 설치한다. Electron 편집 수신 충돌 검사도 실제 장기41h를 올바른 기본값으로 판정할 수 있다.

추가3건은12주소/불변 F·nullable 입구, 저장32h F와 현재G/임대 반납 뒤 기본 표·실제7DWORD 갱신, 동일69h F의 다음 현재 Session/Runtime 선택을 검사한다. 기술 합집합의 기존128과 신규129를 다음 Runtime에서 모두 표시하며 Runtime pin 복귀도 확인했다. 현재/수신 목록이 모두 비었을 때는 Session을 요구하지 않는다. 최초 새 시험의 정리부에서 존재하지 않는 currentSession 조회를 사용한 오류는 실제 publish/withdraw 성공 상태를 추적해 바로잡았다.

Node26 관련35/35(0.765초, `extracted/webpj-e1575-focused-final.log`)·Node22 같은35/35(1.013초, `webpj-e1575-node22-focused.log`)·양쪽 lint와 Electron 전체251/251(77.466초, 실패/취소/미실행0, `elecpj/out/e1575-electron-tests.log`)을 통과했다. 실제 게임 창은 실행하지 않았다. 이 변경은 공통 부분이며 Native Login/Gameplay/Carrier/Construction14/26/15/12F와 Meta/LAN 전체 기본값은 후속으로 남는다. 준비 World·실제 제품 Edit GUI도 완료로 바꾸지 않았다.

양쪽 빌드도 통과했다. 웹5,906,557BYTE·Electron5,926,733BYTE로E1574와 같은 크기이고 Git 추적 웹 번들에는 바이트 변경이 없다. 이 공통 Client 기본값 부품은 제품 bootstrap의 현재 도달 그래프 밖이며 실제 편집 진입 연결은 후속이다. 웹 대응표1160행 오류0·Electron210행/경계57파일·직접throw29곳도 일치한다. 다음 정기는E1576 Node26→Node22다.
