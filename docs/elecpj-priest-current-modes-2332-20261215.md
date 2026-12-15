# E2332 — 사제 이동의 현재 모드·두 운반체 TYPE

EL-9-02 조사에서 사제 정지는 전투 사본 true, 도착은 로딩/중립 억제의 초기 false, 정지 finder는 두 TYPE의 초기156/187만 읽는 결선 누락을 확인했다. C++ 선행 [CP1471](exe/cpp-priest-current-modes-1471-20261215.md), c13ecf66b와 같은 현재 getter를 공유 JS에 반영했다. Session은 현재 World 전투 모드·직렬화 로딩 DWORD·Client 미션 억제와 GameAux의 두 TYPE를 빌린다. 독립 원본 입력의 값형 필드는 유지한다.

수정 전 JS9개 중2개가 실패했다. 정지의 원본432행을 값형/현재 owner 두 방식으로 전체 raw·사건·반환을 그대로 대조했고, 현재 전투와 두 TYPE를 반대 사본보다 우선시켰다. 도착은 두 모드×HP3가지×차단 유무를 기존 값형 장면과 대조하고, 지역 조회 뒤 모드가 바뀌면 다음 중립 관문이 재조회하는지 검사했다. Session은 생성 후 네 번 전투·로딩·억제·전체 DWORD TYPE를 바꾼다. 수정 후 Node26/22 집중각26/26·관련각35/35가 통과했다.

C++ 집중5/5·Carrier5/5·실제 Session 모드4행·기존 권한4배열·송신6사례도 통과했다. 큰 비영 로딩0x80000000과 TYPE0x80000000~0xffffffff를 잘라 읽지 않는다. 제품/R Release 빌드 성공, 원문·원본과 기존 fixture는 바꾸지 않았다. 실제 게임 창은 실행하지 않았으며 Client 프로브는 NETSTORM_USER_DATA를 새 extracted 하위로 격리했다.

E2303 실제 입력을 같은 세 JS Client로 remote6440까지20,384작업 재생했다. 전체 Session6개·기존 관측 전역 차이0·수입 할당1회·SP1300을 유지했고 Node26 집중1/1, 검사255,102.8406ms·전체260,990.02ms로 통과했다. 새 C++ 수집이나 미관측 하위 owner의 일치로 확대하지 않는다.

웹/Electron lint와 양쪽 build가 성공했다. 웹 lint 첫 실행의 불필요한 Boolean 변환1곳은 표현식만 정리해 다시 통과했다. 웹 번들6,146,334바이트를 같은 커밋에 넣고 경계56파일·throw28곳/15파일과 변경된 상태 모듈 해시를 갱신했다. 최종 대응표·번들 신선도·웹 분리·경계 관문18/18이 통과했다(34,540.595ms·실패/취소/skip/todo0).

웹 대응표의 RawCampaignSession/RawPriestHalt/RawPriestArrival3행은 CP1470→1471 cpp+h diff가 이번 현재값 조회/결선뿐임을 확인해 base를 c13ecf66bdcf4b9bb46b77b3f5424fd8f6f5389f로 올렸다(웹②·EL②). Electron은 별도 제외 행이 없는 공유 원천을 복제하지 않고 실제 공장 담당 행 note에서 추적한다. 기존 계수와 메타 partial은 유지한다.

근거는 extracted/e2332-modes-before26.log·modes-after26.log·modes-after22.log·related26.log·related22.log·e2303-replay26.log·web-lint.log·elec-lint.log·web-build.log·elec-build.log·gates.log(모두 e2332- 접두사)다. C++ 로그는 CP 문서를 따른다. CP 선행 커밋과 공유 마감은 같은 WB E2332의 단계로 회귀 주기에서1회 센다. 정기 전체 결과는 Electron E2329·웹 Node26 E2330·Node22 E2327을 유지한다.

EL-9-02 전체는 미완료다. Player/커서/선택/finder/world/에너지·카메라/진단의 하위 owner와 EL-9-03~05 관측을 준비한 뒤 한 번의 새 C++ 세 창 수집과 같은 입력 재생으로 대조한다. 이번에 확인한 다섯 현재값 연결을 나머지 상태 전부의 감사 완료로 간주하지 않는다.
