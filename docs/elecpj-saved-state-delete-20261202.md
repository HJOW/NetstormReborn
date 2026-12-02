# 고정 저장 상태 삭제 — WB04-E1593

cpppj `SavedStateFiles.cpp/.h`(452b8a9d4122f8104060daeb6d202a639041b463)의 고정 사용자 경로·이름 고리와0/-1 반환 정책을 Electron의 실제 제한 장치에 연결했다. `deleteClientSavedState`는 같은 Client RawFileName10칸 고리에 root/d/!state.dat를 작성하고 상대 접두를 확인한 뒤 고정 사용자 경로/삭제를 호출한다. 임의 경로를 전달하지 않으며 이름 고리의 현재 뷰 `.text`를 읽는다.

preload의 `savedState.remove()`는 인자 없는 `{op:'remove'}`만 같은 고정 채널에 보낸다. 메인은 기존 최상위 창·요청 필드·고정 root/Saves/!state.dat·링크 검증을 거친다. 정상 삭제는0, 부재·디렉터리·읽기 전용·OS 삭제 실패는-1이다. 파일/폴더를 만들거나 속성을 바꾸지 않는다. 부모/링크 검증 실패는 기존 오류 기록/IPC 예외 경계를 유지한다. 파일 삭제가 실패해도 진행 중 읽기 lease를 강제로 닫거나 다른 fd/토큰으로 바꾸지 않는다.

Native State3 결과 분기의 실제 삭제 위치도 같은 장치에 연결했다. 결과1인 실제 앱 단위 시험에서 사용자 checkpoint만 삭제하고 설치 자료의 옛 d/!state.dat는 보존한다. 다음 결과/출처 음악·잠금은 아직 미연결이므로 그 위치에서 명시 중단하며 이전 phase4·현재3·현재 World·결과1을 보존한다. 완성되지 않은 결과곡 재생을 일반 메뉴 재생으로 처리하지 않는다. 특별 복귀 전체 완료를 뜻하지 않는다.

cpppj 최신 삭제 함수의 LAN 복구 거래/별도 기록 삭제는 EL-9(LAN)와 함께 연결할 후속이다. 이 단위는 고정 !state.dat 삭제이며 최근 저장 질문 UI·DelStateFile 제품 입력·재접속·결과 음악/잠금·다른 Fort 이어 설치·실제 영상/제목42는 남는다.

실패와 수정: 첫 집중 시험은 RawFileName의 반환 뷰를 문자열로 다뤄2건 실패했다. 실제 `.text` 접근으로 고쳤다. 별도 Windows 실파일 시험에서는 Node unlink가 읽기 전용 파일까지 지웠다. 원본 DeleteFileW의 읽기 전용 보존에 맞춰 쓰기 비트가 없는 파일을 실제 삭제 전에 거부했다. 수정 뒤 집중3/3(3.313초, `elecpj/out/e1593-delete-final.log`)을 통과했다. 실제 한글 경로/IPC·주변 options 보존·부재/고리·경로 실패/부분 효과·디렉터리/링크·OS 실패·읽기 lease와 Windows readonly를 포함한다.

Node22 관련23/23(121.138초, `elecpj/out/e1593-node22-focused.log`), lint·renderer/host 빌드와 웹 분리2/2(3.473초, `extracted/webpj-e1593-separation.log`)를 통과했다. 대응표210행/경계57파일·직접throw29곳/15파일도 유지한다. 웹 소스/번들은 변경하지 않았고 웹5,910,539바이트·Electron6,091,860바이트다. 정기 웹 전체는 E1592 Node26/22 각7,121건을 유지하며 다음 정기는E1596/E1600이다.

실제 Electron 창의 제한 preload→main 시험은 `elecpj/out/e1593-live-delete/report.json`이다. HJOW-Athlon 실행 확인 예외를 적용했으며 별도 UserData만 사용했다. 시작 클릭 화면에서 실제 고정 경로/동결 API와 정상 삭제0→부재-1→실제 readonly 보존-1→속성을 시험 코드로 복구한 뒤 삭제0을 확인했다. 주변 파일은 바이트 그대로다. 게임 구현이 readonly 속성을 바꾼 것은 아니다. 페이지/console오류0·요청98·외부HTTP0·process/require 비노출이다. 이 API 시험은 승리/포획/희생 같은 실제 플레이 재현을 포함하지 않는다.

Electron 전체318/318(184.883초, `elecpj/out/e1593-electron-tests.log`)을 통과했다. 실패/취소/건너뜀0이며 실제 파일을 다루는 모든 시험은 별도 임시 또는 out/UserData 루트에서 실행했다.

E1594 후속에서 [DelStateFile 제품 입력](elecpj-del-state-file-command-20261202.md)을 연결했다. 메뉴/World의 같은 큐·뗌/모달/앞선 사건과 상태 보존을 확인했으며 최근 저장 질문 UI/Yes 재접속은 남는다.
