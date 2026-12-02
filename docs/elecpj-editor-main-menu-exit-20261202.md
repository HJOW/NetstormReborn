# 편집기의 메인 메뉴 복귀 — WB04-E1592

cpppj `UberEditor.inc`·`NativeFortSnapshot.cpp`(452b8a9d4122f8104060daeb6d202a639041b463), `EditorSaveGoMain.cpp`(b37bd01a56f529cf65cf8b015ae888b094885d6d)와 이미 이식한 공유 NativeMainMenuState·NativeIntroState·RawLocalMissionState를 실제 앱에 연결했다. 새 Electron 전용 구현은 `elecpj/src/editor/netstorm-editor-main-menu.js`에 있다. 공유 웹 소스/번들은 E1591 그대로다.

원문 Game ▸ Main Menu의 `LeaveEditMode` 세 단추를 사용한다. Yes는 현재 manager 관문과 독립 Battle/Fort snapshot·Notify가 정상 복귀한 뒤에만 같은 next[0]에3을 예약한다. No는 저장 없이 같은3을 예약한다. Cancel은 편집을 유지한다. 읽기 전용·isMine·preventSave·숨김 Player의 원래 저장 억제 정책을 강제로 해제하지 않는다. 작업 파일 쓰기 실패는 next3을 예약하지 않고 같은 World/State를 보존한다. 실제 파일 충돌을 해소한 뒤 같은 API의 재호출도 검사했다. 제품 프레임의 예외는 기존 공통 오류 경계로 전달하며 저장 실패 UI/프레임 재개까지 확인한 것은 아니다. 시나리오 문서 UI/보류 문서 저장은 후속이다.

State3는 기존 실제 Client의 최초 메뉴 DWORD·SceneMusicState 결과·배경·Fort 이름을 빌려 공통 준비를 실행한다. 같은 World/Gump/Form/입력/HUD를 원래 정리 부모로 반납하고, 새 HUD·Core·Player·전송·renderer·옵션을 연결한다. World 없이 HUD1/생산 동기화를 실행하고 현재/pending 이름 첫 BYTE·Guide·제목·Tell·실제 사용자 저장 reader를 처리한다. 원문 후반의 주변음 기한/곡 요청/팔레트 뒤 next4만 예약하고, 다음 Poll4에서 별도로 확정한다. 새 World를 만들어 메뉴를 가장하지 않으며 기존 웹 `_enterMainMenu`의 초기 효과를 중복 호출하지 않는다. 메뉴 ser22 요청은 기존 실제 앱의 메뉴 반복 재생 경로를 사용하고, 반납한 전투 구동기를 begin으로 다시 시작하지 않아 음악 battle0과 메뉴 전용 재생을 유지한다. 음악 기한/청취의 원본 동일성 대조 완료를 뜻하지 않는다.

제품 초기 메뉴는 원문 `intro` 키가 미기재일 수 있다. 이 경우 State3가 즉시 예약하는39→40→41→3도 같은 Native 분배기에서 처리한다.39는 실제 전체 정리·채팅 숨김·모드/Core/renderer/HUD·경로 조회·intro 표식을 수행한다. 현재 배포 가상 파일에 영상이 없으면 실제 조회가 null을 반환하고 재생기는 생성되지 않아40에서41로 진행한다. 영상 데이터가 존재하는 경로는 해독기 미연결 오류를 낸다. 설치 경로 밖 OS 파일을 임의로 읽지 않는다. 실제 SMK 재생·제목 State42는 완료 범위가 아니다.

최근 유효한 저장 파일의 재접속 질문 UI/재접속, 결과별 저장 파일 삭제, Tell이 다른 Fort로 전환하는 이어 설치, Tell 뒤 EditorPlayers 재설치는 선택 위치의 명시 미연결로 남는다. 보통 편집기의 결과0·출처0·저장 파일 부재/검사 꺼짐 경로를 연결한 것이며 Test Battle·LAN 전체 복귀 완료를 뜻하지 않는다.

검증 중에는 다음을 바로잡았다. 최초 Yes 파일 비교 시험이 헤더+8의 isMine을1로 만들어 원문 Notify가 쓰기 전 반환했다. 실제 Editor 헤더를 유지하고 쓰기 허용 정책을 명시해 고쳤다. Money 저장은 SP가 아닌 게임 난수를 읽으므로 SP 변경 대신 실제 난수 상태를 진행시켰다. 첫 실제 창 시험은 intro 미기재로 즉시39에 도달해 미연결 오류가 났으며, 설정을 강제로1로 바꾸지 않고 위 Native 인트로 부재 경로를 연결했다. 실패 결과는 `elecpj/out/e1592-live-exit/`에 보존한다.

Electron 전체315/315(377.672초, `elecpj/out/e1592-electron-tests.log`), 최종 renderer/host 빌드·lint와 대응표210행/경계57파일·직접throw29곳/15파일을 통과했다. 웹 Node26 정기 전체7,121/7,121(714.248초, `extracted/webpj-e1592-node26.log`)도 통과했다. 웹 번들은5,910,539바이트로 E1591과 같고 Electron 번들은6,091,451바이트다. Node22 관련23/23(257.435초, `elecpj/out/e1592-node22-focused.log`)도 통과했다. Node26→Node22 정기 전체도 각7,121/7,121로 순차 완료해 WWW/웹 번들 고정을 해제했다([근거](webpj-node26-node22-e1592-20261202.md)).

실제 창 최종 결과는 `elecpj/out/e1592-live-final/report.json`이다. HJOW-Athlon 실행 확인 예외를 적용했다. TEST01 목록 열기→실제 Edit ▸ Save as→저장본 재열기→Game ▸ Main Menu의 Cancel/No/Yes→목록 재열기→실제 Create New Map/이름 키 입력→LiveExitFresh 저장 복귀→목록 재열기→No 복귀를 수행했다. 12개 관측에서 편집7곳은 editor1·loaded/worldBound true·자연40프레임을 통과했다(프레임160/362/443/660/817/1007/1144). 메뉴5곳은 World/대여/Editor/Guide가 없고 current/pending 빈 이름·phase4·next0·음악 battle0·전투 구동기 없음이다. Save as/Cancel 직후 같은 World·재열기 뒤 다른 World와 No 전후 파일 바이트 동일도 확인했다. 실제 메뉴/빈 신규 월드/복귀 화면을 육안 검사했다. 페이지/console오류0·요청371·외부HTTP0·process/require 비노출이다.

후반 창 검사 도구의 대기는 제품 오류가 아니었다. 목록은 실제 파일명 `livesavedcopy`를 반환하지만 도구가 `LiveSavedCopy`와 대소문자까지 비교했다. 최종 실행의 실제 요청/반환 이름을 기록하고 원문 ASCII 대소문자 무시 규칙으로 비교해 바로잡았다. 표시 제목이 중복되어도 인자가 일치하는 실제 행을 마우스로 누르게 보완했다. 이 두 도구 보완은 게임의 파일명/카탈로그 정책을 바꾸지 않는다. 중간 실패 결과 `e1592-live-verified`·`e1592-live-all-exit`도 보존한다.

E1593 후속에서 [고정 checkpoint 삭제 API](elecpj-saved-state-delete-20261202.md)를 연결했다. 결과 분기는 실제 삭제 뒤 미연결 결과 음악 위치에서 멈춘다. 최근 저장 질문/재접속·결과 음악/잠금·LAN 복구 거래와 나머지 특별 복귀는 계속 후속이다.
