# E1778 일반 Session 전송 대여와 로그인 준비

`EL-9e1c2d2a`의 공개 Session 전송 대여·일반 모듈 준비·실제 Front 공장을 연결했다. 같은 World의 준비 Promise를 외부 State7 부모에 반환한다. 제품 대기실 Start가 이 World를 생성하고 후속 HUD·입력을 공개하는 c2d2b는 남는다. 이번 단위를 실제 LAN 전투 시작 완료로 합산하지 않는다.

## 원천과 범위

CPP 제품1448 `36f16c42a` 이후 현재 `RawCampaignSession::BindConnectionTransport`·`PrepareLocalConnectionForState`·`BeginLocalConnection`과 실제 `Login::BeginGeneral`을 호출했다. 관측 TU가 수정 없는 Session 구현을 포함하며 임시 `RawCampaignSession.h`는 접근 지정자만 공개한다. 제품 CPP 파일과 원본/CD는 수정하지 않았다. 실행 호스트는 HJOW-Athlon이다. 실제 전체 Client와 Session, 같은 Registry/등록표를 사용하는 내부 Composite를 구성했다. 게임 Run·프레임·GUI·OS 소켓·음향·원본 쓰기는 실행하지 않았다.

## 연결과 수명

- 공유 Session의 `bindConnectionTransport`는 실제 World 생성 뒤 Login/Load 전에 같은 Registry의 복합 전송을 대여하고 전체 runtime owner를 약하게 공개한다. 중복·준비 후 대여·잘못된 Registry/NULL owner를 거부한다. `sharedConnectionTransport`는 detach 뒤에도 같은 coordinator를 반환해 다음 부모가 인계할 수 있다.
- 일반 설치 확장의 `prepareLogin`은 CPP와 같이 건설·이동·파괴·운반 투하·기도·Builder·배치·커서를 순서대로 준비한 뒤 loaded를 쓴다. 미션의 전체 Load·Fort 읽기를 앞당기지 않는다. loaded는 이 준비의 완료이며 phase14·현재 Player 참여 검사를 통과한 접속 완료와 구별한다.
- 같은 요청을 보유한 기본 일반 공장이 실제 `GeneralBattleSessionLoginFront`를 만든다. 실제 Front/수신 등록 뒤 Carrier·Construction·FactoryResearch 명령을 먼저 등록하고 Begin을 실행한다. 공장/외부 장치 실패는 앞선 준비와 실제 부분 효과를 보존한다. 기존 웹 미션은 준비 훅 없이 기존 Load 경로를 유지한다.
- 실제 `CampaignGameWorld`가 Session 준비 Promise를 반환한다. 완료 전 connecting 관문과 Ready 검사는 계속 닫혀 있으며 반복 준비를 거부한다. 실제 전체 World를 runtime owner로 빌린 실행 pin도 확인했다.
- 새 전체 등록표 관측에서 Electron 내부 Composite의 type1 접속 통지 누락을 발견했다. CPP와 같은 기존 `registerConnectPacketReceiver`를 Electron 내부 backend에 연결했다. 이미 등록된 실제 수신기를 교체하지 않고 웹 전용 내부 역할의 기존 제외 경계는 유지한다.
- 실행 pin 동안 Session 반납이 거부돼도 GameWorld가 Session 참조/표시기를 지우던 결함을 고쳤다. World는 입력·선택·표시기를 반납하기 전에 실제 callback/runtime 실행을 검사한다. 거부 뒤 같은 Session/표시기를 유지하고 pin 반납 뒤 정상 정리한다. C++ shared owner가 실행 중 전체 World를 보유하는 수명에 대응한다.

## CPP 관측

`general-battle-session-prepare-cpp-20261206.jsonl.gz`는 **18사례/18호출**, 압축 전 **244,560BYTE**, 압축 **2,867BYTE**다.

- 원문 SHA256: `bdf04505dec527cf90758c78503bda9d21955dd9a58df895fbceccf17c325197`
- 압축 SHA256: `468bf7a53ff4978c8f7105809f83a88a5c40532c7043a29e3e0baee9bec3d805`

