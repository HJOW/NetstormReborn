# Test Battle 시작과 편집 복귀 부모 — WB04-E1570

cpppj `client/EditorTestBattle.cpp/.h`(9148dbab0eb8045c74ffce5a3fb26bfb5ce11ea7)의 명령020000c2를 이식했다. 뗌은 소비만 하며 `y==0`에서는 현재 snapshot→현재 Fort 이름의 주소 선택→기존 Guide finish/release→그 시점의 이름 소유 복사→새 Guide 공장→현재 mode1을 실행한다. 비영 `y`에서는 현재 Guide가 있을 때만 release→해제 뒤 현재 Fort 이름 조회/pending 복사→현재 선택 mode2→실제 편집 예약을 실행한다. pending 실패와 requestEdit 실패의 서로 다른 부분 효과를 보존한다.

공용 `beginGuideMission`/`closeGuideMission`을 그대로 사용한다. NUL을 포함하는 원본 BYTE 이름은 원문 string_view처럼 선택한 버퍼 주소를 빌리고 실제 String 변환을 finish/release 뒤까지 미룬다. 해제 중 현재 포인터가 다른 이름으로 바뀌어도 이미 선택한 버퍼는 유지하고 그 안에서 바뀐 길이/내용은 늦게 읽는다. NUL이 없는 제한 뷰는 원문 substr처럼 뷰 끝까지 허용한다. 상위 ANSI BYTE도 UTF-8 치환 없이 이진 문자열로 보존한다. 공유 웹 소스의 기본 동작은 바꾸지 않았다.

변경하지 않은 원본 `cpppj/tests/fixtures/editor-test-battle-x86.tsv`의 LF 정규화 SHA-256은 `5d0b1ec2926b27e159c1517d01c6ae2a6f66d32e96049948dc0b8e35b2b9e6fe`다. 최초14열의 입력/하위 mutation/중단만 설치하고 뒤14열의 owner/두 이름/주소/Guide/pending/새 필드/현재 선택/next/trace와 비교했다. 두 x87 제어어의174관측·중단12건 전체가 일치했다. 편집 복귀는 실제 `requestFortEdit`와 같은 `ClientLocalStateGlobals` next를 사용했다. `InputQueue`의0/1 인자·뗌/다른 명령·선택 장치 부재·상위 이름 BYTE도 검사했다.

새3건+기존 Guide 교체3건을 합친 Node26 관련6/6(1.307초, `elecpj/out/e1570-focused-final.log`)·Node22 같은6/6(1.303초, `e1570-node22-focused.log`)을 통과했다. 이 단위는 명령 부모와 공용 Guide 교체 API의 관측 대조이며 실제 `ClientCampaignGuide`·제품 메뉴·같은 Session/파일/월드·시나리오 sidecar/Test Battle 진입 GUI는 후속이다. 실제 게임 창은 실행하지 않았으며 보호 원본/CD와 두 번들은 변경하지 않았다.

Electron 전체228/228(98.484초, 실패/취소/미실행0, `elecpj/out/e1570-electron-tests.log`)·lint·대응표210행(port25/todo163)·경계57파일/실제throw29곳·`git diff --check`도 통과했다. E1568 Node22 웹 전체는 앞선 Node26 전체 통과 뒤 순차 실행 중이다.
