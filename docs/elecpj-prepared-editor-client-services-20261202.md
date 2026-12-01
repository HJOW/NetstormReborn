# 준비된 실제 Client 서비스와 최종 UI 통합 — WB04-E1579

CPP `UberEditor.inc`의 `InstallPreparedFortState`(452b8a9d4122f8104060daeb6d202a639041b463)가 명시하는 실제 Client 서비스 선택을 Electron 전용 조립 함수로 옮겼다. `makePreparedEditorClientServices(context, base)`는 같은 Gameplay/Surface/State/Player/Core/난수/SP/Kernel/Template/미션 옵션/kencloud/연결표/활동/Chat owner를 선택한다. 실제 파일·UI·오디오·게임 계산 장치는 base에서 공급하며 기본값으로 성공을 만들지 않는다.

Native 준비에서 이미 열고 공개한 같은 Editor 전송/Player1620BYTE를 검사한다. 조립 당시 선택한 전송을 Session 공장 호출에도 유지하고 다른 할당/연결표는 거부한다. 기존 캠페인 서비스에 들어 있을 수 있는 localLogin은 CPP의 reset처럼 제거한다. 전송을 다시 열거나 Player/Core/SP를 초기화하지 않는다. 확장 설치 수명은 이 서비스 조립마다 한 번만 발급한다.

새4건은 실제 Native 전체 정리/준비에서 시작해 기존 TEST01·신규 checkpoint, UI 모듈/후처리, 실제 `RawLocalMissionState` 공통36DWORD ret와 다음4, 최종 loaded·50게임/3공통 수신을 모두 연결한다. 같은 실제 큐의6ch Money 수신이 실제 SP 표시 갱신을 호출하고 Editor 고정 SP194162를 유지한다. 반납 후 원래32h Client F와 살아 있는 Client 전송도 보존한다. 서로 다른 Chat을 base에 주더라도 같은 실제 Client Chat을 선택한다.

미준비/미공개/다른 Player·난수/SP·Subscriber는 World 생성 전 거부하며 앞선 Native 값을 유지한다. UI 중단은 이미 끝난 World와 실제 전송을 남기고 loaded/수신을 공개하지 않는다. 최초 시험의 잘못된 Money 모듈 경로를 실제 `raw-construction-failure-packets.js`로 수정했다.

Node26 집중4/4(12.479초, `elecpj/out/e1579-focused.log`)·Node22 같은4/4(32.889초, `e1579-node22-focused.log`)와 Electron lint를 통과했다. Electron 전체269/269(131.451초, `e1579-electron-tests.log`)·lint/빌드·대응표210행/경계57파일도 통과했다. 실패/취소/미실행0이며 Electron 번들은5,927,755BYTE로 유지된다. 공유 웹 소스/번들은E1576으로 유지하며 Node22 전체 회귀가 진행 중이다.

제품 GameWorld 표시/프레임과 Edit DOM/입력 연결은 후속이다. 시험은 실제 공유 코어/파일/State를 실행한 통합 증거이며 실제 창 실행이나 사용자 플레이 완료로 기록하지 않는다.
