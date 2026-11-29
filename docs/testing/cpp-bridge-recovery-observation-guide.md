# 다리 복구 관측 도구

CPP1422의 개발용 관측과1423의 증거 비교기다. 게임의 전송/수명/RNG는 그대로 두고 명시 SID 한 개의 최근256사건을 게임 스레드 메모리에 기록한다. 기본 꺼짐이다.

## 실제 TCP 봇

```powershell
python -X utf8 tools/cpp_lan_opponent.py --exe cpppj/build/bin/Release/Netstorm.exe --game extracted/cpp-reset-all-1325/game --output extracted/bridge-recovery-new --simulconnect 0 --produce-golem --extra-build --restart-peer --trace-bridge-recovery
```

출력 경로는 새 경로여야 한다. 실제 창 세 개를 순서대로 실행하며 새 격리 사용자만 쓴다. 기존 게임 실행 규칙은 AGENTS.md를 따른다. 봇은 실제로 건설한 다리의 SID를 호스트에서 관측하고, 새 상대가 Yes로 복구하기 전에 같은 SID를 선택한다. 복구 완료 뒤 실제15초를 정상 프레임으로 진행하고 아래 사슬을 증명한다. 다른 공유 객체/로컬 파생물/다리 필드와 SP는 엄격 비교한다. `bridge-watch-start`, `bridge-observation`, `restart-settled`, 실패 시 `failure` 보고와 화면을 보존한다. 정상 종료 직전 Native976B/별도 기록도 복사한다.

1422의 기존 엄격 실패 자료는 보존한다.1423부터 이 옵션은 누락/덮어쓰기 없는 연속 관측으로 canonical 원문→수신→Pop의 전체 WORD/프레임 일치를 요구하고, 이후 host의 정상1단계 감소와 정확한35→37 Crack 전환만 재생한다. 같은 코드의 프레임38도 거부한다. 현재값이 같으면 `exact`, 입증한 후속 권한 차이만 있으면 `authority-local`이며 `result.json`의 `restart.bridgeRecovery`에 전후 사슬을 남긴다. 관측을 지정하지 않으면 기존 전체 엄격 비교다. 이 증명은 단일 상대·pattern0/quality2·관측 SID의 WORD/프레임 범위이며 다른 방향/삭제/추가 전송으로 일반화하지 않는다.

## 기존 보고의 증명

```powershell
python -X utf8 tools/bridge_recovery_evidence.py --host extracted/bridge-recovery-new/host/restart-settled.tsv --client extracted/bridge-recovery-new/restarted/restart-settled.tsv --sid 15270 --output extracted/bridge-proof.json
python -X utf8 -m unittest discover -s tools/tests -p 'test_*recovery*.py' -v
```

SID는 해당 실행에서 실제로 건설한 값으로 바꾼다. 첫 명령은 두 기존 보고만 읽고 게임을 실행하지 않는다. 이 작은 비교기는 해당 다리만 증명한다. 전체 봇은 나머지 모든 공유 상태와 SP/참가자/원래 포트/모드 합의도 함께 검사한다. 순서는 기록 sequence로 검증하며 서로 다른 프로세스의 시각이나 원본 시각 역행을 인과 순서로 쓰지 않는다.

## MCP

`netstorm_watch_bridge`의 인자는 `{"sid":15252}`다. 정수0..65535만 허용하며0은 끄기다. 매 설정은 이전 관측을 초기화한다. SID의 존재/TYPE를 조회하거나 게임 객체를 수정하지 않는다. 잘못된 입력은 기존 관측을 유지한다.

`netstorm_report`의 `bridge_recovery`는 꺼져 있으면 null, 켜져 있으면 다음 사본이다.

- `watchedSid`, `written`, `overwritten`, `invalid`, `events`.
- 각 사건의 `sequence`, `stage`, `sid`, `word`, `frame`, `target`, `flags`, `gameSeconds`, `frameBoss`, `frameServer`.
- `written`은 압축 전 canonical35BYTE 생성이다. 소켓 전달 완료를 의미하지 않는다. 이 stage의 flags는 writer 인자이며 전체 동기화는1이다.
- `received`의 flags는 수신 전 oldState, `popped`는 실제 최종 Pop flags다.
- `decayBegin`/`decayEnd`/`destroyed`의 target은 reduction, flags bit0/1은 해당 경계의 실제 boss/server다. 게임 시각과 frame 권한 값은 기존 프레임 메모리에서 복사한 문맥이다.

보고는 게임 슬롯·새 시각·VM을 조회하지 않는다. 하위 콜백 뒤에는 풀의 현재 주소와 전체 슬롯 범위를 확인해 무효 저장소를 읽지 않는다. `invalid`나 `overwritten`이 있으면 그 구간의 완전한 인과 관계를 입증한 것으로 세지 않는다.

## 창 없는 검사

```powershell
cpppj/build/bin/Release/netstorm_bridge_recovery_observation_tests.exe
cpppj/build/bin/Release/netstorm_bridge_recovery_observation_tests.exe --list
cpppj/build/bin/Release/netstorm_bridge_recovery_observation_tests.exe --filter Observation
cpppj/build/bin/Release/netstorm_mcp_parts_tests.exe
```

고정 링/비트·offset·스레드/TLS·풀 재확보, 실제 writer/reader/Pop 및 원본 x86 다리 감소·Crack 기대값을 검사하며 실제 게임은 실행하지 않는다. MCP 프로토콜 검사는 새 도구 등록과 기존 도구/입력 계약을 확인한다. [원본 근거와 실제 검증 결과](../exe/cpp-bridge-recovery-observation-1422-20261130.md).
