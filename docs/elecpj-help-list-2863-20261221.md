# Electron 개발자 조각 목록 HTML 이식(E2863)

사용자 결정 D-EL-9의 EL-9-71을 완료했다. 원래 실행 단추가 없는 `CreateHelpList` 개발자 명령을 같은 일반 입력 `0200009Ch`·스크립트 이름표에 연결했다. 같은 Help 창/파서의 직접 Show와 E2859 스트림을 사용하며 별도 출력용 UI 사본을 만들지 않는다. 웹의 기존 제외 범위는 유지했다.

## 사용법

실행 중 페이지의 로컬 CDP 개발 평가 환경에서 `window.netstorm._runScriptCommand({name:'CreateHelpList',argument:''})`를 호출하면 실제 일반 입력 큐가 명령을 소비한다. 메인 메뉴와 미션 모두 지원한다. 실행 단추는 원본처럼 추가하지 않았다. 완료 안내의 ‘생성된 파일 열기’는 고정 파일만 OS 기본 HTML 뷰어에 전달한다. renderer가 경로나 실행 파일을 고를 수 없다.

출력은 Windows의 Netstorm 사용자 저장 루트 아래 `Cache/NetStormPieceList.html`, Linux/macOS는 `$HOME/.netstorm/Cache/NetStormPieceList.html`이다. 검사에서 `NETSTORM_USER_DATA`를 지정하면 그 루트의 Cache에 쓴다. 파일은 UTF-8이며 원본 r+b 동작처럼 기존 파일의 끝을 자르지 않는다. 더 짧은 출력 뒤에 이전 꼬리가 남는 것도 같은 계약이다.

저장소에서 `node elecpj/tools/smoke-piece-list-packaged.mjs <압축 해제 폴더> <새 결과 폴더>`로 실제 호출/생성을 재현할 수 있다. 의존성이 설치된 개발 저장소와 검증 가능한 새 Windows 배포 폴더가 필요하다. 두 실제 게임 창을 순차 실행하고 결과 폴더의 `english`·`korean/UserData/Cache`에 파일·PNG·로그·JSON을 남긴다. 기존 결과 폴더는 덮지 않는다. AGENTS의 실제 창 실행 규칙과 호스트 예외를 따른다.

## 원문·파일 계약

모든 현재 TYPE188개를 순회하며 flags2가 비영인103개만 첫 NUL까지의 이름+`Type`으로 Show하고 `<p>`를 쓴다. 지식·월드·임무로 목록을 추가 필터링하지 않는다. 제외 TYPE도 Cleanup을 거친다. `<html>`→현재 파서/정보→`<p>`→`</html>`→stream 분리→Close→Help 닫기→pieceDump→지역 소멸 순서다. 실패 전 파일/Show/정리의 부분 효과는 롤백하지 않고 같은 지역 FILE을 반납한다.

파일은 main의 고정 사용자 Cache에서만 열고, preload에는 제한된 open/write/close와 불투명 대여만 공개한다. 경로·Node API는 renderer/모드에 주지 않는다. 문서 교체/종료는 남은 자기 FILE을 닫고, 오류는 기존 사용자 로그와 여섯 언어 Tell에 표시한다. 원시 오류를 HTML에 삽입하지 않는다. 기존 파일을 r+로 열고 실패하면 w+로 생성하며, 짧은 쓰기를 재시도/원자 교체로 바꾸지 않는다.

원본 목록은 별도 이미지 파일을 만들지 않는다. `<c>`·마나 그림 표기·링크 등 원시 HTML 스트림을 보존하므로 현대 웹 문서로 재구성하거나 원문 자산을 새 PNG로 바꾸지 않았다. 내부 효과/섬 등36개 TYPE은 원본 도움말에 해당 앵커가 없어 빈 목록 구간과 기존 경고가 남는다. 출력에서 이 TYPE을 임의로 제외하거나 설명을 창작하지 않았다. OS 기본 뷰어의 실제 렌더링 품질은 이번 자동 검증 범위가 아니다.

## 검증과 발견한 결함

독립 PE의 HTML3행을 실제 같은 Help/파서/OS 파일 전체 바이트와 대조했다. 일반 입력128행의 Guide→Gump→뗌·정지/Console/편집/미션 무관 계약, TYPE 이름 첫 NUL/길이 실패·부재 Help, 스크립트 큐와 메뉴 FIFO도 검사했다. 실제 파일의 UTF-8·r+b 꼬리·짧은 쓰기/디스크 오류 접두·반납/재시도·preload/권한·뷰어 오류 검사가 통과했다. 새18검사·Electron 관련47/47과 공유 관문 결과는 [JSON](elecpj-help-list-2863-20261221.json)에 집계했다.

첫 집중 실행의 스크립트 테스트는 실제 키가 `editor.command`인데 `script.command`로 부른 검사 오류였다. getter-return lint와 새 FIFO 테스트의 괄호 오타도 수정했다. 원본 fixture/기존 단언은 변경하지 않았다.

첫 새 ZIP에서는 스크립트가 큐에 들어간 뒤 메인 메뉴에서 소비되지 않아 파일이 없었다. World 없는 입력 루프의 처리 목록에 이 명령이 빠진 실제 결함이다. 기존 큐 머리 처리에만 추가하고 앞의 다른 사건을 추월하지 않는 검사를 넣었다. 첫 ZIP/실패 보고를 보존하고 수정본 ZIP을 다시 만들었다.

수정 ZIP의 영어 메인 메뉴 생성62,668바이트·반복 꼬리 보존·1-1 실제 현재 월드 정보 출력, 한국어의 실제 파일 자리 폴더 차단→오류 창/파일 로그→같은 앱 재시도70,477바이트가 통과했다. 매 생성마다103개 실제 Show 순서와 TYPE71/78의 현재 정보 HTML·비용200/300 포함을 확인했다. 두 EXE 정상 종료0, 페이지/console 오류0·외부 HTTP 요청0이다. 영어는 세 번 생성으로 앵커 부재 경고108건, 한국어는 앵커 부재36건과 유도 오류 경고2건이 있어 무경고 실행이라고 하지 않는다. 완료·오류 PNG를 직접 확인했다. 미션은 진입/파일 출력만 진행했다.

최종 ZIP은 `extracted/elecpj-help-list-2863-package-r2/Netstorm-11.01-win-x64-2863-r2.zip`,315,149,089바이트·2,253항목, SHA-256 `e8ecfb88e5d030beed369dc4274849b453b58c63c05442b226a7512dc84ece86`이다. EXE SHA-256은 `9c3f651dd0d5d4de21583b8a9fcc3e75e0936b6f9b4a2efbf8e4c106649ecf39`다. 실행명/아키텍처·아이콘·버전·외장 글꼴/전 자산을 기존 검증기로 확인했고 동봉 renderer/host5파일은 현재 빌드와 일치한다. 기준 `1d0011212`에 E2863 미커밋 제품 변경을 적용한 빌드이며 `source.json`의 해시로 구별한다.

원시 패키지·실패/성공 실제 보고·PNG·생성 HTML·오류 로그는 `extracted/elecpj-help-list-2863-package*`·`elecpj-help-list-2863-runtime*`·`helplist-2863-*`에 보존했다. 양쪽 배포 빌드·웹 공유 관문15/15·Node22 집중18/18·Electron lint를 통과했고 웹 번들은6,173,390바이트로 동일하다. Electron 대응표는 port123/adapt42/partial47/todo1/skip14/제외1이며 기존 base/출처 표지는 유지했다. 비회귀 누계 Electron3/3·Node26 1/4·Node22 4/8이므로 다음은 Electron 정기 전체다.
