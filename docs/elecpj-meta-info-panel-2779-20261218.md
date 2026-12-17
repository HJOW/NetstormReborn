# elecpj 메타 정보창 옵션·참가자 입력 (E2779, 2026-12-18)

## 발견한 결함과 수정

| 증상 | 원인 | 수정 |
| --- | --- | --- |
| 옵션 행 왼쪽 클릭이 참가자 메뉴를 열거나 "NSInfo 현재 정렬표 범위" 오류 | 태그 사건 대응이 뒤바뀜: 원본 PE는 `0x54278c=02000025`(왼쪽), `0x542790=02000026`(오른쪽)인데 cpppj `RawMenuControls.cpp`와 이를 옮긴 Electron은 반대 | `client-ns-info-read.js`의 대응을 원본에 맞춤. 범위 밖 행의 루트 처리(40칸)는 건너뜀 |
| 옵션 값·제외 유닛을 골라도 "미구현 입력 사건을 버립니다" | NSInfo 메뉴 명령(12d/12e/bb/bc/ba)이 입력 루프에 없음 | 메타 명령 목록에 넣어 Gump 전달로 소비 |
| 명령 처리 중 "Gump 이벤트 링크 순환" | 전투 패널이 자신을 다시 붙여 형제 순회가 같은 노드를 다시 만남(cpppj의 같은 순환 검사도 해당) | 재부착한 명령은 그 패널에서 전달을 끝냄 |
| 상대 창의 전투 옵션이 모두 기본 0 | 메타 연결에 67h 보관 옵션 수신기가 없음 | 메타 연결표에 `installClientMetaBattleOptionsReceiver` 등록(cpppj `InstallClientMetaPacketReceivers`) |

## 두 창 관측 (`smoke-meta-two.mjs`, 종료 코드 0·오류 0·외부 요청 0)

- 방장이 Map Size를 바꾸고 금지 유닛(Bombardment)을 추가하면 두 창의 전투 옵션 87바이트가 같다.
- 상대가 참가하면 서버가 보관 옵션을 보내 같은 값이 보인다.
- 참가자 이름 왼쪽 클릭은 중심 이동, 오른쪽 클릭은 참가자 메뉴(2개 항목)를 연다.

## 검사

- Electron 관련 집중 시험 290/290(태그 대응 기대와 설정 명령 반환 기대 갱신), `lint`·`build`·`port-map`·`boundaries` 통과.
- cpppj 결함은 `LEFT_JOBS.md` 1.1절에 기록했고 cpppj는 수정하지 않았다.
