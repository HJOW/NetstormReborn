# E1730 비동기 큰 부모의 공통 상태 확정

`RawLocalMissionState`에 `runAsync(assertCurrent)`·`pollAsync(assertCurrent)`를 추가했다. 기존 동기 Run과 새 실행은 하나의 generator에서 원문 접두·선택 몸체·즉시 반복·다섯144BYTE 확정을 공유한다. 큰 부모의 Promise를 완료로 간주하지 않고 실제 완료 뒤 확정하며, 원문 `ReturnWithoutCommit`은 old/phase를 갱신하지 않는다. 동기 부모는 같은 호출 안에서 끝난다. 기존 동기 API에 잘못 연결한 Promise도 조기 확정 대신 명시 오류로 남긴다.

현재 owner 검사는 필수 동기 함수다. 최초 물리 조회 전과 각 실제 기다림 뒤에 검사하고, 기다림 동안 다섯 블록 정체성과 정상 확정할 현재 명령을 보존한다. Client 반납·외부 명령/블록 교체·Promise 거절 뒤에는 공통 확정을 하지 않으며 guard는 반납해 재시도할 수 있다. 대기 중 Poll/Run 재진입은 블록 복사 전에 거부하고 수신 큐는 전체 Run이 끝날 때까지 분배하지 않는다. 비동기 부모 자체의 OS 완료 뒤 쓰기 보호도 필요하다. 작은 상태의 하위 장치는 기존 동기 계약을 유지한다.

## 근거와 검증

- CPP `RawLocalMissionState.cpp::PollBody/RunBody`의 복사·로그·선택·early return·old/phase·즉시 반복 순서를 대조했다. 기존 원본 `local-mission-state-x86.tsv`33행의720BYTE·전역·double 타이머·Core·효과 순서를 동기와 새 진입점 양쪽에서 모두 재생했다.
- 웹 관련 **66/66**(`webpj/extracted/e1730-related.log`), Electron 관련 **59/59**(`elecpj/out/e1730-related.log`) 통과. 완료 전·두 즉시 부모 대기·early return·Client/명령/블록 교체·예외/거절·잘못된 owner 검사·재진입/재시도를 검사했다.
- 실제 내장 Root worker/UDP·같은 Client CRT/현재 State·제품 메타 부모를 연결해 공통 Poll의34→즉시35→실제66h 발견36→TCP11/다음26을 확인했다. phase35/old34와 phase36/old35, UDP 반납·원래 Player/Core/server 보존을 검사했다. 처음 대기 도우미가 `Promise<void>`를 참인 완료값으로 기다려 시간 초과했으며, Run 생성 확인과 실제 Promise 완료 대기를 나누어 교정했다. 실제 서버/수송 성공값은 주입하지 않았다.
- 양쪽 lint·운영 빌드와 대응표/경계 검사, 번들 신선도·분리 **3/3**, Chromium 고정 시각 **4/4** 통과. 4:3·16:9·16:10의90프레임 화면0픽셀·90/130프레임 덤프 허용 밖 차이0을 유지했다. 웹 번들은 **5,919,440BYTE**다. 원본/CD·기존 fixture는 변경하지 않았다.

실제 앱의 프레임 재개/메타 Pump와 메뉴 호출자는 아직 연결 전이다. EL-9c3a3 전체와 검색34/35의 실제 두 창 재송신/만료를 완료로 판정하지 않는다. 다음 정기 Electron 전체와 웹 Node26은 E1732, 웹 Node26→Node22는 E1736이다. 이번 집중 검사/오라클을 정기 전체 회차로 가산하지 않는다.

## 함께 확인한 CPP 변경

대응표 검사에서 CP1447(`798369eb4`) 뒤 웹 판정 필요3행을 재확인했다: `ClientCampaignTransport`의 strict compact Root observer, `RawCampaignLifetimeBindings`의 메타108/109/161·VT50c9f0 공통 삭제, `RawCampaignSession`의 미연결 삭제 효과 진단 문맥이다. 이 변경은 E1730의 Raw 상태 공통 루프와 별개이며, 기존 ‘판정 필요0’ 현재 요약을3으로 바로잡았다. 다음 단위에서 웹 경로와 Electron의 기존 구현/후속 단계로 나누어 판정한다. EL-CP1447-META의 실제 메타 접속 종료 검증은 계속 미완료다.
