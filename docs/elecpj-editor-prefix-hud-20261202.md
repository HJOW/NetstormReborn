# 편집 파일 전 HUD와 실제 생산 동기화 — WB04-E1584

`withSessionEditorPrefixUi`가 실제 준비된 Editor World의 State1/2에서 파일 checkpoint 전 HUD1을 한 번 실행한다. 같은 Session/Client와 아직 시작하지 않은 checkpoint를 확인하고 생산 동기화만 동기 범위에서 허용한다. 커서·일반 입력·loaded·프레임은 계속 닫는다. 예외는 이미 실행한 HUD 효과와 시작 표식을 남기고 범위만 반납한다. 중첩·다른 State·설치 후 재진입·비동기 반환을 거부한다.

실제 앱의 Gump 분배를 시험하면서 기존 생산 패널이 `0200003d`를 처리하지 않던 누락을 확인했다. `RawProductionControls.cpp`의 실제 Handle처럼 HUD 모드를 기존 `handleHudMode`에 보내고 0을 반환한다. 명령 분배는 준비된 Native HUD가 명시적으로 켠 패널만 사용한다. 일반 웹 캠페인은 기존 직접 설치 흐름을 유지한다. 이 경로가 활성화되자 같은 기술 객체를 후속 HUD/최종 도킹에서 다시 Bind할 때 웹의 추가 중복 방지 조건이 예외를 내는 것도 확인했다. 원문 Bind처럼 기존 Form을 먼저 지우지 않고 새 Form을 연결하도록 수정했다. 이전 Form은 같은 객체/World 수명이 반납한다. 객체0 무동작·부모 소실 통지의 기존 반납 계약은 유지한다.

비교한 CPP 파일 해시: `RawCampaignSession.cpp` `be43755cbaf05344ffa7a522efce3c16d551a6e4`, `RawProductionControls.cpp` `2b26f766da15c63ecfca5ef223532a5cdb5a7dfb`, `UberEditor.inc` `86bb258a1520eccc25a082a2078557821f8f5583`. 해당 부모의 State6/일반 복귀 확장은 후속이며 현재 Editor 경로는1/2만 허용한다.

신규3건은 실제 기존 TEST01·신규 앱의 Gump→같은 Session/Deck 동기화→보호 IPC checkpoint와 실패/반납을 검사한다. 기존 실제 앱 최종 UI3건과 Client Gump/생산 문맥/부모 소실 검사를 합친 Node26 관련29/29(18.380초, `elecpj/out/e1584-focused-final.log`)·Node22 같은29/29(40.407초, `e1584-node22-final.log`)이 통과했다. 첫 시험에서 HUD 미분배와 후속 중복 Bind 실패를 확인해 실제 본문을 연결했다.

첫 전역 HUD 분배는 일반 캠페인 State13에서 Form 호스트를 아직 설치하지 않은 순서와 충돌했다. Chromium3건 실패의 trace에서 확인하고 준비된 Native HUD만 명령 분배를 켜도록 수정했다. 최종 Chromium3/3(2.8분, `extracted/e1584-chromium-final.log`)에서 실제 Tutorial1 시작 덤프 L2와4:3 HUD·16:9/16:10/대형 변경을 대조했다. 포획/공격/희생/승리를 재현하지 않았다. 양쪽 lint/빌드도 통과했다.

첫 Electron 전체288건 중3실패는 동시 호스트 빌드의 산출물 교체로 `editor-host.cjs`가 잠깐 없어 발생했다. 빌드 완료 후 재실행288/288(150.029초)을 통과했다. 마지막 분배 범위 수정 뒤 Electron 해당 단위 전체288/288(106.857초, `e1584-electron-committed.log`)도 통과했다. 이 시점의 후속E1585 작업 중 시험 파일은 대상에서 제외했고 이 단위의 모든 시험을 실행했다. 웹 번들5,908,824BYTE·Electron 번들5,929,000BYTE다. 정기 웹 전체는 State 반복 진입에서 확인한 같은 Player 목록 재사용 보완(E1585)을 포함해 Node26→Node22 순서로 실행한다. 제품 명령·Native State 프레임·시작 저장 질문/Guide 미션 요청은 남았다.
