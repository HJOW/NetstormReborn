# E1888 — 출하 복구의 메인 서비스와 저장 관찰 경계

2026-12-11, HJOW-Athlon. 선행 `635b54c54`(E1887). 큰 `EL-9e3c1e`를 공개 API 경계로 나눠 첫 단위 `EL-9e3c1e1`을 완료했다. 아직 main/preload와 제품 렌더러에는 연결하지 않았다. 게임 창은 실행하지 않았으며 원본/CD·기존 fixture는 그대로다.

## 구현과 대조

`LanRecoverySession.writerSelection()`은 기존 Native writer가 쓰던 guard·observer와 독립 binding을 제공한다. 기존 `hooks()`도 같은 함수를 사용하므로 별도 IPC용 저장 판정을 만들지 않는다.

CPP `LanRecoveryStore.cpp:193~196`의 Observe는 현재 게시 권한과 자기 거래의 잠금 해제를 구별한다. JS는 Store 반납/새 세션 등록 뒤 이른 반환으로 자기 잠금을 남기는 결함이 있었다. 정확히 같은 binding/attempt의 완료는 게시 권한이 없어도 잠금을 해제하도록 고쳤다. 현재 세대의 성공 조건과 Native·digest 비교는 유지했다. 다른 writer의 완료로 자기 잠금이 풀리지는 않는다.

`src/host/lan-recovery-service.js`는 실제 `ClientLanRecovery`·`LanRecoverySession`·삭제 거래를 메인에서 소유하고 숫자 Client/Session/writer ID와 값 사본만 받는다. 출처·단일 인수·정확 필드·관찰 자료의 형식/976바이트 상한·ID 소유권을 검사한다. 경로·파일명·Node 객체는 요청으로 받지 않는다. guard는 호스트의 고정 Native 파일 경로만 쓰며 관찰 성공은 기존 코드가 실제 Native 이미지와 대조한다. 새 서비스는 생성만으로 I/O하지 않는다.

Client 반납은 각 lease 반납 → 실제 FILE 닫기 → 미완료 관찰의 실패 종료 → 복구 Client 반납 순서다. 실패 관찰은 pending을 완료로 승격하지 않으며 자기 잠금만 돌려준다. 잘못된 관찰 자료도 lease를 닫고 자기 거래를 실패로 끝낸다. 다른 프로세스의 잠금은 해제하지 않는다.

호스트 빌드는 `recovery-host.cjs`를 생성한다. 서비스는 Ordinary 읽기의 검증 이미지 사본과 kind/진단을 돌려주며, Prepared가 있으면 기존 codec으로 capsule을 직렬화한다. MOD 신뢰 검증기는 내부 생성 장치로만 주입할 수 있다. 실제 MOD 캡처/refresh와 출하 신뢰 장치 연결은 e2·f 후속에서 검증한다.

## 검증

| 검사 | 결과 |
| --- | --- |
| 실제 서비스·세션 집중 | 16/16, 546.5032ms |
| 저장소·reader·제품 저장/삭제·구조 연관 | 41/41, 13,672.704ms |
| 호스트 빌드(전체 Electron lint 선행) | 통과, recovery-host.cjs 생성 |
| Electron 대응표·공유 경계 | 통과,226행·56파일·직접 throw28곳/14파일 |

집중 검사는 ESM과 빌드된 CommonJS 서비스 양쪽에서 실제 Native 파일과 Ordinary 기록·동일 이미지 읽기·삭제를 확인한다. 출처 거부/추가 필드/다른 Session writer/오래된 Client를 거절하며, 미완료 Client 종료와 잘못된 관찰 완료 뒤 잠금 부재·Blocked 유지·새 세대 정상 저장을 확인한다. 별도 Store 반납/새 Session 등록 뒤 정상 전체 쓰기의 늦은 완료도 완료 게시 없이 잠금만 반납한다.

로그는 `extracted/elecpj-recovery-host-*-1888.log`다(Git 제외). 웹 소스와 웹 번들은 바꾸지 않았다. Electron 정기 전체는 다음 E1889 차례, 웹 Node26 E1890·Node22 E1891을 유지한다.

다음 `EL-9e3c1e2`는 제한 IPC를 main/preload에 등록하고 렌더러의 복구 Client·lease 대리와 실제 Native reader에 연결한다. `e3`는 Reset All 잠금과 지연 게시의 제품 검증, 빌드 렌더러/실제 창 검증을 맡는다. e 상위는 계속 미완료다.
