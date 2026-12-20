# LAN 운반체 내용물 전파 정적 경로 (1509)

NB16·NB17의 두 창 재현 전 제품1504 소스를 추적했다. 사제 포획·희생은 수행하지 않았다.

줍기 요청 `0x4f`의 `RawCarrierPickup::Receive`는 서버 권한을 요구하고 대상 객체를 내용물 Form으로 바꾸며 원래 객체를 삭제한다. 이때 `0x030000b1`은 `CampaignClientServices.cpp`의 `client.Input().PushCommand`에 들어가는 로컬 입력 통지다. 기존 현황표의 “입력 명령 큐로 방송”은 확인된 코드와 다르다.

별도 상태 경로가 존재한다. `ContentFormHost::BindCreate`는 실제 내용물의 부착·Pop에 연결되고, Form Pop의 전송 조건을 통과하면 `RawFormPacket::WriteData`가 내용물 종류·부모 등을 18바이트 `0x2d`로 작성한다. 실제 Native 전송은 `BroadcastProcessForm`을 이용하고 원격의 등록 `0x2d`는 `ReceiveContentSquid` 및 같은 ContentForm 부착을 선택한다. 공통 삭제 `0x2e`도 별도 수신 경로가 있다. 이것은 정적 결선 근거이며 모든 줍기·내려놓기에서 전송 조건과 SID 순서가 충족돼 클라이언트 표시·SP가 맞는다는 증거는 아니다.

`0x50`의 `RawCarrierDrop::Receive` 역시 서버 처리 뒤 일반 배치/내용물 삭제 또는 별도 주문 활성화 경로를 사용한다. 두 실제 클라이언트에서 벌프와 스톰 크리스털을 준비해 Form 생성·삭제와 SP를 대조해야 하므로 CP-MPBUG-3은 미판정으로 남긴다. 상대 사제나 특정 적 공격을 시험하지 않는다.
