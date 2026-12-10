# E1904 — Native 건설8F와 실제 받침 통지

2026-12-11 HJOW-Athlon. 선행 `545a32db4` E1903. i3a2의 선행 중 건설8개 고정 수신기(i3a2a)를 연결했다. ClientConstructionGlobals·Carrier·초기 배치/원격 복원은 별도 미완료로 유지한다.

## 등록과 배송

CPP `NativeConstructionPacketReceivers.cpp`의8행을 포팅했다. 3e/3f/37/58/54/51/2f/6c의 불변 진입값·버전1/정책0·고정/가변 WORD 길이와 NULL/빈/건설 최종화 observer를 구별한다. 설치는 현재 Session/Player/모드를 읽지 않으며 실제 Native 장기 장치가 있는 Client만 받는다.

고정 F는 Client의 game owner만 보유하고 배송 때 현재 Session/전체 Runtime을 빌린다. 정상/예외 복귀에 실제 발급 Runtime pin만 반납한다. 저장한 진입값으로 기존 건설·건설 데이터·연구·회수·승천·취소·SP 본문을 직접 선택하며 packet[1]·현재 표로 재분배하지 않는다. typed 등록은 기존 observer/길이/반환값을 유지한다.

일반 Composite 공장은 Session 대여 전8F를 설치하고 실제 대여 함수를 공유 서비스에 전달한다. Login 없는 Native Fort도 준비 부모에서8F를 설치하며, Session 패킷 전송은 자신이 선택한 같은 wire/표에만 대여한다. 첫 제품 검사에서 이 Fort 경로의 미전달을 발견해 보완했다(`...product-first-1904.log`). 반납한 패킷 전송은 다음 세대에 대여할 수 없다.

## 검증

- CPP 실제 소스에서 읽은8행과 metadata/F 대여·다른 슬롯 보존·실제 NoWorld Client의 선행 오류·저장 F의 현재 Session 선택/표 교체·진입값 고정·정상/예외 Runtime 반납·관찰기 부분 실패·장치/metadata 거절5/5 통과. 첫 검사에서는 검사 mock이 실제 발급 pin을 사용하지 않아 해제 기록 기대가 실패했다. 발급 계약에 맞게 createRuntimePin을 사용했다.
- typed 건설·공통 Client 서비스·Native Fort 준비·편집 패킷 관련34/34·12,476.3716ms. 실제 인수/현재 World 복원/시간 표본3/3·19,327.9079ms.
- 실제 두 Client에서 Session.confirmSupport(100,100)의 정상 확정이9개 서버 받침을 생성하고 TCP/지연 큐의 고정3fh를 통해 상대에도 같은9개 SID/TYPE/좌표/owner를 만든다. 읽기 전용 실제 실행 장부의3fh 진입 증가와 고정0x004441b0을 확인했다. 성공/Ready나 receiver callback을 주입하지 않았다. 실제 받침 검사1/1·9,497.7981ms.
- 양쪽 lint/build 통과. 웹96,767ms·6,080,979바이트, Electron 렌더러75,316ms·호스트18,419ms·7,538,974바이트. Node22 건설/typed 바인딩15/15·15,894.1932ms 통과. 빌드 후 실제 Node22 받침1/1·15,342.0306ms와 웹 소스/운영 번들 일치1/1·74,767.3543ms 통과. Electron 정기 전체3,200/3,200·579,295.2241ms, 실패/취소/skip/todo0. 다음 정기는 Electron E1907·웹 Node26 E1906·웹 Node22 E1907이다.

## 범위와 후속

세 Client 초기 Begin을 다시 진행하자 기존5번/3fh 미결선은 통과했고 세 loginEnd=0까지 진행했다. 그 뒤 공유 풀의 총수 비교가 다르게 나와 원격 복구 전 상태 비교에서 멈췄다(`...three-begin-1904.log`, 7,865 대7,532). 지형 그림/장식과 실제 전투 객체·수신 잔량/배치 전역을 구별해 후속에서 판정한다. 이 결과를 전체 초기 전투·세 Client 원격 복원 완료로 세지 않는다.

별도 확장 검사에서 기본 장면의 TYPE122 간헐천 수를 양수로 기대했지만0이었다(`...begin-product-1904.log`). 현재 TYPE/초기 옵션·배치 조건과 CPP 결과를 비교해야 하므로 단정하지 않는다. 실패 검사 초안은 `extracted/native-begin-geyser-check-draft-1904.mjs`에 보존했다. 고정 수신기의 긍정 실물 검사는 실제 받침9개 왕복으로 수행했다. 새 전체 복원 초안은 E1903의 extracted 파일에서 이어 간다.

Source 대응표에 NativeConstructionPacketReceivers.cpp의 Electron 분할 행을 추가했다(총227행, port119·partial12·todo58).8F 모듈은 현재 CPP 파일 마지막 변경을 base로 port 판정하지만 ClientCampaignTransport·상위 LAN은 partial이다. Native 건설 전역/Session·ClientServices 선행 guard와 Carrier는 EL-9e1c3b3b2b3e에 남긴다. 공격·포획·희생·승리와 실제 게임 창은 실행하지 않았다.
