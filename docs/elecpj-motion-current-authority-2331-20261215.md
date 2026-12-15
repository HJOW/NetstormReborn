# E2331 — 사제 이동·경로 정리 현재 권한 반영

EL-9-02의 halt/priest/cleanup 권한 판정을 마쳤다. C++ 선행 [CP1470](exe/cpp-motion-current-authority-1470-20261215.md), 커밋 bca1adb10의 세 State와 Session 결선을 공유 JS에 반영했다. 독립 입력은 기존 bool을 유지하고 실제 Session은 같은 장기 Client 권한 getter를 빌린다. 각 기존 권한 조건 위치마다 getter를 호출하므로 선행 지역/Graph/의식 효과 뒤 현재값도 반영된다. Gameplay 나머지 전역/모드·같은 새 실제 수집은 아직이며 EL-9-02 전체를 완료 처리하지 않는다.

수정 전 Node26 집중은28개 중4개 실패였다. 사제 정지와 경로 정리는 기존 원본 관측의 전체 객체/효과를 그대로 두고 현재 권한을 반대 사본보다 우선시키는 입력으로 확장했다. 사제 도착은 기존 값형/현재 getter6조합과 지역 효과 뒤 권한 반납, 실제 Session은 네 상태의0/1/0/1을 검사한다. 수정 후 Node26/22 집중각28/28·관련각48/48이 통과했다. C++는 같은 원본 두 판본 입력의 집중5/5·기존 Carrier5/5·실제 Session 네 배열0/1/0/1·송신6/6과 제품/R 빌드가 통과했다. 초기 통합 fixture의 Form 생성자 메타데이터 누락과 보완 과정은 CP 문서에 별도로 기록했다.

E2303의 실제 입력을 수정된 JS 세 Client로 remote6440까지20,384작업 재생했다. Node26 집중1/1, 전체248,767.5173ms(해당 검사242,717.1559ms), 시작/안정화 Session6개·기존 관측 전역 차이0, 호스트 최초 수입 할당1회와 세 Client 소유자2 SP1300을 확인했다. fixture·패킷·시각·난수·기대 결과를 변경하지 않았다. 이 결과를 CP1470의 새 실제 게임 수집으로 세지 않는다.

웹·Electron lint/build가 통과했고 웹 번들6,145,235바이트를 같은 커밋에 보존한다. 경계56파일·직접 throw28곳/15파일은 유지했고 상태 모듈의 정규화 해시1개만 바뀌었다. 대응표·경계·번들 신선도·웹 분리 최종 검사18/18도 통과했다.

웹 대응표의 RawCampaignSession·RawPriestHalt·RawPriestArrival·RawPathCleanup4행은 각 기존 base→CP1470의 cpp+h 전체 diff가 이번 getter/결선뿐임을 확인해 base를 bca1adb10b674a7e67123ff64f9fe3e14b5f2e08로 올렸다(웹②·EL②). Electron은 독립 제외 행이 없는 공유 원천을 복제하지 않고 실제 공장 담당 행 note에서 이 네 공유 행을 추적한다. 실제 메타 partial 상태는 유지한다.

기록은 extracted/e2331-authority-before26.log·authority-after26.log·authority-after22.log·related26.log·related22.log·e2303-replay26.log·web-build.log·elec-build.log(모두 e2331- 접두사)다. Source 고정 전체 회귀는 직전 Electron E2329/웹 Node26 E2330/Node22 E2327이며 이번 집중 결과와 구별한다. CPP 선행 커밋과 공유 반영 마감은 같은 WB E2331 작업의 단계이며 WB 회귀 주기에서는1회로 센다.

다음은 Player/커서/선택/finder/world/에너지·카메라/진단과 EL-9-03~05의 관측 준비다. halt.battle·PriestArrival.loading/suppressNeutralReturn 등 나머지 현재 모드도 별도로 판정한다. 필요한 관측을 갖춘 뒤 새 C++ 세 창 수집 한 번과 같은 입력 JS 대조로 묶는다. 실제 게임 창은 이번 단위에서 실행하지 않았다.
