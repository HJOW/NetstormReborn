# E1781 고정 사용자 저장 File writer

EL-9e2b의 실제 사용자 File·제한 IPC/preload와 Native 순차 쓰기 장치를 연결한다. 생성/조회는 파일을 만들지 않고, 원문 writer가 실제 open을 선택했을 때만 사용자 `Saves/!state.dat`를 만든다. 제품 World/전송 공장·정기/서버 장애 저장·복구 관찰/guard는 다음 부모에 남긴다.

## 근거와 범위

- CPP `SavedStateFiles.cpp`는 `452b8a9d4122f8104060daeb6d202a639041b463`, `SavedStateFileWrite.cpp`는 `c530861cfbef0caa482dd5e1c25694585a956407`을 기준으로 읽었다. 전자는 논리 `d/!state.dat` 이름 고리를 소비하고 실제 사용자 홈 경로를 선택한다. 후자는 mode2/create1을 원문 BaseFile의 `w+b`와 순차 한 element 쓰기에 연결한다.
- [E1780](elecpj-general-battle-reconnect-write-1780-20261206.md)의 실제 CPP Session 32사례/32호출 원문 fixture를 재사용한다. 새 기대 이미지를 JS writer로 만들지 않고 실제 디스크 파일을 CPP가 관측한 전체976BYTE와 비교한다. 고정 원문/도구 해시는 수정하지 않는다.
- 기존 메인 `SavedStateFile`은 고정 사용자 root/Saves/!state.dat와 한 현재 대여만 소유한다. `openWrite`·256BYTE 이하 순차 `write`·현재 writer `error`를 추가하고 같은 `close`를 사용한다. 토큰은 OS descriptor가 아니며 읽기/쓰기 대여는 교차 사용할 수 없다.
- 링크/디렉터리/readonly는 절삭 전에 거부하고 chmod·임의 경로·offset/seek를 제공하지 않는다. 실제 `w+`는 CPP의 binary `w+b`에 대응하며 Node에는 텍스트 FILE 변환이 없다.
- 짧은 write는 재시도하지 않는다. OS write 예외는 CRT처럼0BYTE/ferror로 남기고 원문은 나머지 쓰기를 계속한다. writer close 오류는 EOF(-1)로 반환하며 읽기 close 오류의 기존 예외 정책은 유지한다. 양쪽 모두 소유권을 먼저 반납해 중복 close하지 않는다.
- `makeSavedStateFileWriteHooks`는 현재 FileNames/경로를 실제 open 위치에서만 조회해 논리 Format와 Device 두 칸을 소비한다. 반환 hooks 생성 자체는 파일·이름·시각을 조회하지 않는다. 현재 Fort·wall/SP/진단/로그는 같은 Client/Session의 호출자가 제공한다.

Native 본문의 정상 반환은 실제 저장 성공 표시가 아니다. CPP `SavedStateFileWrite`의 선택 관찰/guard와 checkpoint 거래/복구 메타데이터는 아직 이 연결의 완료 범위가 아니다. 해당 대응표 행을 부분 이식으로 유지하고 EL-9e2c/3에서 마감한다. JS에는 CRT/Win32 TLS 오류 상태가 없으므로 errno/LastError 원문 보존 자체를 주장하지 않는다.

## 검증

- 신규 실제 IO10사례·기존 File7·E1780 CPP/Front36을 묶은 집중53/53: 4.2463925초. 실제 Session/General Front976BYTE와 기존 Native 전체 reader/삭제,975BYTE 짧은 쓰기·두 번째 write OS 오류 뒤 나머지64요청·close EOF·open 실패·Fort 조회 예외 뒤4BYTE 부분 파일을 확인했다. readonly/디렉터리/Saves junction과 잘못된 토큰/연산/폭/IPC 필드도 거부했다.
- 실제 Client 저장 reader·원문 reader538관측·기존 host/preload·자연 편집 State/Test Battle·결과 checkpoint 삭제 관련43/43: 166.0552938초. 이어 순차 실행한 웹 경계/원문 FileName 고리10/10: 1.8337429초. 실패·취소·미실행·todo는 모두0이다.
- 수정한 네 코드/시험의 정적 구문 검사와 집중 ESLint, 전체 Electron lint 통과. preload 설명을 개별 함수에 보완한 뒤 전체 lint도 통과했다.
- Electron 대응표211행 port104/adapt25/partial7/todo62/skip12/-1, 웹 경계57파일·직접 throw29곳/15파일 검사 통과. FileWrite/Files 두 행은 선택 관찰/guard·복구 거래 때문에 partial로 유지한다.
- 공유 WWW/번들 입력은 바꾸지 않았다. 메인/preload는 직접 배포 소스이며 새 renderer adapter는 아직 제품 부모가 import하지 않는다. 새 번들을 만들거나 같은 전체 회귀를 반복하지 않았다. 최신 정기 전체는 E1780 Electron1,458·웹 Node26 7,177이고 다음 Electron E1783·웹 Node26/22 E1784를 따른다. 실제 창/신규 프레임은 실행하지 않았다.

Native 오류를 임의로 성공으로 바꾸던 이전 writer는 없었다. 이번 구현에서 Node write/close 예외를 CRT의0/ferror·EOF로 구분해 Native 후속 쓰기를 유지했다. 집중과 관련 검사의 실패는 없었다. 기존 fixture나 CPP/원본 코드를 변경하지 않았다.

실제 File 검사는 이 시험이 새로 만든 한글 이름의 임시 사용자 루트만 사용한다. 원본/CD·기존 사용자 저장·Run/게임 창/OS 소켓·공격/포획/희생/승리는 실행하지 않는다. 제품 전투/재접속 성공으로 합산하지 않는다.
