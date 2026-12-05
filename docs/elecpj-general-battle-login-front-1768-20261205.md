# E1768 — 일반 Login 공통 Begin과 비동기 State7 후반

EL-9e1c2b2의 명시 일반 Login 공장·공통 연결 앞단·같은 현재 장치와 비동기 listener/serve 완료를 연결했다. 실제 전체 Session의 공개 `prepareLocalConnectionForState`와 외부 비동기 State 부모에서 검사했다. 제품 일반 World의 공장은 c2c/d의 Native Fort·게임 모듈 준비가 연결되기 전까지 기존 미연결 오류를 유지한다. 이번 검사도 제품 대기실 Start/전투 완료·Ready 성공을 뜻하지 않는다.

## 구현과 동기 경로 보존

`GeneralBattleSessionLoginFront`가 같은 공통 Login의 `prepareBegin`을 사용한다. 실제 수신 등록·Subscriber·연결 재배치/동맹·localTransport·운반체 송신 앞단을 준비하고, 그 Login이 보관한 실제 효과 묶음을 후반에 빌린다. caller의 지역 입력 객체를 별도 현재 장치로 사용하지 않는다. 같은 전체 Session의 현재 Login/State7과 반납 관문을 매 비동기 완료 뒤 검사한다. 반복 Begin도 거부한다.

E1767의 후반은 하나의 generator를 동기/비동기 입구가 공유한다. 동기 장치는 기존 호출 안에서 진행하며 Promise를 만났을 때만 외부 부모에 제어를 양보한다. 동기 입구가 Promise를 받으면 그 접두에서 명시 거부한다. 비동기 입구는 각 완료 뒤 실제 owner·현재 명령과 다섯 물리의 정체성을 확인하고 token 반납/Renderer/상태 쓰기를 계속한다. 비동기 owner 검사와 비동기 시계 값을 성공/숫자로 취급하지 않는다.

공유 코어의 변경은 일반 확장 계약이다. 공통 Begin 앞단을 공개 메서드로 분리했고, Zone 설치의 마지막 Serve 반환값과 전송 바인더/Session의 실제 완료를 그대로 반환한다. `RawLocalMissionState.runStartingAsync`·`pollStartingAsync`는 기존 State7 전체144BYTE 복사/확정·즉시8 실행기와 같은 경로를 쓰며, 외부 몸체가 끝나기 전에 phase를 확정하지 않는다. 구체적인 일반 전투 정책/새 클래스는 Electron에 있다. Native State8의 실제 접속 소비는 c3에서 닫는다.

CPP 근거는 E1767과 같은 `RawCampaignSessionLogin.inc`의 공통 `Begin`·`BeginGeneral`·마지막 Serve 위치다. `Login.inc` 마지막 커밋은 `84182644ad4805ae95e95e9a2b97df73f8decf81`, 포함 CPP는 `798369eb46de2ba2c23119c185804a6c37822863`이다. E1767 CPP44사례의 전체 입력/결과·소유 token/부분 실패·호출 순서와 고정 SHA-256 `086316119472663da469b08c529b09bc5ffaad31c79f00ebd949dd46a30888d7`를 다시 통과했다. 기존 fixture와 원본/CD는 수정하지 않았다.

## 실제 OS와 수명 확인

실제 `ElectronCompositeMissionTransport`·`LanSocketSession`·MessagePort·Node TCP 소켓을 사용했다. listener/Serve가 끝나기 전 소유 Zone·소비·Renderer/즉시8이 진행하지 않는지, 완료 뒤 실제 loopback TCP 접속이 가능한지 확인했다. 실제 peer/Session·Composite 종료 후 같은 포트를 다시 bind했다. 별도 앱/게임 창은 실행하지 않았다.

이미 점유된 실제 포트로 simul listener 실패와 Zone 설치 후 Serve 실패를 구별했다. 전자는 Player/서버 변경 전, 후자는 실제 Zone 쓰기 뒤에 실패하며 두 경우 모두 원래 token/미소비·미확정 상태를 남긴다. 제어한 완료 Promise로 반납된 Session·현재 장치 재조회·물리 교체·외부 상태 공통 확정/재진입도 확인했다. 네트워크 접속 결과나 Player 참여 비트를 주입하지 않았다.

## 검증

- Node26 집중60/60, 4.5780348초; Node22 집중60/60, 6.5326322초.
- 외부 State API 집중 포함21/21, 2.4839615초; 관련186/186, 17.1398801초.
- 웹/Electron lint 통과. 최종 대응표/웹 분리8/8(1.2776122초), 경계57파일·직접 throw29곳/15파일 유지.
- 웹 운영 빌드80.034초, 5,923,583바이트. Electron 렌더러56.529초·호스트12.944초, 6,774,537바이트도 통과했다. Electron 정기 전체1,231/1,231(411.9417499초), 실패·취소·미실행·todo0이다. 웹 Node26 정기 전체7,173/7,173(541.2180473초), 실패·취소·미실행·todo0이다. 전체에 포함한 웹 번들 재빌드 바이트 일치도 통과했다. 웹 Node22 정기 전체7,173/7,173(603.1728583초)도 실패·취소·미실행·todo0이다. 다음 Electron 정기는 E1771, 웹 Node26 E1772/Node22 E1776이다.

첫 외부 부모 검사는 기존 `pollAsync`에 없는 State7 몸체 hook을 전달해 기본 배경 장치에서 실패했다. 같은 공통 실행기를 쓰는 명시 비동기 State7 API를 구현해 교정했다. 실제 Client의 State 묶음은 읽기 전용이므로 다섯 물리 교체 검사는 같은 실제 뷰를 빌리는 명시 부모 컨테이너에서 수행한다. 물리/owner 검사를 없애거나 성공 상태를 덧쓰지 않았다.

제품 Start caller·Native Fort/전투 섬·완료는 c2c/d·c3/e에 남는다. 공격·사제 포획/희생·승리 검사를 이번 단위에 포함하지 않는다.
