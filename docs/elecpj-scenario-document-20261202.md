# 원문 보존형 시나리오 문서 — WB04-E1571

cpppj `client/ScenarioDocument.cpp/.h`(68a9545e25b148e5d4910fe532c9ec4009be8702)의 전체 문서 API를 이식했다. 문서는 게임 Config와 별도 소유자이며 무변경 CP1252/BOM/XOR 파일은 입력 바이트 그대로 직렬화한다. BOM 없는 UTF-8을 추측하지 않고 CP1252로 읽는다. XOR 서명·NUL·BOM UTF-8의 잘못된 최단 표현/범위/서로게이트를 거부하며 JavaScript 문자열의 고립 서로게이트도 자동 치환 전에 거부한다. 수정한 본문만 BOM UTF-8 평문으로 저장한다. Buffer 입력·직렬화 결과·C++ 값 복사 대응 `clone`은 독립 사본이다.

`raw`/키 탐색/섹션 탐색은 기존 실제 Config 부품을 사용한다. `setLiteral`은 첫 일치 값 구간만 바꾸고 키 철자·연속등호·들여쓰기·주석·중복·미지원 키/대본을 보존한다. 없는 키는 첫 Header 끝/첫 다른 섹션 앞에만 추가하며 기존 줄바꿈은 재작성하지 않는다. literal quote/백틱/매크로 escape와 마지막 백틱의 quote 밖 배치도 C++와 같다. `setSection`은 선택한 첫 본문만 변경하고 새로운 섹션 행을 거부한다. 없는 본문은 빈 END도 포함한 첫 END 앞에 추가한다.

기본 문서는 C++와 같은 Tutorial/번호0/SP5000/기술all/Go 안내만 생성한다. 사제·AI·승리 조건이나 파일을 자동 생성하지 않는다. 화면 제목의 HTML 제어문자와 Config literal을 별도로 보호한다. 실제 기본 english 파일의 보호 namespace 작성·삭제 표식/충돌과 제품 Scenario UI는 후속이다.

CPP 문서 계약의7가지 범주와 원본 loose/TAFF32대본을8건으로 검사했다. CP1252/XOR/BOM·입력/출력 사본·BOM 없는 유효UTF8의 CP1252 의미, 첫 값/주석·삽입/CR 단독, 실제 Config 치환의5가지 literal 왕복, 손상 입력/선택 quote 실패, 기본 Config/브리핑과 선택 본문·중복/END,32대본 전체 바이트 identity를 확인했다. 최초 집중1실패는 시험에서 `Config.loadBytes`의 명시 decoder 인자를 빠뜨린 것이며 실제 API 인자를 공급해 고쳤다. 최초 lint의 불필요 정규식 escape도 교정했다.

Node26 집중8/8(0.669초, `elecpj/out/e1571-focused-final.log`)·Node22 같은8/8(0.971초, `e1571-node22-focused.log`)을 통과했다. CPP 계약 대조와 실제 원본 대본 보존 시험이며 게임 실행 오라클/GUI 확인으로 확대하지 않는다. 원본/CD와 공유 웹 소스/두 번들은 변경하지 않았다.

Electron 전체236/236(79.007초, 실패/취소/미실행0, `elecpj/out/e1571-electron-tests.log`)·lint·대응표210행(port26/todo162)·경계57파일/직접throw29곳과 `git diff --check`도 통과했다. E1568 정기 웹 Node26→Node22 전체도각7,108건을 순차 완료했으며 최종 시간/로그는 [전송 단위 기록](elecpj-editor-local-transport-20261202.md)에 갱신했다. 다음 정기는E1572 Node26다.
