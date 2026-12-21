# 한국어 Edit 메뉴 누락 보완(E2841)

EL-8-08을 완료했다. Test Battle·Main Menu·Save as...·Add Island·Scenario...·Cracked·Return to Editing·Human Player의 기존 공통 한국어 값을 공유 부분 번역표에 복사하고 공개 자산/매니페스트를 다시 만들었다. 공통 원본은 고치지 않았다. 실제 화면에서 추가 발견한 Set All Bridge는 공유 표에 ‘모든 다리 설정’을 추가하고 Electron 제품 표시 어댑터에서 번역한다. 원문 작성기의 고정 문자열·PE216행 호출 순서는 그대로다. 다른 언어의 기존 값과 미등록 원문 대체는 유지한다.

실제 HJOW-Athlon 창은 새 `NETSTORM_USER_DATA`를 사용했다. 한국어 시작 → Edit → TEST01을 실제 목록/다음 단추로 선택 → Game·Edit·다리 수준 메뉴 → Test Battle 진입/Go → Game의 편집으로 돌아가기 → Editor 복귀를 마쳤다. 화면에서 테스트 전투·메인 메뉴·다른 이름으로 저장·섬 추가·시나리오·약함·편집으로 돌아가기·모든 다리 설정을 확인했고, 같은 Editor의 실제 Player 이름 바이트도 ‘사람 플레이어’였다. 유닛/다리 배치·공격·포획·승리 조작은 하지 않았다. 최종 오류0·외부 HTTP0·정상 종료0이다. 새 ZIP/사람 문장 검수는 별도 잔여다.

초기 도구의 공개 번역 경로를 lang/korean에서 실제 d로 고쳤다. 첫 창은 언어 숫자7이 설정 규격에서 거절돼 열리지 않았으며 기존 도구처럼 URL로 한국어를 골랐다. 둘째 창은 Game 뒤 Escape/다음 클릭의 큐 경합으로 대기 실패했으나 제품 오류0·종료0이었다. 메뉴 입력 정리를 기다린 셋째 창에서8문구를 확인했다. 추가 하위 제목을 원문 작성기에서 번역한 시도는 원본 PE 호출 순서 검사1건에 실패해 되돌렸다. 최종 제품 표시 경계 방식은 원문216행을 포함한 관련12/12(Node26/22)을 통과했고 마지막 창도9문구 확인을 마쳤다. 이 실패들을 성공 실행으로 합산하지 않는다.

웹 한국어/용어표/설정/자산 관련50/50, 양쪽 lint/운영 빌드, 웹 번들/대응표/분리/자산21/21·Electron 경계/대응표를 확인했다. JS 웹 번들은 기존6,170,858바이트와 같다. 공개 자산511개, 경계56파일·직접 throw28곳/15파일 유지. UberEditor 대응표에는 이번 표시 보완만 적고 기존 partial/base를 유지했다.

최종 실제 화면/보고는 `extracted/elecpj-editor-korean-2841-runtime-final/`, 실패/중간 자료는 같은 접두의 runtime·runtime-r2·runtime-r3 폴더, 검사/빌드 로그는 `extracted/{webpj,elecpj}-editor-korean-2841-*.log`에 보존한다. [집계](elecpj-editor-korean-2841-20261221.json).

비회귀1단위 뒤 Electron3/3·Node26 2/4·Node22 8/8이다. 다음은 Electron 전체 뒤 Node22 전체를 순차 실행한다.
