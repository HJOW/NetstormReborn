# CPP1423 다리 증거 비교와 정상 TCP 관문

2026-11-30 · 작업/마지막 디컴파일 PC **HJOW-Athlon**. 제품은1422/11.01이며 C++·원본·디컴파일 자료 변경이나 재빌드는 없다. 실행 파일 SHA-256은 `e076c654fe59c1a6b1b952710214f89d6d2c7a8fbab8d4baa2acc4b6baa96c48`이다. CP-MOD-5b3a를 완료했으며5b3b/c·5c와 사용자 예약 후속 문서는 남아 있다.

## 비교 기준

`tools/bridge_recovery_evidence.py`는 두 기존 보고에서 단일 SID의 유실 없는 사건 사슬을 검증한다. `tools/cpp_lan_opponent.py`는 `--trace-bridge-recovery`를 명시했을 때만 이 증명을 사용한다. 원문이나 현재값이 같아도 관측을 생략하지 않는다.

- 호스트 전체 동기화 Written 한 개·client 최초 Received/Pop 두 개의 전체 WORD/프레임, 실제 인자와 각 권한이 일치해야 한다.
- 원문 이전 관측의 초기0→7과 정상 감소, 이후 정상1단계 감소를 연속 sequence로 연결한다. 누락/중복·invalid/overwritten·추가 전송/삭제/중간 다른 사건을 거부한다.
- 정상 수명0..7 범위, 비수명 WORD 보존, 수명5→4의 정확한 Frames0 `35→37`을 요구한다. 같은 코드의38은 원본 첫 검색 결과가 아니므로 거부한다. pattern0/quality2와 삭제 없는 사슬의 범위를 넘겨 일반화하지 않는다.
- host 현재값은 마지막 감소 결과, client 현재값은 마지막 Pop과 같아야 한다. 그 다리의 나머지 전체 객체 필드도 일치해야 한다.
- 상위 봇은 다른 모든 공유 객체·로컬 파생물 다중집합·다른 다리 WORD/flags·8명 SP·참가자·포트·MOD 구성/seed/VM을 기존 기준대로 검사한다. 관측을 지정하지 않은 경로는 기존 전체 엄격 비교다.

결과는 `restart.bridgeRecovery`에 `exact` 또는 입증된 `authority-local`, 원문/현재값·감소 쌍을 남긴다. 프로세스 간 시각이나 원본 시각 역행으로 사건 순서를 추정하지 않는다. Written은 canonical 생성이며 소켓 전달 완료 표식으로 해석하지 않는다. 이 단일 상대의 실제 수신과 Pop을 별도로 요구한다.

## 검증

창 없는 최종 검사는 **28/28**이다. 커밋된1422 실제 관측을 portable fixture로 읽어 증명과 변조/누락/권한/타입·잘못된 Crack·다른 공유 객체 차이를 검사한다. 최초27개 통과 후 독립 검토가 prefix 없는 `life8→7`의 범위 거부 누락을 찾았다. 모든 사건·원문/현재 수명0..7 검사와 독립 반례를 추가한 최종28개가 통과했다.

1422의 기존 엄격 실패도 새 비교기로 재검증했다. 같은 제품의 SID15270 Written/Received/Pop `56/35`가 정확히 보존되고 host의5회 감소로 `16/37`, client는 `56/35`를 유지한다. Crack은1회다. 다른 공유5,360객체·파생55도 그대로 비교한다. 이 재검증은 새 실제 실행으로 세지 않으며 [1422 원본/실제 관측](cpp-bridge-recovery-observation-1422-20261130.md)과 [1421 최초 실패](cpp-mod-tcp-positive-1421-20261130.md)를 보존한다.

같은 EXE로 다음 네 실제 TCP 실행을 마쳤다. 자료는 `extracted/cpp-mod-tcp-proof-1423/` 아래의 각 이름에 보존했다.

| 실행 | 결과 |
| --- | --- |
| `off-production-restart` | simul=0·VM0, Wind 신전5000/골렘400/썬 워크샾800/다리0 SP·기존 ID 새 프로세스 복구, 공유7,987/파생48·SP 일치·세 종료0 |
| `mod-production-restart` | setup.cfg 기본simul=1·VM1, 같은 생산/건설/복구, 공유7,681/파생48·SP 일치·seed306611060/구성 유지·세 종료0 |
| `mod-takeover` | 원래 host 실제 강제 종료1·상대 정상 종료0, 상대 권한1/1·owner2·기존 session-1/VM1/seed3561533459/구성 유지 |
| `off-takeover` | simul=0·VM0, 원래 host 실제 강제 종료1·상대 정상 종료0, 상대의 원본 서버 인수 |

두 새 재시작의 관측 다리 SID15234는 연결된 상태로 원문/수신/Pop/현재 `0/35`가 같아 `exact`다. 새 실행에서 수명 차이가 발생했다고 기록하지 않는다. 차이가 발생한 실제1422 자료의 `authority-local` 증명과 함께 범위를 구별한다. 최종 범위 보강 후 저장된 새 두 보고도 다시 증명해 봇 결과와 같음을 확인했다.

총10프로세스 중 정상 종료 대상8개는 모두0, 장애 재현 대상 host2개는 의도한 강제 종료1이다. 보호3,232파일과 실행 자료1,393파일은 모두 SHA-256 불변이다. 끝난 게임 프로세스도 확인했다. C++ 집중47개는1422의 완료 근거로 유지하며 이번28개에 합산하지 않는다.

## 인계

[기계 판독 결과](../../cpppj/mod-tcp-proof-1423.json)·[관측/비교기 사용법](../testing/cpp-bridge-recovery-observation-guide.md)·[TCP 봇](../testing/cpp-lan-opponent-guide.md)을 따른다. 다음은 실제 로비/게임 TCP 네 불일치와 Native/guest 부재를 확인하는5b3b다. 기존 `raw_packets`나 cleanup 뒤 사라진 World만으로 Native type1 부재를 추정하지 않는다. 로비/registry가 매번 생성되고 token도 재사용되므로 Client 수명의 유계 node 세대별 보존 계수가 필요하다. 이어5b3c → 배포5c → DN 계획 동기화 → 한국어/영어 MOD 제작 문서 순서다.

읽기 전용 후속 조사: Native admission 전 보관한 초기63h와 실제 receiver enqueue/배송을 구별해야 한다. type1을 제외하는 기존 record hook으로 대체하지 않는다. guest는 `Register` 진입과 `sessionStart` dispatch 진입을 각각 Client 수명에 보존한다. 기존 B 호스트는 시도 전후 증가0, 새 A 복구 프로세스는 절대0을 확인해야 한다. cleanup 뒤 `active=0`만으로 실행 부재를 주장하지 않는다.

변경10파일의 엄격 UTF-8/후행 공백, 문서 상대 링크208개, LEFT_JOBS.md의 CRLF, 전체 diff 공백을 확인했다. 게임은 모두 종료한 상태로 인계한다.
