# 실제 MOD 로비 불일치 검사

`tools/cpp_mod_mismatch_lobby.py`는 실제 `Netstorm.exe`와 로컬 MCP로 네 종류의 유효한 MOD 구성 차이를 검사한다. Native 패킷이나 복구 저장을 생성/위조하지 않는다. 각 사례는 새 격리 사용자 세 개를 사용하며 동시에 열린 게임 창은 최대 두 개다. 실행 허용 규칙은 AGENTS.md를 따른다.

```powershell
python -X utf8 tools/cpp_mod_mismatch_lobby.py --exe cpppj/build/bin/Release/Netstorm.exe --game extracted/cpp-reset-all-1325/game --output extracted/mod-lobby-new
```

출력 경로는 존재하지 않는 새 경로로 지정한다. `--case list|version|content|runtime`으로 한 사례만 실행할 수 있으며 기본은 `all`이다. 기본 로비16800/게임16799/상대16801포트는 각 `--lobby-port`·`--game-port`·`--peer-game-port`로 바꿀 수 있다. 서로 다른1..65535여야 한다. 주소는127.0.0.1만 사용한다. Node.js와 저장소의 실제 WB/고정 Acorn8.19.0이 패키지를 정규화하며 guest를 실행하지 않는다.

| 사례 | 실제 입력 차이 / 예상 거부 |
| --- | --- |
| list | ID만 `lan.tcp-other`로 변경 / `modListMismatch` |
| version | 같은 ID의 버전만2.0.0으로 변경 / `modVersionMismatch` |
| content | 같은 ID/버전의 main.js 끝에 주석 추가 / `modContentMismatch` |
| runtime | 패키지는 동일하고 별도 실행 폴더의 mod-api.js 끝에 주석 추가 / `modRuntimeMismatch` |

신뢰 자료 차이는 새 출력 폴더 안의 복사본만 수정한다. 같은 EXE/DLL·별도 fonts와 고정 실행/검증 자산을 준비한다. 기존 설치·원본·개발 자산은 수정하지 않는다.

각 사례는 같은 A 호스트에서 B의 거부를 확인하고, B에서 Cancel을 실제 클릭해 로비를 반납한 뒤 기록을 다시 읽는다. 이어 정상 A 상대를 새로 접속시켜 실제 전투 로그인14·PlayerKnown·MOD seed/RNG·p 사제 선택·참가자/초기 월드/SP와 정상 종료를 확인한다. 호스트를 다시 생성해 실패를 숨기지 않는다. 이 정상 상대는 전투 시작 전 대기실에 들어오며 새 ID 중도 참가 기능을 추가하지 않는다.

`packet_execution_evidence.py`는 새 TCP 세대의 명시 거부/닫힘·Native1/전체 queued/dispatched0과 guest 생성/등록/시작0을 검사한다. 초기 패킷 보관은 receiver 큐와 구별한다. 손실/오류/포화·중복 JSON/타입/세대/합계 오류는 거부한다. `prove_retained_attempt`는 정상 상대의 후속 실행은 허용하되 원래 거부 세대가 그대로 유지되는지 확인한다. 이 판정은 해당 TCP 세대의 범위이며 다른 UDP/내부 끝점 전체의 F 부재를 뜻하지 않는다.

각 참가자의 TSV/PNG/stdio 기록·사용자 폴더, `fixture.json`, 사례/전체 `result.json`을 남긴다. 실패 후 재실행은 새 출력 폴더를 사용하며 이전 실패 자료를 덮지 않는다. 실제 게임 기존 ID 복구 불일치는 별도5b3b2b이며 이 로비 도구의 완료 범위에 포함하지 않는다.

```powershell
python -X utf8 -m unittest discover -s tools/tests -p 'test_*.py' -v
python -X utf8 tools/build_mod_lan_probe.py --check
```

위 두 명령은 게임을 실행하지 않는다. [1425 실제 결과/원문 증거](../exe/cpp-mod-mismatch-lobby-1425-20261130.md)·[보존 장부의 범위](cpp-packet-execution-guide.md).
