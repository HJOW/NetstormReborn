# E1777 일반 Login 완료 콜백

`EL-9e1c2d1`의 실제 일반 Front 타이머 콜백을 기존 일반 완료 본문에 연결했다. CPP `Login::InitializeGeneral`과 같은 Core writer·Template 변경·현재 metadata/Player 송신 요청·스펠/동맹 입력을 사용한다. 실제 제품 State7의 World 설치와 로그인 완료 뒤 HUD·입력 공개는 c2d2에 남는다. 이번 단위로 대기실 Start나 전투 시작을 완료 처리하지 않는다.

## 원천과 경계

CPP는 CP1448 `36f16c42a` 이후의 현재 `RawCampaignSession.cpp`·`RawCampaignSessionLogin.inc`·`RawOrdinaryBattleStart.cpp`를 사용했다. 관측 TU에 실제 Session 구현을 포함하고 `RawCampaignSession.h`의 접근 지정자만 임시 헤더에서 공개했다. inline/함수 본문과 제품 CPP 파일은 바꾸지 않았다. 현재 라이브러리·헤더·모든 Session inc·관측/독립 입력·실행물/디코더·원본 Fort/tarc SHA는 부속 JSON에 보존했다.

실행 호스트는 HJOW-Athlon이다. 실제 게임 Run·프레임·창·OS 소켓·음향을 실행하지 않았고 원본 파일도 변경하지 않았다. 같은 실제 `LocalMissionTransport`의 내부 listener만 열고 접속/수신은 하지 않았다. metadata가 요청한 실제2bh 바이트를 관측한 뒤 같은 실제 backend의 반환을 사용한다. 송신 요청 일치를 TCP 전달·수신 완료로 해석하지 않는다.

## 연결한 동작

- 공유 `RawCampaignSessionLoginFront.generalStartDevices()`가 완료 콜백 확장점을 제공한다. 웹 기본 콜백은 기존의 같은 미지원 오류를 유지한다. 일반 미션 경로를 일반 전투로 바꾸지 않는다.
- `GeneralBattleSessionLoginFront`는 같은 Session의 실제 타이머에 `initializeGeneralBattle`을 등록한다. status/동맹 장치는 CPP 값형 서비스와 같이 생성 때 보유하며, 현재 metadata는 각 송신 위치에서 다시 조회한다. Front/Session 반납 뒤의 타이머 콜백은 낡은 Core/Template에 접근하기 전에 거부한다.
- Core는 같은 `ClientCoreDataGlobals.read`로 매번 조회한다. 현재 metamap의 진단 뒤 포인터 재조회, WORD 증가/32700 상한, 실제 CoreData writer·Template changed·상태 통지를 기존 순서로 실행한다.
- 서버의 누락 참가자는 같은 Player 표에서 지우고 현재 flags의 하위 BYTE 0x01을 매 대상마다 읽어 실제 metadata 송신을 요청한다. 앞선 송신/진단 콜백이 바꾼 다음 Player·시계·모드도 그대로 읽는다.
- `00595090`의 스펠 수는 기존 `savedGeyserCount`와 같은 장기 DWORD다. 별도 임시 값을 새 전역으로 만들지 않는다. 동맹은 같은 현재 Player/옵션에서 일반 입력 요청으로만 보낸다.

World 설치/성공 상태·로그인 Ready·접속 성공 플래그를 구현에서 임의로 쓰지 않는다. 검사는 CPP에 공급한 명시 Player/시계 입력을 같은 실제 Session의 타이머 콜백에서 소비한다.

## 전체 관측

fixture는 `general-battle-completion-cpp-20261206.jsonl.gz`다. **24사례/26호출**, 압축 전 **3,822,143BYTE**, 압축 **397,038BYTE**다.

- 원문 SHA256: `28dc941cd1bf24d6f0a96cfb28e7b20cf5c4b3afca77c0d8cefd8183cdb59a75`
- 압축 SHA256: `c7fe6444eaaada136d758a2ec0bcf65146b0ca93b69541e152344d7ae1ef1d17`

720BYTE State·1620BYTE Player·현재/기록/캐시 Core와 포인터 별칭, 두 Template의 모든35섹션/전체 헤더·현재 stream/manager, 배지·SP·난수/seed·장부와 할당된 Pool 슬롯, 스펠 수/기한/현재 double 시각·metadata 요청/콜백 순서를 전후 전체 값으로 비교한다. 압축은 가역 보관이며 관측 필드를 줄이지 않는다.

