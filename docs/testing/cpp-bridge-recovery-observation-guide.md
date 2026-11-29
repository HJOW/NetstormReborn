# 다리 복구 관측 도구

CPP1422의 개발용 관측이다. 게임의 전송/수명/RNG는 그대로 두고 명시 SID 한 개의 최근256사건을 게임 스레드 메모리에 기록한다. 기본 꺼짐이다.

## 실제 TCP 봇

```powershell
python -X utf8 tools/cpp_lan_opponent.py --exe cpppj/build/bin/Release/Netstorm.exe --game extracted/cpp-reset-all-1325/game --output extracted/cpp-bridge-observation-1422/off-traced --simulconnect 0 --produce-golem --extra-build --restart-peer --trace-bridge-recovery
```

출력 경로는 새 경로여야 한다. 실제 창 세 개를 순서대로 실행하며 새 격리 사용자만 쓴다. 기존 게임 실행 규칙은 AGENTS.md를 따른다. 봇은 실제로 건설한 다리의 SID를 호스트에서 관측하고, 새 상대가 Yes로 복구하기 전에 같은 SID를 선택한다. 복구 완료 뒤 실제15초를 정상 프레임으로 진행하며 기존 엄격 객체/SP 비교를 유지한다. `bridge-watch-start`, `bridge-observation`, `restart-settled`, 실패 시 `failure` 보고와 화면을 보존한다. 정상 종료 직전 Native976B/별도 기록도 복사한다.

이 옵션은 차이를 자동으로 제외하지 않는다. 엄격 비교 실패도 송신 시점·수신/Pop·호스트의 후속 수명 변화가 기록된 조사 자료일 수 있다. 전체 TCP 관문 통과와 구별해서 해석한다.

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
