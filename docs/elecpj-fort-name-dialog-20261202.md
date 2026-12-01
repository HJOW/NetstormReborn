# 편집 이름 창의 원문 생성·확정 부모 — WB04-E1586

`fort-name-dialog.js`가 CPP `SaveFortNameDialog.cpp`의 이름 확정/취소와 `Show` 이름 창을 이식한다. 이름 창은 공유 숫자 입력창의 실제 부모 노드·두 버튼 기하·가상 입력/지연 Kill을 재사용하는 형제이며 공유 웹 동작을 변경하지 않는다. 아직 실제 문자/장식/팔레트 공장과 제품 CreateNewMap에 연결하지 않았다.

확정은 현재256BYTE CopyText→첫LF 절단→signed char CRT isalnum→공백/밑줄 추가 허용→경로/존재→현재 mode 재조회→필요한 readonly DWORD 해제→전체 이름/ReadFort 부모 순서다. trim/collapse를 추가하지 않고 존재하면 NameRequired를 요청한다. 취소 불가는 같은 안내 뒤0이다. 이름 변경 실패가 앞서 해제한 readonly를 되돌리지 않는다.

이름 창은 원문0xdc/VT517bc8/command32·입력 상한40·단일행·제외문자와 float32 기하를 유지한다. 제목과 창 폭을 만드는 순서는 기존 송금 창과 다르며 원문의 이름 창 순서를 따랐다. 초기 문자열 null과 빈 문자열도 구분한다. 외부 함수는 한 번 복사해 같은 공유 부모와 형제에 전달한다.

원본 PE 관측 `cpppj/tests/fixtures/save-fort-name-x86.tsv`288행의 반환·readonly·이름·전체 trace가 일치한다. queue trace는 관측 입력의 고정 command/token을 기록하는 외부 장치이며 실제 제품 큐 연결 완료로 세지 않는다. 추가 검사는 signed CRT 인자·늦은 mode 변경·실패 접두·NUL/header 폭과 공유 부모 노드 생성/기하/버튼을 확인한다. 원문 fixture 밖 기하는 CPP 소스 계약 검사이며 픽셀 동일성 검사는 아니다.

비교한 CPP 소스 해시 `c3d53d5c72e6d174ce0993c47e5630e1dcbc852a`, 원본 관측 해시 `f60a467232d4acfb875764d56c34ddcc56914c02`다. Node26 신규3/3(0.934초, `elecpj/out/e1586-name-final.log`)이 통과했다. Node22 같은3/3(1.541초, `elecpj/out/e1586-node22-final.log`)·최종 Electron 전체296/296(190.297초, `e1586-electron-tests.log`)·lint/빌드도 통과했다. 실패/취소/미실행0이다. 운영 Electron 번들은E1585의6,061,866BYTE로 유지된다. 실제 창을 새로 실행하지 않았고 공유 WWW/번들은 E1585 정기 회귀 동안 유지한다.

다음은 같은 실제 Gump의 문자 편집·제목/배경·돌 버튼·파일 장치에 연결하고 새 이름 UI를 제품에서 여는 단계다. 설명·HTML Input·Scenario 전용 형제 창도 별도 후속이다.