사례는 client/server, 스펠·관전자·비전투 모드, Core 상한/65535, manager 부재/슬롯9, Core 쓰기 전후·status·packet·동맹·log·진단 예외, 진단 뒤 Core 포인터/모드 변경, status 뒤 owner/서버 변경, 송신 뒤 다음 접속/예측 기록 변경, log 뒤 시계/모드 변경, 같은 owner의 재시도/반복이다. 오류는 구현별 문구와 구분해 범위/인수/논리/외부 hook 종류로 대조하며 CPP stderr 원문도 부속 JSON에 보존했다. manager 부재 사례6의 실제 CPP 진단은 의도된 부분 실패다.

초기 관측은 내부 전송을 열기 전이라 첫 metadata 요청 뒤 실제 backend가 중단했다. 실제 listener를 열도록 관측 입력을 교정한 뒤 모든 경로를 비교했다. 첫 probe 컴파일에서 문자열 hex 출력 오버로드 누락도 수정했다. 이 실패 자료는 `elecpj/out`에 남기고 최종 fixture를 덮어쓰지 않았다. 재사용 빌드에 남아 있던 불필요한 임시 Island 헤더를 반납하고 Session 헤더 하나로 다시 빌드했으며, 최종 원문/압축 관측은 이전 관측과 바이트 단위로 같았다.

## 검증

- Node26 최종 집중2/2,4.2012646초. 같은 실제 Front 타이머에 등록된 콜백과 반납 거부를 포함한다.
- Node22 최종 집중2/2,5.1213832초.
- Electron 관련121/121,10.2534337초: 일반 완료·Front/비동기 State7·World·Begin/일반 규칙·공유 경계.
- 웹 로그인42/42,13.183267초. 번들 일치1/1,64.7300946초.
- 양쪽 lint 통과. 웹 빌드73.724초, Electron 렌더러54.967초·host13.763초.
- 대응표/경계: Electron211행(port103/adapt25/partial5/todo65/skip12/-1) 원천 일치, 공유 경계57파일·직접 throw29곳/15파일 유지. 웹 대응표1,160행 오류0, 기존 제외4행/대응표 밖48파일 유지. 웹 번들5,926,176BYTE·Electron6,781,845BYTE다.

정기 Electron 전체 **1,398/1,398**,391.8952512초. 실패·취소·미실행·todo0이며 다음 정기는 E1780이다. 웹 정기는 E1776에서 Node26/22 각7173을 통과했으며 다음은 Node26 E1780·Node22 E1784다. 실제 창 검사를 전체 회귀와 겹쳐 실행하지 않았다. 새 표시/프레임 경로를 추가한 단위가 아니므로 최신 E1774 고정 시각4/4·세 화면비0픽셀 근거를 유지한다.

## 관측 원문의 체크아웃 보존

E1773~E1775의 SHA 고정 원문 일부는 CRLF로 수집됐지만 Git 줄바꿈 속성이 비어 있었다. LF로 바꾸면 기존 Source SHA가 달라지므로 기록된 줄바꿈을 그대로 고정했다. E1777의 고정 원문도 같은 규칙을 사용한다. 실제 `core.autocrlf=true`의 별도 index 체크아웃19파일(원문 LF1/CRLF17·raw TSV1)을 부속 JSON의 SHA256과 전부 대조했다. 원본 관측 데이터나 기존 fixture의 기록된 SHA는 변경하지 않았다. 첫 체크아웃 검사는 출력 부모 폴더 누락으로 시작 전에 중단됐고, 자기 out 폴더를 만든 뒤 정상 비교했다.

새 support의 불필요한 끝 빈 줄은 stage 검사에서 발견해 정리했다. 기존 새 관측/메타는 out으로 보존하고 같은 CPP 실행물에서 다시 수집했으며 관측 원문/압축 SHA는 위 값과 그대로다. 갱신한 Source SHA와19파일 체크아웃·Node26/22 집중을 다시 대조했다. 전체1,398 실행 뒤의 변경은 이 원문 형식·속성/메타데이터이며 게임/검사 본문의 동작은 같다.

## 다음 작업

c2d2에서 실제 일반 Session/State7 공장과 후속 HUD/입력 공개를 연결한다. 이 Front를 제품 경로가 실제로 생성해야 완료다. 이어서 c4b2의 Guide/Gump JoinTestBattle·ViewMeta 입력과 현재 Source, c3의 LAN 전송·MOD 전투·개발/배포 두 앱 Start를 확인한다. 이번 관측을 해당 제품 검증으로 합산하지 않는다.
