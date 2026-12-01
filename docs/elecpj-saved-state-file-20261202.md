# Electron 저장 상태 파일 reader 장치 — WB04-E1563

메인 프로세스의 `SavedStateFile`은 사용자 `Saves/!state.dat` 하나만 읽는다. CPP `SavedStateFileRead.cpp`(`452b8a9d4122f8104060daeb6d202a639041b463`)의 실제 순차 파일 읽기에 대응하는 장치이며, 같은 Client 전역을 통한 부모 조립과 검증된 이미지 reader·재접속은 후속이다. `SavedStateFiles`의 삭제/CRT 오류 매핑도 이 단위에 포함하지 않는다.

preload의 `savedState` API는 고정 경로 조회·존재·열기·최대256BYTE 순차 읽기·닫기만 제공한다. 메인은 최상위 현재 창/인수 개수/정확한 요청 필드를 확인한다. renderer는 임의 경로/쓰기/OS fd를 요청할 수 없다. 열기 토큰은 단일 현재 reader의 세대이며 새 열기로 덮거나 이전 세대에서 읽고 닫을 수 없다. 창/앱 종료는 열린 reader를 반납한다.

생성/경로/부재 조회는 폴더나 파일을 만들지 않는다. 같은 root/Saves/파일의 링크는 거부한다. 원문 파일 속성 관문처럼 디렉터리도 존재로 답하지만 열기에서 일반 파일이 아니면 실패한다. read는 같은 실제 fd에서 현재 위치를 진행하고 받은 BYTE만 반환한다. 닫기 전에 lease를 비워 close 실패의 중복 반납을 막는다. Node 파일 장치는 renderer/모드에 노출하지 않는다.

렌더러의 `makeSavedStateFileReadHooks`는 같은 Client `RawFileName` 고리의 논리 `d/!state.dat` Format과 실제 open의 Device 소비를 보존한다. 실제 경로는 CPP 5차와 같이 Unicode 사용자 경로로 바꾼다. 존재할 때만 명시 scratch의 현재 할당 입력을 빌리고 E1562 reader가 요청한 target에 받은 부분만 쓴다. 웹 환경의 현재 할당 입력 적응과 같이 새 JS 배열의 남은0을 사용하며 원본 미정 stack BYTE 일치를 주장하지 않는다.

## 검증

집중8건(새5·기존 reader3)이 실제 한글 사용자 파일976/972BYTE, signed 시각·8개 메타데이터·이전 handle, 같은 파일명 고리, 파일 내용/mtime 보존, 부재·디렉터리·링크, 단일 fd/세대·부분 읽기, 실제 OS read 실패의 한 번 반납, IPC 권한/잘못된 요청, 실제 preload 코드를 확인한다. 원본 파일과 CD는 수정하지 않았다. 실제 게임 창은 실행하지 않았다.

첫 검사에서 Windows Device 고리가 `C:`를 돌려주는 정상 동작을 빈 문자열로 잘못 기대한 시험을 고쳤다. 첫 빌드의 시험용 getter-return 오류도 getter가 `assert.fail`을 반환하도록 고쳤다. 제품 실패를 숨기거나 원본 기대 자료를 바꾸지 않았다.

Node26 집중8/8(0.671초, `elecpj/out/e1563-focused-final.log`), Node22 새 집중5/5(0.566초, `e1563-node22-focused.log`), Electron 전체190/190(113.330초, 실패/취소/미실행0, `e1563-electron-tests.log`), lint와 renderer/host 빌드 통과(`e1563-lint.log`·`e1563-build-final.log`)다. Electron renderer 번들은 기존5,921,350BYTE이며 새 메인/preload 장치가 추가됐다. 대응표210행은 원천과 같고 port21·partial1·todo166, 공유 웹 경계58파일/직접throw29곳도 일치한다.
