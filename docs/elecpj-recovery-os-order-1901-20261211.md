# E1901 — 실제 서버 인수의 OS 대기와 프레임 경계

2026-12-11 HJOW-Athlon. 선행 `da187b9b2` E1900. EL-9e3c1i를 OS 인수(i1)·수신 복원(i2)·원격 복원/대응표(i3)로 나눈다. 이 단위는 실제 TCP listener 준비와 내부 연결9·State16까지를 다룬다.

## 재현과 수정

실제 두 제품 Client의 전투에서 호스트를 정상 반납한 뒤 생존 Client의 자연 활동 표와 연결9 부재로 자동 재접속을 실행했다. 처음에는 State15의 `serve` Promise를 버리고 즉시 `connect(zlocal,*)`를 불렀다. listener가 준비되기 전 역할이 LanClient였으므로 내부9가 생성되지 않았고 State16에서 멈췄다. 실패 기록은 `extracted/elecpj-recovery-takeover-cleanup-1901.log`다. 대기실/World/Ready나 상태 성공을 주입하지 않았다.

Login의 State15는 실제 listener 완료→내부 접속 완료→63h 송신→flags/풀/시계/타이머→즉시16 순서를 지킨다. 내부 동기 전송은 같은 호출에서 효과를 수행하고 실제 OS Promise에서만 양보한다. 같은 공통 상태 실행기의 비동기 실행을 사용하며 대기 전후 Session/Login/Client/World와 상태 물리 수명을 검사한다. OS 거절은 원래 오류와 이미 실행된 접두를 보존하고 State15/16 공통 확정은 진행하지 않는다.

입력의 인수 Promise와 자동 감시/후행 타이머를 상위 프레임까지 반환한다. 입력 큐는 대기 중 남은 사건을 보존한다. 공통 앱은 입력 뒤 감시에서 캡처한 같은 프레임을 보류하고 완료 뒤 Ambient/Kernel부터 계속한다. Poll·패킷·Guide·입력·시계 캡처를 반복하지 않는다. Client 반납/세대 교체/실패 때 이전 프레임 후반을 실행하지 않는다.

종료와 Reset All은 네트워크 수신뿐 아니라 편집 상태가 보유한 실제 서버 인수 작업도 기다린다. 완료 후 같은 앱 세대를 확인하고 기존 MOD End·저장·lease/전투 반납 순서를 진행한다. 대기 중 직접 Dispose는 거절한다.

## 검증

- 실제 두 Client의 집중17/17·53,403.7782ms. 자연 서버 끊김 뒤 listener 열림·LanHost 역할·내부9 존재·State16을 관찰했다. 동일 World·자본1234.5·할당 객체 전체50BYTE의 SHA256·게임 난수·게임 시각을 보존했다. 수동 재접속/ForceServerDeath·HTML Yes·실패 안내/이탈과 감시 중복 방지도 포함한다.
- 공유 상태/프레임 집중37/37·6,222.2238ms. 독립 OS 장치의 listener·connect 두 대기, 각각의 거절과 owner 교체, 공통 프레임 완료/교체/거절 경계를 검사했다.
- Node22 교차 집중38/38·93,067.5362ms. 종료/초기화 관련17/17·3,149.4246ms.
- 양쪽 lint/build 통과. 웹103,917ms·6,078,546바이트, Electron 렌더러83,473ms·호스트18,796ms·7,534,129바이트. 웹 소스/운영 번들 일치1/1·96,631.1923ms.
- 대응표226행/원천 일치, 공유 소스의 대기 관문을 검토해 경계 해시를 갱신했고 기존56파일/28곳·14파일 분류는 유지한다.
- Electron 정기 전체3,187/3,187·597,521.2653ms, 실패/취소/skip/todo0. 다음 정기는 E1904다. 웹 Node26 E1902·Node22 E1907을 유지한다.

## 후속 수신 경계

내부9까지 수정한 뒤 실제63h를 배송하자 기존 `cleanupReconnectClients`의 미구현 오류를 만났다(`extracted/elecpj-recovery-await-listener-1901.log`). i2에서 CPP 현재 객체 정리·환불·삭제와 후속 Ready/전투14 복귀를 연결한다. 이 단위는 State14 복원이나 원격 Client의 전체 복원을 완료로 세지 않는다. 대응표 `UberReconnect.inc`와 상위 LAN 완료 판정은 partial을 유지한다. 공격·포획·희생·승리나 실제 게임 창은 실행하지 않았다.
