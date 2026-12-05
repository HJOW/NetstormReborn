# E1756 — 일반 Fort 선택·State 6와 현재 이름/서버 입력

EL-9c3c3b~c의 실제 옵션 선택을 같은 Client의 목록·입력 큐·Fort 설치와 연결했다. 일반 목록의 기존 Fort/신규 Fort와 기본 Unnamed의 선행 이름 요청을 같은 프레임 흐름으로 검증한다. Connect 이후 LAN 선택/로비·메타 장면과 복구는 EL-9c3c4/c4/9d~e에 남긴다.

## CPP 호출 관계와 제품 연결

CPP UberEditor.inc의 OpenMultiplayerOptions는 ChooseFort에서 선택 모드0·FortSpec을 기록하고 LoadMultiplayer를 연다. ReadFort는 pending/next6만 예약한다. NativeBattleReturnState의 결과/출처·저장 삭제·음악·배경·LeaveBattle·Native prefix를 실행한 뒤 기존 일반 Fort checkpoint/UI와 공통 State 확정을 이어 사용한다. 옵션 공장은 같은 설치 후반에서 열린다. 다음 Poll 전에는 World를 교체하지 않는다.

목록 IPC는 기존 Edit2를 기본값으로 유지하고 명시한0/2만 허용한다. 모드 전환 시 캐시를 무효화하며 현재 Subscriber의 실제64BYTE 이름/현재 Fort를 사용한다. LOADLOADFORT의 인라인 목록 복귀가 기존0/2를 유지하게 했고 신규 이름과 일반 목록은 같은 원문80칸 문자열 고리/40칸 입력 큐를 공유한다. 별도 고리의 토큰을 다른 owner에서 읽던 중간 구현 오류는 신규 Fort 통합 검사로 발견해 수정했다.

State6의 일반 Fort 초기 섬 채우기가 MayPlace를 요구하므로 실제 construction 준비 뒤 전체 gameplay placement를 그 위치에서 한 번 생성한다. 비공개 WeakMap의 같은 실제 파이프라인 정체성을 후반 UI가 확인해 재사용한다. 외부 객체는 허용하지 않으며 Session loaded/World/checkpoint 관문과 공통 확정 뒤 최종 공개는 그대로 유지한다. 공유 웹 변경은 명시한 선택 장치가 있을 때만 호출하는 준비 hook 한 곳이다.

기본 Unnamed는 원문처럼 B9 이름 요청을 큐에 넣는다. 실제 HTML 입력 공장은 공통 Gump/TextEntry·장식·두 돌 버튼·클립보드/문자 경계를 사용한다. 원문200×100·41BYTE 단일행·80BYTE 후속 섹션·Enter Text/Enter Number 안내와 확인기의 NUL/LF·서식/Tell 순서를 유지했다. 옵션의 현재64BYTE 이름은 UI 경계에서 같은 표시 codec으로 해독해 번역된 Unnamed와 비교하며 원시 이름을 변경하지 않는다. 현재 이름은 실제 같은 Session의 ChangeFortSubscriber writer/Config/제목/Notify/파일 저장으로 변경한다. 서버 주소는 현재 lanServerAddress 설정을 바꾸고 같은 기존 옵션 토큰을 갱신한다. TCP/IP 행은 고정이며 주소 입력 자체는 외부 연결을 열지 않는다. LAN 선택에서 열린 주소 입력의 복귀 caller는 후속 LAN 선택 단위에서 연결한다.

선택된 설정 실패는 입력 모달/문자열과 앞선 부분 효과를 남겨 재시도할 수 있다. 취소는 원문 Blank Tell을 사용한다. World 교체·최종 Client 반납 때 보류 입력을 먼저 닫고 원래 문자 분배를 복원한다. 별도 World·Player·가짜 loaded/known 또는 접속 성공 비트는 만들지 않았다.

## 검증

