# E1779 일반 State8의 실제 접속 완료 대기

`EL-9e1c2d2b1`의 실제 State7/8 비동기 부모 경계를 연결했다. State8은 접속 Promise와 현재 owner/상태 물리 검사가 끝난 뒤 next9와 공통 phase8을 확정한다. 실제 제품 대기실 Start의 World/전송 공장·HUD/입력은 b2에 남는다.

## 수정한 동작

기존 `RawLocalMissionState`는 큰 부모의 Promise만 기다렸고 State8의 connectServer 반환은 버렸다. `RawCampaignSessionLoginFront.connectForState`와 내부 연결 함수도 전송의 반환을 버렸다. Electron TCP 접속은 실제 MessagePort/OS 완료가 Promise로 돌아오므로 상태가 OS 완료보다 앞서 확정될 수 있었다.

- 작은 상태 실행기를 generator로 연결해 State8의 실제 접속 Promise도 기존 비동기 공통 실행기에서 기다린다. 대기 뒤 current 명령·다섯 물리 블록·외부 owner를 확인한 뒤 next9를 쓴다. old/phase의 전체144BYTE 복사는 기존 공통부에서 수행한다.
- 기한 예약과 일반 연결 안내는 CPP 원문처럼 접속 호출 앞이다. 접속 거절/owner 반납 때도 이 접두는 보존한다. Promise가 false로 정상 완료해도 임의 성공 비트를 쓰지 않고 원문처럼 상태9가 현재 연결 상태를 판정하게 한다.
- 동기 API에 Promise를 잘못 연결하면 next9/phase8을 쓰기 전에 거부하며 원래 거절도 유실하지 않는다. 동기 내부 미션의 기존 실행 순서는 유지한다.
- 실제 Front→Session→외부 State8 caller에 접속 반환값을 돌려준다.
- `runCampaignMissionStartingAsync`를 추가했다. 기존 동기 함수와 같은 Client getter·상태/진행 장치를 조립하고 State7 후반·즉시8을 같은 비동기 공통 부모에서 실행한다. 일반 State8의 진행 안내는 명시 `effects.progress`로 연결한다. 기본 웹 미션은 기존 동기 API를 유지한다.

## 근거와 검사 범위

CPP 제품1448 이후의 `RawLocalMissionState.cpp`·`RawCampaignSessionLogin.inc`·`CampaignClientServices.cpp`의 접속 앞 기한/안내→Connect→next9→전체 확정 순서를 따른다. 실제 CPP 동기 호출이 반환하는 경계를 Electron의 실제 OS Promise 완료에 대응시킨 플랫폼 변경이다. CPP 제품·기존 fixture·원본/CD는 수정하지 않았다.

기존 x86 상태 관측33행을 그대로 재생해 다섯 블록720BYTE·전역·기한/Core/콜백 순서를 대조했다. 원문 fixture SHA256은 `b591cc51ffd837ce29d04e8090c066d33f5baf4abc1b3c863371346f161d2995`다. 현재 CPP 상태 본문 SHA는 `f0d264806876218a0f2f1a3741b473f3e771035e7fdf3995de63571f41df6df3`, Login inc는 `0071d30a2790d42f38fb52355463bbd80392b8a606c9bc4811a553a515252759`다.

추가 비동기 검사는 실제 완료/false 응답·거절·Client 반납·현재 명령/다섯 물리 교체, 동기 API의 잘못된 Promise, State7 후반과 즉시8의 서로 다른 대기를 포함한다. 실제 일반 Session/Front·MessagePort·TCP listener를 사용하는 검사3개는 완료 전 상태·완료 뒤 phase8/next9·현재 주소20BYTE 전체·기한/Player 불변, 보호 채널 실패, Session 반납 뒤 늦은 OS 완료 거부와 소켓 정리를 확인한다. 타입/주소·State 성공을 합성하지 않는다. 수신/일반 전투 왕복이나 게임 프레임을 완료로 합산하지 않는다.

초기 실제 접속 검사에서는 async Front의 첫 Promise가 끝나기 전에 phase7을 기대했다. 실제 State8 연결 장치에 진입한 신호를 기다려 OS 대기 경계를 정확히 관측하도록 고쳤다. 전체20BYTE 비교를 추가하면서 IPv4 sockaddr 길이DWORD가16인 실제 반환과 초안 입력20의 차이도 확인해 명시 입력을 고쳤다. 실패 로그는 `elecpj/out`에 남겼다.

실행 호스트는 HJOW-Athlon이며 실제 임시 loopback TCP와 MessagePort만 사용했다. 게임 Run/창·캠페인·음향·원본 쓰기는 실행하지 않았다.

## 검증

- 상태/비동기/Client 집중43/43,1.8010744초. 기존 x86관측33행과 실제 전역/720BYTE를 포함한다.
- 최종 Electron Session/World·TCP/경계 관련44/44,5.2007574초. 실제 OS3사례와 E1778 CPP18사례 재생도 포함한다.
- 웹 상태/Client/Front·앱 로그인 관련89/89,18.9609819초.
- Electron 메타·자연 Client·로그인·실제 상태 시작 관련118/118,16.1913657초.
- 번들 일치1/1,62.6733062초. 양쪽 lint 통과. 웹 빌드61.550초, Electron 렌더러38.135초·host10.460초.
- 웹5,928,281BYTE·Electron6,784,011BYTE. Electron 대응표211행(port103/adapt25/partial5/todo65/skip12/-1) 원천 일치, 공유 경계57파일·직접 throw29곳/15파일 유지.
- 웹 대응표 checkMap API1,160행 오류0/partial·todo0. E1778 `da2c874d7` 이후 `cpppj/src` 변경이 없어 그때 기록한 기준선 뒤 제외4행·대응표 밖48파일 판정을 유지한다.

최종 위 검사는 실패·취소·미실행·todo0이다. 전체 정기는 Electron E1777 1,398/1,398·웹 E1776 Node26/22 각7,173을 유지한다. 다음 Electron/웹 Node26 전체는 E1780, 웹 Node22는 E1784다. 실제 게임/새 표시 장면을 제품에 공개한 단위가 아니므로 E1774 고정 시각4/4·세 화면비0픽셀 근거를 유지한다.

## 다음 작업

b2에서 같은 요청과 실제 제품 World/전송 공장을 연결하고 완료 뒤 HUD/입력을 공개한다. 이어서 Native Guide/Gump 입력과 현재 Source, LAN 전송/MOD 및 실제 개발/배포 두 앱 Start를 확인한다. E1780은 Electron/웹 Node26 정기 전체 검사 차수다. 사용자 공격·포획·희생·승리 제한을 유지한다.
