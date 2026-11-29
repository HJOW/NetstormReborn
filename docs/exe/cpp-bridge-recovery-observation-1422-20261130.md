# CPP1422 다리 복구 원문 관측

2026-11-30 · 작업/마지막 디컴파일 PC **HJOW-Athlon**. 원본 PE/디컴파일 자료를 읽었으며 재디컴파일·원본 파일 변경은 없다. CP1421 off 재시작의 수명/금 간 상태 차이를 설명하기 위한 관측 단위다. 전체 CP-MOD-5b3 완료와 구별한다.

## 원본 경계

- bridge VT `005034c8+54=004ad170`은 raw `+0xc` WORD와 `+0x24` 프레임 DWORD를 canonical35BYTE의 `+0xe`/`+0x1e`로 복사한다. 원본 `004ad1c4→1c8`, `004ad1f8→1fb` 바이트로 확인했다. 이 함수는 정밀 자료 `gaps.tsv:96`의185BYTE 공백이므로 현재 C++ 몸체만으로 원본을 추론하지 않았다.
- 첫 Pop의 `00422150`은 extra bit2→연결 생성→공통 postPop이며 받은 수명/프레임을 초기화하지 않는다(`Netstorm.c:27425`). 현재 `SquidPostPop::BridgePrefix`도 같다.
- 붕괴 스캔 `00422bc0`은 boss 전용이다(`Netstorm.c:28015`). 감소 `00421c30`은 WORD 직접 저장→진단 전용 `004214a0`→Crack `00421b60`→VT88 화면 갱신이다(`Netstorm.c:27160`). VT88의 `004ad500`과 하위 `004990d0`은 화면 영역만 갱신한다(`Netstorm.c:137780`, `122713`). 이 정상 후속 경로에 객체 dirty/재전송은 없다. 수명0 삭제·명시 Pop·전체 동기화는 별도다.
- 현재 `TakeChanged`는 Uber의 화면 재작성에만 쓰인다. 원본에도 없는 후속 네트워크 동기화를 더해 이 검사를 통과시키지 않는다.

이 근거만으로 과거 SID15252가 wire에서56/35를 받았다고 단정할 수는 없다. 실제 세 경계를 수집한 뒤 송신 원문→수신/Pop 값 일치와 그 이후 호스트만의 변화를 구분한다.

## 관측 구현

`RawBridgeObservation`은 기본 꺼짐의 thread_local 고정256행 링이다. 명시 SID 한 개만 수집하며 heap·콜백·OS/CRT·RNG·새 시계 호출이 없다. short input/잘못된 stage는 오류 계수만 남기고, 용량 초과는 오래된 행을 덮은 횟수를 공개한다. `Read`는 오래된 순서의 고정 사본이며 반복 조회로 상태를 바꾸지 않는다.

| stage | 실제 경계 / 추가 필드 의미 |
| --- | --- |
| written | 압축 전 canonical35B 생성 직후. flags는 원래 writer 인자(전체 동기화1). 생성 자체를 소켓 전달이라고 부르지 않는다 |
| received | 비검증 모드의 decoded35B 입력. flags는 원래 oldState |
| popped | 실제 Pop/contained Pop 정상 복귀 직후의 고정 풀 물리. flags는 실제 최종 Pop flags |
| decayBegin / decayEnd | ApplyLife 전/정상 완료 뒤의 WORD/프레임. target은 reduction, flags bit0/1은 그 경계의 boss/server |
| destroyed | 원래 수명0 삭제 효과가 정상 복귀한 뒤. 삭제를 새로 요청하지 않는다 |

게임 시각·frameBoss/frameServer는 Uber Tick/packet poll이 기존 Client 메모리에서 복사한 프레임 문맥이다. 보고를 위해 새 시계를 조회하지 않는다. WORD/프레임/순서는 실제 Native 경계에서 복사한다. 헤더의 선언27/물리35 차이를 새 유효성 정책으로 거부하지 않는다.

독립 검토에서 Pop 뒤 이전 span을 다시 읽는 수명 문제와 mode 사본을 읽은 boss 진단을 보완했다. 콜백 전 저장 주소를 정수로 보관하고 뒤에는 현재 주소/전체 슬롯 범위만 안전 재조회한다. 주소 교체·범위 이탈은 invalid만 남기며 원래 정상 반환에 새 예외를 추가하지 않는다. Pop·carrier·destroy의 실제 합법적인 양수 Reset과 현재 authority가 mode와 다른 입력을 회귀에 포함했다.

