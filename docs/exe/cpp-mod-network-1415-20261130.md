# CP1415 원본 네트워크 옵션과 참가자별 포트

작업/마지막 디컴파일 PC는 **HJOW-Athlon**이다. 기존 정밀 디컴파일을 읽기 전용으로 대조했고 원문 변경·재디컴파일·원본 실행은 없었다. REA 스킬의 독립 원본/결선 검토와 별도 봇 수정을 적용했다. 이 호스트의 실행 확인 예외에서 복원 게임을 실행했다.

**5b2a2c 완료.** `InterpretNetworkOptions`가 실제 `Simulconnect()` bool에 원본 ReadInt의 키 누락 보존·atol/비0 의미를 반영한다. 원본 `Netstorm.c:43417`의00441270 호출과53499의 읽기 의미, PE 초기0과 제공 setup.cfg 해독134행의1을 구별했다. 기존 options.cfg에는 이 키가 없고 setup.cfg가1을 제공한다. 보고의 `source=setup.cfg`는 이 파일/명령행 조건에 따른 표기이며 별도 구성 출처 추적기를 구현한 것은 아니다.

NRL1의 광고 포트는 송신자 자기 listen 정보다. host는 참가자별 실제 IP와 광고 포트를 명단에 보존하며 가입 뒤 ACK의 포트 변경을 거부한다. client는 최초 host 포트를 고정하고 후속 변경/0을 거부하며 로컬 설정을 덮지 않고 그 host 포트를 Native 접속 대상으로 사용한다. 원본 Native 패킷/Fort/976B 저장 폭은 바꾸지 않았다. 봇은 `--peer-game-port`를 별도로 받고 기본 host+2(범위 초과 시-2)를 쓰며 세 포트의 범위/중복을 검사한다. `--simulconnect`를 생략하면 원래 구성 읽기를 사용하고0/1을 지정하면 그 값만 명시한다. 재시작도 같은 로컬 포트/선택을 유지한다.

실제 명시0 비교에서 최초 실패를 발견했다. Native 로그인과 실제 사제 선택은 됐지만 상대 MOD는 게임 시계 역행을 JS shim이 거부해 중지됐다. `extracted/cpp-mod-network-1415/mod-simul0/`의 최초 실패를 보존했으며 통과로 세지 않는다. 두 게임 프로세스의 종료0만으로 MOD 성공을 판정하지 않았다.

`ModGameClock`은 실제 Native 시각의 값 사본만 받아 로컬 MOD 세션의 최대 비음수 관측값을 공개한다. Native 시각이 뒤로 가면 따라잡을 때까지 공개 시각을 유지한다. 새 World에서 초기화하며 사건/tick/직접 snapshot에 같은 경계를 적용한다. Native delta·동기화·RNG에는 쓰지 않는다. 순수 MCP 진단은 Native 시각과 유지 관측 수를 읽을 뿐 관측을 다시 하지 않는다. 이 수는 역행 사건 수가 아니라 유지한 호출 수다.

최종 Release SHA-256은 `f9eb7844ba11cf162b5450d125d682cfebc873f234e29ec7058036e9164fc886`이다. 집중 **79/79**(네트워크 설정4·로비10·입장/전투21·기존 전송30·사건14)을 통과했다. 정상 Native simul 로그인에서 pending 교체/기존 양수 소유자 유지까지 검사하며 미연결 hook 예외를 완료로 세지 않는다. 실제 QuickJS 회귀는10→9.5→11에서 Native9.5를 그대로 두고 공개10/정상 commandResult/다음11과 새 세션0을 확인한다.

| 최종 EXE 실제 실행 | 공유 객체 | 로컬 접속부 | 상대 시각 유지 관측 | 결과 |
| --- | ---: | ---: | ---: | --- |
| 기본1·MOD 일치 | 7,204 | 50 | 15 | 두 VM1·실제 소유 사제 선택·두 종료0 |
| 명시0·MOD 일치 | 6,277 | 46 | 13 | 두 VM1·실제 소유 사제 선택·두 종료0 |
| 기본1·모드 없음 | 6,147 | 52 | 해당 없음 | VM0·세션/전투 구성 부재·두 종료0 |

각 관측 쌍의 공유 객체/접속부 다중집합·SP가 일치했다. 서로 다른 자연 전투끼리 월드나 seed가 같아야 한다고 요구하지 않았다. MOD 구성은 `9629efcabbbdb4bb67a8e61c323b5bf57b0249efe2f1d4e69a550c6928c9bc97`, 신뢰 자료는 `c3a4ba3a4b05928011de1cc5ecf2f74b2d90c429f374b2f6868bb9cd309871a9`이며 각 실행 쌍의 최초 seed/RNG 표본이 독립 Python 계산과 일치했다. 양쪽 로컬 listen16799/16801은 유지되고 client의 Native/실제 TCP9 목적지는16799/127.0.0.1이었다. host 내부9에는 외부 TCP 목적지가 없다.

단일 플레이 실제 helper도 최종 EXE와 같은 라이브러리에서 Tutorial1→다시 불러오기→Tutorial2의3세션·실제 선택·조회17회 불변·오류0·각 simul1/로컬6799를 확인하고 종료0이었다. 현행 SP 외부 State7 몸체에는 Native simul listen을 아직 복원하지 않았으므로 이 결과를 SP 소켓 복원 완료로 확대하지 않는다. 시각 수정 전 집중65/65·기본1 MOD/off·단일 플레이 성공은 별도 최초 자료이며 최종 EXE 성공은 `*-clock` 자료다.

보호3,232파일(원본/CD/기존 오라클/AGENTS/README)과 실행 자료1,393파일이 전후 불변이었다. 원시 자료는 `extracted/cpp-mod-network-1415/`, 기계 판독 요약은 `cpppj/mod-network-1415.json`이다. 창 없는 새 보조 검사 `netstorm_network_options_tests.exe`는 `--list`/`--filter`를 지원하며 게임/원본을 실행하지 않는다. [봇 사용법](../testing/cpp-lan-opponent-guide.md).

다음5b2c에서 별도 복구 capsule과 **MOD 없는 전투에도 필요한 참가자별 route**를 연결한다. Native `RawMissionLogin::Joined`는 광고 주소를 수신 소켓의 ephemeral 포트로 덮고 `RawBattleReconnect`는 자기 gamePort를 목표로 사용하므로 이번 fresh 접속을 서로 다른 포트의 복구 성공으로 세지 않는다. 원본 후보/우선순위·976B/Fort를 유지하고 lobby 명단의 subscriber별 광고 주소를 별도 보존해 선택한 원격 목표에 적용해야 한다. 5b2c·최종5b3·배포5c, 완료 직후 DN 계획 동기화와 한/영 MOD 제작 문서는 남아 있다.
