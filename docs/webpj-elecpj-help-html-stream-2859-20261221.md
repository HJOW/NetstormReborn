# 개발자 조각 목록의 Help HTML 출력 기반(E2859)

EL-9-71을 공개 경계로 나눠 첫 기반 EL-9-73을 완료했다. `QuickHelpHtml.cpp::After/Info`와 `QuickHelpWindow.cpp::Show`, `QuickHelpListIntegrationTests.cpp`의 실제 스트림 계약을 공유 Help 파서/창에 연결했다. Electron 파일 장치와 CreateHelpList 일반 입력/스크립트, 실제 파일 생성은 다음 단위이며 두 host todo는 유지한다.

`renderHelpTopic`의 선택적 stream은 표시/치환 전 원문을 즉시 전달한다. afterTag는 현재 `>` 다음 평문과 다음 태그의 첫 `>`까지 읽되 본문 파서의 cursor를 바꾸지 않는다. 정보 HTML은 정보 pane 파싱 전에 한 번 기록한다. 중첩 파서는 기본 링크/조건/그림 훅만 공유해 파생 afterTag로 같은 HTML을 다시 쓰지 않는다. 첫 NUL 이후는 기록하지 않고 실제 writer 예외는 그 자리에서 전달한다. 기본 스트림은 null이며 웹의 파일/Node 기능은 추가하지 않았다.

HelpWindow의 직접 `show`는 같은 창의 본문·그림을 바꾸며 방문 기록이나 TYPE 이름 조회를 추가하지 않는다. 원래 `open`은 기록/이름 조회 뒤 이 경계를 사용한다. `outputStream`을 반납하면 기존 일반 도움말로 돌아간다. 이 기능은 원래 Show를 그대로 호출하는 CreateHelpList 부모를 위한 것이며 별도 출력용 도움말 사본을 만들지 않는다.

독립 PE 관측 `cpppj/tests/fixtures/quick-help-list-html-x86.tsv`의 세 행(평문/태그, 동적 TYPE 정보, CRLF/링크)과 스트림 바이트가 정확히 일치했다. 실제 Help 로더가 추가한 마지막 LF도 CPP 통합 검사와 같이 대조했다. 기대 fixture와 원본 파일은 수정하지 않았다. NUL·치환 전 원문·실제 쓰기 실패/접두 보존과 실제 자원/창의 직접 Show·기록/반납까지 새6검사로 확인했다.

기존 원본 Help 화면·정보/링크/Back·월드 없는188 TYPE를 포함해 Node26과 Node22 각각30/30 통과했다. Electron 연관/host/map11/11·양쪽 lint/build·웹 공유 관문12/12·Electron 대응표/분리 경계도 통과했다. 웹 추적 번들은6,173,390바이트다. [결과](webpj-elecpj-help-html-stream-2859-20261221.json), 원시 로그는 `extracted/helplist-2859-*`다. 실제 창 프로세스를 띄우거나 HTML 파일을 생성한 검증으로 확대하지 않는다.

원본 목록은 별도 그림 파일을 만들지 않고 `<c>`·그림 표기·링크 등 원래 스트림 바이트를 쓴다. 다음 파일 이식은 이 원문 계약과 UTF-8 저장·고정 사용자 Cache·기존 r+b 꼬리 보존·실패 수명을 검증하고, 실제 저장 위치에 맞는 완료 안내/호출 사용법을 제공한다. 사용자 결정 D-EL-9는 유지된다.

비회귀1단위로 Electron1/3·Node26 4/4·Node22 2/8이므로 다음은 Node26 정기 전체다.
