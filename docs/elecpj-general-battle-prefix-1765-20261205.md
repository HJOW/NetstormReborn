# E1765 — 일반 LAN Fort의 State7 앞단

EL-9e1c1을 실제 LAN Fort 앞단(c1a)과 Native 메타 수신 중 Source 인계(c1b)로 나눴다. 이 단위는 c1a를 구현한다. 실제 일반 Session 설치/로그인과 State7~10 공통 확정은 e1c2~c3, 메타의 수신 중 Runtime 정리/인계는 c1b에 남는다. 메인 대기실 Start의 Poll 소비까지 연결한 것으로 세지 않는다.

## 원문과 구현

기준은 `cpppj/src/client/UberLan.inc::LoadGeneralBattleWorldBody`의 캡처/정리 앞단, 마지막 커밋 `7d38e666fdb7e571bab8a2f881bf8739d7cd6c90`이다. `RawLocalMissionState`의 기존 실제 캡처/복원 몸체를 재사용한다. CPP `MissionStartingPrefixTests.inc`의 +84 네 조합과 현재 요청/분모 판정도 참고했다. 이 단위에서 새 CPP 관측 파일을 생성하거나 게임 실행 파일을 구동하지 않았다.

`prepareGeneralBattleStartPrefix`는 같은 현재7·기본 분모·Zone/시각/출처·배경 첫BYTE를 캡처한 뒤 전체 정리→CD 정책→현재 명령 창→복원→battle 모드/음악→World 잔류 검사→이전 내부 전송→Fort 파일 장치→Native 현재 이름 순서를 보존한다. 정리/명령 효과가 바꾼 현재 +84를 복원 위치에서 다시 읽는다. 네트워크 그릇은 CPP 지역 값 사본처럼 먼저 복사하므로 외부 그릇의 editor 교체와 인계할 실제 장치를 혼동하지 않는다.

인계하지 않은 이전 내부 장치는 자기 연결/리스너만 닫는다. 동일 Source로 인계한 장치는 닫지 않고 Editor의 보유 필드만 비운다. Zone 할당·현재/다음 State의 공통 확정·consumed/로그인 성공은 이 앞단에서 변경하지 않는다. Native 값 경계는 캡처 시점의 Zone 유무/token과 정리 뒤 현재 NUL 이름을 선택한다. 실제 Meta callback 수명은 별도 c1b의 대상이다.

`NetstormEditorState.prepareLanBattlePrefix`와 Electron 전용 `battle.prepareLanPrefix` 확장은 현재 설치된 일반 Fort/비편집·비메타 요청만 받는다. 캡처 뒤 실제 World/Node callback 대여를 검사한 후 자기 UI/checkpoint를 닫고 같은 Native 전체 Fort 저장 장치와 공통 World/HUD 정리 부모를 실행한다. 기존 Session snapshot의 다른 저장 의미로 대체하지 않는다. 이전 World가 실제 반납됐으면 Active 보유값도 비운다.

CD 드라이브 확인은 기존 Electron 대응표의 제외 정책(`CdPresence`/`CdDirectory`)을 유지한다. CD 기능 미제공 값0을 기록하며 성공1을 합성하지 않는다. 실제 공유 게임 자산은 기존 배포판의 느슨한 파일/아카이브 경로에서 읽는다. CPP의 LoadingMission/pageName 표시는 공유 앱의 dirty/후속 Session 진행 창으로 대응하며 새로운 앱 자산 로딩 상태를 만들지 않는다.

## 검증

집중7개 검사는 실제 Client 저장소/전체 정리/내부9를 사용한다. 캡처/복원 네 조합, 현재7/중복/미션 관문, Source 값 사본과 실제 내부 장치 인계/반납, Native token/이름·명령 효과, 정리/CD/명령/음악/World/파일/이름 단계의 부분 실패를 확인한다. UI/파일 선택은 명시한 외부 효과로 관측하며 실제 없는 Meta/World 성공을 만들지 않는다.

실제 앱 검사는 Connect0/State6·사용자 이름 입력으로 일반 Fort를 설치하고 현재7 입력에서 같은 제품 확장을 호출한다. 실제 Native snapshot이 이전 World가 살아 있을 때 호출되는지 확인하고 보호 writer의 저장 파일을 실제 TYPE/동일 Fort 파서로 다시 읽었다. 이어 Player 재할당·Runtime 대여 반납·World 제거·내부9/리스너 종료·battle 모드·phase 미확정과 요청 미소비를 확인했다. 이는 창 없는 앱/제품 장치 검사이며 실제 게임 창/대기실 Start 뒤 전투 완성을 뜻하지 않는다.

첫 실제 앱 검사의 마지막 확인이 목록 조회 장부를 저장 장부로 오인해 실패했다. 같은 실제 Native 저장 호출/파일로 교정했다. 저장 이미지 파서의 TYPE 인자를 빠뜨린 검사와 잘못된 import도 실제 TYPE 공장으로 교정했다. 제품 성공값/fixture는 바꾸지 않았다.

Node26 집중7/7(5.2713888초)·Node22 집중7/7(6.6564433초), 대기실/일반 Connect·Native 전체 저장/준비·대응표/경계/웹 분리 관련31/31(30.2687592초), lint를 통과했다. 제품 빌드(렌더러54.541초/호스트12.990초)·대응표/경계도 통과했다. Electron 번들은6,773,543BYTE다.

정기 Electron 전체1,141/1,141(500.8407239초), 실패/취소/미실행/todo0을 확인했다. 다음 Electron 전체와 웹 Node26/22 전체는 모두 E1768이다. Git 제외 로그는 `elecpj/out/e1765-{focused,node22,related,lint,build,full}.log`다.

원본/CD·기존 fixture·공유 웹 소스/번들은 수정하지 않았다. 대응표 집계는211행 port102/adapt25/partial5/todo66/skip12/-1을 유지한다. 다음은 E1766 e1c2a 일반 World/owner 준비이며 e1c2를 World 준비·State7 후반·Native Fort 로그인·완료/제품 caller 네 공개 경계로 나눴다.
