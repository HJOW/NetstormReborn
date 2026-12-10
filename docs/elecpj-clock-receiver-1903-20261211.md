# E1903 — Client 장기 시간 수신기와 실제 TCP 표본

2026-12-11 HJOW-Athlon. 선행 `e0e7c2cdd` E1902. 세 Client 전체 복원 i3a의 선행을 i3a1(장기5번)·i3a2(건설 전역/고정3fh)·i3a3(실제 원격 복원)로 나눈다. 이 단위는 i3a1이다.

## 실제 Begin에서 찾은 선행

세 실제 Client를 같은 대기실에서 시작하고 State14만으로 초기 전투 완료를 가정하지 않도록 실제 ForceStart 입력·Begin 방송·초기 일반 전투 초기화와 모든 loginEnd=0까지 진행했다. 초기 간헐천 생성 후 실제 TCP5번에서 Session 일반 수신기를 지연 큐에 보관할 수 없어 중단됐다(`extracted/elecpj-three-reconnect-receiver-kind-1903.log`). 원래 거절을 보존하고 미결선 오류에 실제 종류를 추가했다.

CPP `RawClockSynchronization.cpp:18`은 dataOwner가 있을 때5번을0x004c1f60의 고정 F로 등록하고 그 등록 시점의 F/observer를 반납 baseline에 보존한다. `RawCampaignSessionLogin.inc:227`은 frameLoginTimer인 실제 Client에서만 장기 LocalState owner를 전달한다. 이를 같은 시점에 연결했다.

고정 F는 짧은 RawClock/Front/Session을 저장하지 않는다. 장기 Client의 동기화 전역·70표본·선택된 시계 훅/Registry만 보유하고, 배송 때32BYTE 복사본으로 같은 수신 본문을 실행한다. 새 wrapper 생성은 reset/재등록하지 않는다. 기존 독립/기본 미션은 일반 등록을 유지하며 version/mismatch/length도 기존 값이다. Registry 송신/응답 훅 공장은 Front 생성자의 Session 문맥을 캡처하지 않는 모듈 함수로 분리했다. 고정 peer와 다른 응답 주소의 기존 오류는 유지한다.

## 검사

- 관련 집중36/36·67,643.2842ms. 실제 두 제품 Client의 표본 송신/응답·현재70표본 갱신·장기5번의 실제 진입값을 확인했다(해당 소켓 검사4,676.4449ms). 이 검사는 Ready 뒤 Pump만 사용해 아직 남은 초기 Begin/3fh를 성공으로 바꾸지 않는다.
- 지연/분배/시계 관련34/34·562.5189ms, Node22 시계/실제 FIFO18/18·271.4659ms. 실제 지연 FIFO에 복사한5번이 이전 Session 반납·새 등록 뒤에도 같은 Client 현재 표본에 배송되고 depth/선두가 정리되는지 검사했다. 이미 큐에 저장한 F는 새 F로 바꾸지 않는다.
- metadata 보존·baseline 반납·현재 replyMode 재조회·원본 입력 BYTE 보존·NULL/짧은 입력·시계 오류와 기본 일반 등록의 거절을 검사했다.
- 양쪽 lint/build 통과. 웹88,561ms·6,079,609바이트, Electron 렌더러71,179ms·호스트15,781ms·7,535,724바이트. 웹 소스/운영 번들 일치1/1·70,391.1626ms, 빌드 후 실제 Node22 소켓1/1·14,091.9172ms 통과. 대응표226행/원천 일치. 정기 전체는 Electron E1901 3,187개·웹 Node26 E1902 7,224개·웹 Node22 E1899 7,220개가 최신이며 다음 E1904/E1906/E1907을 유지한다. 경계 주소 오류를 Front에서 시계 공장으로 이동해57파일/28곳·15파일로 갱신했다. 새 우회나 오류 무시는 추가하지 않았다.

## 세 Client 초안과 후속

초기 세 Client의 지형97(isle)·102(fringe)·121(edgeFarm)에는 앱별 CRT99 캐시의 그림 프레임과 장식 연결 차이가 있다. 같은 앱의 원문50BYTE 복구와 앱 간 실제 전투 상태를 구별해야 한다. 무관한 모든 필드를 마스킹해 통과시키지 않고 진단했다. 이어 실제 초기 Begin을 진행하자5번 고정 수신, 그 수정 뒤 건설3fh의 같은 미결선 오류를 확인했다(`...fixed-clock-1903.log`).

전체 원격 복원 초안은 `extracted/lan-battle-reconnect-three-draft-1903.mjs`에 보관했다. 아직 기본 회귀에 넣거나 완료로 세지 않는다. 다음 i3a2는 기존 미완료 EL-9e1c3b3b2b3e의 ClientConstructionGlobals·NativeConstruction/Carrier 장기 수신기 guard와 함께 처리한다. 이후 i3a3에서 실제 초기 전투 완료·선출/원격 입장·객체/SP/seed·정상 반납을 끝낸다. 공격·포획·희생·승리와 실제 게임 창은 실행하지 않았다.
