# 새 지도 이름 창의 제품 연결 — WB04-E1588

Edit 목록의 실제 Create New Map 단추가 읽는 `LOADLOADFORT` 본문의 `Tell LoadEditable`와 `NewFort,0`을 연결했다. `NewFort`는 원문 일반 명령0x02000079를 실제40칸 큐에 예약한다. 이름 확정은 같은80칸 문자열 고리의 토큰을 두 인자에 복제해 ReadFort(0x020000ca)를 같은 큐에 넣고, 현재 입력 단계가 다음 State1을 예약한다. 실제 World 설치/State4 확정은 다음 Poll에서 수행한다.

`NetstormEditorNameUi`가 실제 Client Root·GumpHelp·문자/장식/배경/돌 버튼·클립보드와 보호 파일 workspace를 빌린다. 제품 수집기·CRT 정렬·가상 Draw가 이름 창을8비트 표면에 출력한다. 중복 이름은 같은 실제 NameRequired Tell을 이름 창 위에 열고, 확인 뒤 같은 입력 창으로 돌아온다. 취소는 가렸던 실제 목록을 복원한다. 이름 존재 확인에는 아직 사용자 경로로 이관되지 않은 source/완료 삭제 장부도 반영한다. 원본 파일은 수정하지 않는다.

공유 앱에는 선택적 `input.dialog`·`input.frame` 경계만 추가했다. 웹 제공자가 없으면 기존 모달 토큰·State Poll→Guide→입력 순서를 유지한다. World 없는 모달도 기존 키/붙여넣기 큐를 이용하며 가짜 Guide·Session·Gump 토큰을 만들지 않는다. Electron 전용 UI/파일/명령 구현은 elecpj에만 있다.

첫 실제 앱 검사는 이름 창의 반복 attach가 형제 링크를 중복시켜 다음 World HUD 정리를 실패시키는 문제를 드러냈다. 재배치 전에 원문 Push로 기존 링크를 분리했다. 원본 본문의 인라인 Tell은 기존 웹 해석기에서 미구현이므로 Electron 목록 확장에서 해당 LoadEditable 분기를 연결했다. 시험 반납 순서도 HUD→Root로 정정했다.

실제 첫 창 시험은 NameRequired의 OK가 원문 `DoNothing,0`인 점을 놓쳐 안내 종료 뒤 이름 입력이 막히는 문제를 발견했다. 실제 Tell 버튼을 누르는 검사로 재현하고 안내 객체를 반납하도록 수정했다. 해당 실제 창은 실패/시간 초과 근거로 보존하며 완료로 세지 않는다.

초기 빌드와 전체 검사를 겹쳐 renderer의 output.clean이 editor-host.cjs를 지운 경합(전체299/303, Node22관련7/10)을 일으켰다. 최종 렌더러/호스트 빌드가 모두 끝난 뒤 검사를 다시 실행한다.

최종 Node26 신규3/3(7.918초, `e1588-notice-button.log`), Node22 관련10/10(14.312초, `e1588-node22-final.log`), Electron전체303/303(169.260초, `e1588-electron-final.log`), 양쪽lint/운영빌드·경계/대응표 검사를 통과했다. Chromium Tutorial1 L2도1/1(50.8초, `extracted/webpj-e1588-l2.log`)로 기존 실제 웹 미션 입력/State를 대조했다. 번들은 웹5,909,159바이트·Electron6,077,493바이트다.

실제 Electron 창(`HJOW-Athlon`, 실행 확인 예외)은 `elecpj/out/e1588-live-verified/report.json`에 기록했다. 실제 Edit/Create New Map→Cancel→Create New Map→TEST01 중복→실제OK→Home/Shift-End로 이름 교체→LiveNameFresh의 State1/4와 자연40프레임을 통과했다. editor1·loaded/worldBound true·프레임333, 페이지/console오류0·renderer요청366·외부HTTP0·process/require 비노출이다. NameRequired와 신규 빈 맵/팔레트 HUD 스크린샷도 시각 확인했다. 섬 추가0x02000022는 아직 미연결이며 여기서 편집 행동 완료로 세지 않는다.

정기 웹 Node26 첫 전체는7117/7118(1033.027초)로, 공유 소스 변경 뒤 빌드와 검사를 겹쳐 검사 시작 시의 이전 번들5,909,017바이트를 읽은 크기/바이트 비교1건만 실패했다. Git HEAD를 읽는 검사가 아니라 시작 때의 실제 파일을 읽는다. 최종 웹 빌드 완료 뒤 WWW/번들을 고정하고 `extracted/webpj-e1588-node26-verified.log`에 전체 재검사를 실행 중이다. 최종 재검사7,118/7,118(924.483초, 실패/취소/미실행0)을 완료했다. [전체 결과](webpj-node26-e1588-20261202.md)를 따른다. 실제 Save as(mode1)·편집 명령/섬·전체 저장·종료/복귀는 다음 작업이며 이 단위를 해당 완료로 세지 않는다.