기존 원본 PE 동결 html-input-dialog-x86.tsv의 생성20행 전체 필드·float 비트·후속 섹션·경계 호출 순서를 비교했다. 기존 웹 확인89행은 그대로 재사용한다. 실제 앱과 보호 작업본/IPC의 검사는 신규/기존 일반 Fort 설치, 초기 실제 MayPlace 한 번과 loaded=false, 공통 확정 뒤 loaded=true, 현재 옵션 serial·목록0/Edit2 분리, 기본 이름의 실제 DOM 키 입력, Subscriber 파일, 주소 확정·취소·설정 실패 후 같은 모달 재시도, 다음 Poll 전 World 보존과 신규 이름 흐름/종료를 포함한다. 원본 source 파일은 바뀌지 않는다.

집중16/16(10.903969초), Node22 집중16/16(13.1013971초), 기존 편집/이름/시나리오·Native 준비 관련61/61(190.2520345초)와 양쪽 lint를 통과했다. Electron 최종 빌드는42.050/10.989초이며 번들은6,398,011BYTE다. 공유 웹 빌드64.773초·5,922,233BYTE와 웹/EL 분리2/2(1.9558726초)도 통과했다. 고정 시각 Chromium4/4(1.9분)도 통과했다. 4:3·16:9·16:10의 기준 화면 차이0픽셀과90/130프레임 덤프의 허용 밖 차이0을 유지했다. 정기 Electron 전체1,007/1,007(382.7580551초)을 통과했다. 실패·취소·미실행·todo0이며 다음 Electron 전체는 E1759다. 웹 Node26 v26.13.0 전체7,171/7,171(570.0834898초)도 통과했다. 번들 재빌드 신선도·웹/EL 분리까지 포함하며 실패·취소·미실행·todo0이다. 다음 웹 Node26/22 전체는 E1760이다.


## 재현과 남은 범위

집중 검사는 저장소 루트에서 다음과 같이 실행한다. 실제 게임 창은 열지 않는다.

```powershell
node --test elecpj/tests/netstorm-multiplayer-fort.test.mjs elecpj/tests/html-input-dialog.test.mjs elecpj/tests/editor-catalog-ipc.test.mjs
npm --prefix elecpj run lint
npm --prefix elecpj run build
npm --prefix webpj run lint
npm --prefix webpj run build
```

고정 시각 검사는 webpj에서 `NETSTORM_E2E_SILENT_SINK=1`의 표준 무출력 AudioContext를 선택하고 `node node_modules/@playwright/test/cli.js test e2e/fixed-time.spec.js --project=chromium --workers=1`로 실행했다. 실제 음향 엔진/시간·난수는 유지하며 청취 검증으로 세지 않는다. 전체는 각각 프로젝트 폴더에서 Node26의 `--test 'tests/*.test.mjs'`를 순차 실행한다. 집중 Node22는 실제 v22.23.3 실행 파일을 사용한다.

대응표는 UberEditor.inc의 현재 소비자/근거를 추가했으며211행 port99/adapt25/partial4/todo70/skip12/-1과 공유 경계57파일/직접 throw29곳·15파일은 유지한다. 현재 Fort 설치와 이름/주소 입력의 검증이며 개발/배포 두 창의 메뉴 Connect·LAN 선택/검색·로비·메타/전투·복구를 완료한 것으로 세지 않는다. GUI 게임 실행과 공격/포획/희생/승리 검사는 수행하지 않았다. 원본/CD·CPP 제품·기존 원본 fixture와 다른 채팅의 DN 변경은 보존했다.

로그는 Git 제외 `elecpj/out/e1756-{focused-final,node22,related,lint-final,web-lint,build-final,electron-full}.log`와 `webpj/extracted/e1756-{build,separation,fixed-time,full-node26}.log`다. 다음은 EL-9c3c4의 제품 메뉴/Connect·Cancel·검증/실패 안내와 FortDescend/전체 snapshot의 실제 호출자 연결이다.