MCP `netstorm_watch_bridge {"sid":15252}`는 관측만 켜며,0은 끄기다. 정수0..65535 외 입력은 기존 기록을 유지한 채 거절한다. `netstorm_report`의 `bridge_recovery`는 cached 사본만 JSON으로 변환한다. 존재하지 않는 SID도 설정할 수 있고 설정 시 객체/TYPE/월드를 조회하거나 변경하지 않는다.

## 검증 상태

최종 Release 전체 요청과 집중47/47(관측/Native26·MCP10·기존 복구11)을 통과했다. 관측 코어11사례에 고정 링/필터/비트·offset/overflow/스레드/TLS·실제 풀 재확보가 포함된다. 실제 Native writer→reader→Pop과 원본 x86 다리 감소/Crack 기대값, Pop/carrier/destroy의 정상 콜백 후 풀 교체 및 현재 권한 진단도 통과했다.

첫 빌드/집중44/44는 통과했다. 검토 보완 뒤 빌드2는 새 권한 회귀 검사에 정의 include가 누락되어 실패했다(`RawAuthorityState`, C2079/C2665). 테스트에 헤더를 명시한 뒤 같은 전체 요청을 다시 빌드한다. 이 실패도 `extracted/cpp-bridge-observation-1422/build2-failure.txt`에 보존한다.

빌드3에서 전체 요청을 통과했다. 최종 EXE SHA256은 `e076c654fe59c1a6b1b952710214f89d6d2c7a8fbab8d4baa2acc4b6baa96c48`이다. [기계 판독 결과](../../cpppj/bridge-recovery-observation-1422.json)와 [사용법](../testing/cpp-bridge-recovery-observation-guide.md)을 제공한다.

봇 `--trace-bridge-recovery`는 `--produce-golem --extra-build --restart-peer`와 함께 쓴다. 실제 배치한 다리 SID를 호스트에서 관측하고, 새 상대의 Yes 복구 전에 같은 SID를 켠다. Native Ready 뒤 실제15초를 정상 프레임으로 진행해 후속 감소를 관찰한다. 기존 엄격 비교는 아직 변경하지 않는다. 원시 자료는 `extracted/cpp-bridge-observation-1422/`에 보존한다.

## 실제 관측으로 확정한 차이

`off-traced`에서 신전/골렘/워크샾/다리·SP300·기존 ID 복구를 실행했다. 기존 엄격 비교는 SID15270 한 개에서 실패했고 세 프로세스 모두 정상 종료0이다. 이 실패를 관문 통과로 표시하지 않는다.

| 경계 | 실제 값 |
| --- | --- |
| host canonical 전체 동기화 writer seq3 | WORD56 / frame35, writer 인자1 |
| client decoded 수신 seq1 → 첫 Pop seq2 | 둘 다56/35, oldState1·Pop flags9 |
| host의 후속 감소 | `56→48→40→32→24→16`, 끊김 없는5개 전후 쌍·감소량1·권한 flags3 |
| Crack 경계 | `40/frame35→32/frame37`, 독립 원본 fixture4366행의 수명5→4와 동일 |
| 최종 host / client | host16/37·frame flags32, client56/35·flags0 |

양쪽 invalid/overwritten0이고 host의 동기화 Written 뒤 추가 Written은 없다. client의 현재값은 마지막 Popped, host는 마지막 DecayEnd와 정확히 같다. 위치/owner와 관측한 객체의 나머지 행, 다른 공유5,360객체·로컬 파생55개·나머지 다리 필드·SP8개가 일치한다. 이 **단일 상대·관측 SID의 WORD/프레임** 차이는 수신/Pop 변조가 아니라 원본의 후속 boss 전용 감소/Crack으로 설명된다. 전체35B·연결별 전달·다른 SID의 무변조로 확대하지 않는다.

후속 비교기는 오류/덮어쓰기 없는 송신→수신→Pop 정확 일치와 끊김 없는 후속 감소 사슬, 각 현재값/나머지 공유 필드의 일치를 모두 요구해야 한다. 단순한 life/frame 마스크나 다리 삭제 대기를 쓰지 않는다. 그 비교기·실제 재관문과5b3b/5b3c·배포·DN 계획/한영 MOD 제작 문서는 남아 있다.
