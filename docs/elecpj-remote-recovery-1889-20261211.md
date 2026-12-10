# E1889 — main/preload와 출하 복구 Client 연결

2026-12-11, HJOW-Athlon. 선행 `47312660a`(E1888). `EL-9e3c1e2` 구현·집중/연관 검사·정기 전체를 완료했다. 실제 게임 창은 실행하지 않았고 원본/CD·기존 fixture는 그대로다.

## 구현

`main/main.js`가 Node 대상 `recovery-host.cjs`의 실제 복구 서비스를 만들고 `netstorm:lan-recovery` 동기 IPC를 최상위 앱 문서에만 제공한다. preload는 고정 통로의 `lanRecovery.request`만 공개한다. Node/fs/IPC 객체나 경로를 요청에 넘기지 않는다. 패키징 필수 파일 목록에도 새 호스트 번들을 추가했다.

`RemoteLanRecovery`는 숫자 Client/Session/writer ID와 값 사본으로 기존 제품 복구 계약을 대여한다. renderer의 실제 `makeSavedStateFileWriteHooks`가 원문 FileName 고리·Native FILE·관찰을 그대로 사용하고, guard/완료 게시만 메인 서비스에 넘긴다. 시작/재접속 읽기는 메인이 검증한 Native 이미지를 현재 Client의 `makeClientSavedStateReader.readImage`로 반영하며 Legacy는 기존 Native reader로 읽는다. 별도 성공 World·Player·State를 합성하지 않는다.

제품 네트워크 플랫폼은 기존 명시 Node 공장이 있으면 그대로 사용하고, 출하 preload의 복구 API가 있으면 renderer 대리를 만든다. 두 장치가 없는 독립 검사에서는 기존 Legacy 경로다. 실제 복구 장치의 Session 생성/훅 결선 실패는 직접 파일 쓰기로 우회하지 않는다. 부재 lease의 기존 대체 경로만 유지한다.

창/앱 최종 반납은 메인 복구 서비스와 Native FILE을 모두 반납한다. Reset All 성공 뒤 메인 복구 Client를 닫고 새 복구 요청을 차단하며 같은 세대의 dispose만 반복 허용한다. 자기/외부 잠금·모든 직접 FILE 요청의 초기화 경계와 실제 빌드 창 검증은 e3에서 닫는다. MOD 캡처·refresh·신뢰 장치의 출하 연결은 f다.

## 검증 진행

- 제품 실제 World·저장/삭제·서비스·구조 집중22/22, 15,737.5263ms.
- 실제 sandbox preload와 renderer 대리·메인 서비스의 값 교환 및 기존 LAN/Root preload 연관8/8, 332.4443ms.
- 제품 집중은 실제 메뉴 Start/ACK/Ready 뒤 Ordinary 기록 생성, 검증 이미지의 Native restoreOwner 반영, Native/기록 삭제를 확인했다. IPC Session 거절에서는 World 설치와 Legacy 직접 쓰기를 거부했다.
- preload 검사는 Node/임의 통로 비노출·임의 경로/연산 거절·변조 Native의 reader 반영 없음·실패 한 번 소비·초기화 뒤 새 게시 거절·반복 dispose를 확인했다.
- Electron 제품/호스트 빌드 통과(전체 lint 선행), renderer7,029,000바이트. 웹 소스/번들은 바꾸지 않았다.
- 정기 Electron 전체 첫 실행은 기존 전투 주기/서버 장애 저장3건 실패 뒤 중단했다(정기 통과로 합산하지 않음). 독립 재현2파일에서 실제 오류 `netstorm:lan-recovery != netstorm:editor-files`를 확인했다. 편집 파일 전용 시험 도우미가 새 공용 preload 복구 API를 노출했지만 그 채널을 설치하지 않은 시험 구성 결함이었다. 도우미의 미설치 복구 기능을 명시적으로 제외했으며, 출하 IPC 집중 시험은 실제 서비스를 계속 사용한다.
- 교정 뒤 기존 실패 경로·제품 저장/삭제·편집 IPC·복구 preload 연관23/23(31,046.3854ms)·Electron lint·대응표/경계 통과. 정기 전체 재실행은 3,134/3,134 통과(549,161.9399ms), 실패·취소·건너뜀·todo0이다.

로그는 `extracted/elecpj-remote-*-1889.log`다(Git 제외). 전체 회귀 중에는 제품/번들 변경이나 실제 창 실행을 하지 않는다. 이 단위를 문서·로컬 커밋으로 마감한다. 다음 Electron 정기 전체는 E1892, 웹 Node26 E1890·Node22 E1891을 유지한다. 다음 구현은 e3 초기화·빌드 실물 검증이다.