전후 State720BYTE·Player1620BYTE·동맹324BYTE·handle64BYTE·Template 헤더180BYTE·Core 현재/기록/캐시와 별칭·모드/난수/SP·Pool/대여, loaded/Login·실제 여섯 모듈의 존재·Ready·공유 전송/콜백·요청 소비·기한과 실제 지원 타입1~137의 전체 수신 등록 존재를 마스킹 없이 비교한다. 각 외부 장치의 순서/예외도 비교한다. 내부 모듈의 모든 비공개 배열이나 게임 프레임 실행을 관측한 것으로 해석하지 않는다.

사례는 대여만/대여+준비, detach·중복 대여, NULL transport/owner, 다른 Registry, 외부 대여 없는 준비, 준비 뒤 대여/반복 준비, renderer·UI·wall·clearChat64/128·progress·palette 예외와 준비 뒤 detach다. 오류는 인수/범위/논리/명시 hook 종류로 대조했다. 파일·Source·실제 접속 성공을 합성하지 않았다. 두 번 수집한 최종 원문/압축 SHA가 같으며 수집·재생 원문/실행물·라이브러리·임시 헤더·자산 SHA는 부속 JSON에 있다.

초기 관측 도구는 실제 공개 분배기의 타입 범위와 0번 금지를 혼동해 범위 오류로 수집 전에 중단됐다. 타입1~137로 교정했다. SP의 미사용 확보 BYTE에서 읽은 초기 값을 쓰던 초안도 별도 out에 보존하고 아홉 실제 SP를 명시한 최종 입력으로 다시 수집했다. 실제 World 검사의 편집용 기본 옵션 입력을 일반 client 입력으로 수정했으며, 뒤이은 반납 실패는 위 제품 수명 결함을 찾아 수정한 근거다. 실패 자료는 `elecpj/out`에 보존했다.

## 검증

- 최종 Session/실제 World·기존 편집 World/경계26/26,11.337868초. CPP18사례·관측 출처·실행 pin과 반납 보존을 포함한다.
- Electron 관련103/103,42.403886초: 내부/TCP 복합 전송·일반 World/Front·Begin/완료·경계.
- 웹 관련95/95,62.1093713초. World 수정 뒤 공유 로그인/전역/State 정리63/63,14.3559278초와 실제 CampaignGameWorld/Session 적재130/130,158.5040205초.
- 번들 일치1/1,64.8516647초. 양쪽 최종 lint 통과.
- 최종 웹 빌드58.735초, Electron 렌더러46.919초·host13.695초. 웹5,928,089BYTE·Electron6,783,819BYTE.
- Electron 대응표211행(port103/adapt25/partial5/todo65/skip12/-1) 원천 일치, 웹1,160행 오류0/partial·todo0. 기존 제외4행·대응표 밖48파일 유지. 공유 경계57파일·직접 throw29곳/15파일 유지.
- SHA 고정 수집/재생 출처5파일은 `core.autocrlf=true`의 별도 Git index 체크아웃에서도 전부 같은 SHA다. 새 관측 원문의 LF를 정확한 파일별 속성으로 고정했다.

최종 위 검사는 실패·취소·미실행·todo0이다. 이 단위는 집중/연관 검사 차수이며 정기 전체는 Electron E1777 1,398/1,398·웹 E1776 Node26/22 각7,173을 유지한다. 다음 정기는 Electron/웹 Node26 E1780·웹 Node22 E1784다. 새 게임 프레임/장면을 제품에 공개하지 않았으므로 최신 실제 고정 시각 E1774 4/4·세 화면비0픽셀 근거를 유지한다. 실제 창 검사를 실행하지 않았다.

## 다음 작업

c2d2b에서 실제 제품 State7 부모가 같은 요청·GameWorld·전송을 구성하도록 연결하고 완료 뒤 HUD/입력을 공개한다. 이후 c4b2 Guide/Gump JoinTestBattle·ViewMeta 입력/Source, c3 LAN 전송·MOD 전투와 개발/배포 두 앱 Start를 이어간다. 기존 사용자 공격·포획·희생·승리 검증 제한을 유지한다.
