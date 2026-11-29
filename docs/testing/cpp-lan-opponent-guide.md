# TCP/IP 로컬 상대 봇 사용법

`tools/cpp_lan_opponent.py`는 실제 `Netstorm.exe` 두 개를 로컬 MCP로 조작한다. 호스트와 상대 봇이 각각 새 Fort·사용자 폴더를 사용한다. 게임 프로토콜은 제품의 원본 복원 코드가 처리하며 Python이 게임 패킷/ACK/Player/월드를 생성하지 않는다. 실제 창이 두 개 열리므로 AGENTS.md의 실행 허용 규칙을 따른다.

```powershell
python -X utf8 tools/cpp_lan_opponent.py --exe cpppj/build/bin/Release/Netstorm.exe --game extracted/cpp-reset-all-1325/game --output extracted/lan-new-run --lobby-only
```

출력 경로는 존재하지 않는 새 경로를 지정한다. 각 참가자의 `user` 하위에 설정·맵·캐시·로그가 저장되고 `.tsv`/`.png`/`mcp.json`/`stderr.log`와 최상위 `result.json`에 관측/결과가 남는다. 실제 사용자 저장소나 기존 원본/설치 파일을 고치지 않는다. 기본 대기실16800·host 게임16799포트는 `--lobby-port`/`--game-port`로 바꿀 수 있다. peer의 자기 listen은 `--peer-game-port`이며 기본 host+2(65535 초과면-2)다. 세 포트는1..65535의 서로 다른 값이어야 한다. peer 로컬 설정과 host 접속 목적지를 구별한다. `--simulconnect`를 생략하면 원래 setup.cfg의1을 읽고 `--simulconnect 0`/`1`로 비교할 수 있다. 재시작은 같은 로컬 포트/설정을 유지한다. 상대 주소는127.0.0.1이며 외부 공식 서버를 사용하지 않는다.

봇은 Multiplayer → 새 Fort/이름 입력 → Host/Join → 실제 양쪽 명단을 확인한다. `--lobby-only`는 여기서 정상 종료한다. 이 옵션이 없으면 Start Battle → 실제 phase14/PlayerKnown → 자연 대기 → 양쪽 명단/Ready·월드 규모·시작창 소멸과 정상 종료를 검사한다. `--steady-seconds 60`처럼 실제 OS 경과 대기를 선택할 수 있다(기본4초,0~3600초). 실제 프레임120개씩 기다리므로 요청 시간보다 약간 길 수 있다.

입력은 영어1024×768의 실제 라벨과 전용 이름/옵션창의 실제 좌표를 사용한다. `--fixed-frame-ms`나 전투 결과 주입을 쓰지 않는다. 요청30초·작업별 제한 시간과 자기 자식 종료 처리가 있어 응답 없는 게임을 무한 대기하지 않는다. 포획·희생·특정 공격·승리는 이 도구의 기본 검사에 포함하지 않는다.

1367은 일반 Fort 객체/공유 모드를 교정해 두 참가자 시작을 통과했다.1368은 원문 시계 보정의 음수 경과/역행을 Archer와 월드에서 허용하고 실제60초 이상 대기2회/각 두 정상 종료를 확인했다. 새 프로필은 표준 registeredSubId에6356993/6356994를 설정한다. 1369에서17/18과 실제 서버 인수를 확인했다. 1370은 Wind 신전 한 건의 실제 객체/SP·복구 저장을 확인했다. 유닛 생산은1373·추가 건설은1374에서 확인했고, 기존 참가자의 새 프로세스 복구는1375에서 확인했다. 1380 사용자 결정으로 새 ID 중도 참가를 추가하지 않는다. 단순 월드 규모 일치를 개별 객체 전체 일치로 세지 않는다.

`cpppj/build/bin/Release/netstorm_lan_clock_tests.exe`는 창 없이 시계 Reset·Archer 양판본·월드 회귀와 LAN 보정 경계를 실행한다. `--list`로 사례 목록, `--filter CampaignClock`으로 새 관련 사례만 선택한다. 기본 전체는21개이며 기존 보호 자산/fixture를 읽기만 한다.

`--takeover`는 시작 검사 뒤 이 도구의 호스트 자식만 강제 종료해 실제 소켓 장애를 만든다. 상대의 client 권한0/0→server/boss1/1·로그인14/PlayerKnown과 추가120프레임을 확인하고 정상 종료 뒤 실제 수락 로그도 검사한다. 표준 `tracelevel=29`를 선택한다. 호스트의 예상 강제 종료는 `hostTermination`에 별도 기록하며, 상대는 종료0이어야 한다. `--lobby-only`와 함께 쓸 수 없다. 물리 LAN/다른 사용자 프로세스에는 접근하지 않는다.

재접속 상태의 창 없는 검사는 `cpppj/build/bin/Release/netstorm_cd_presence_tests.exe --filter LocalMissionState`로 실행한다. 인자 없이 실행하면 기존 CD/경로 회귀를 포함한14개를 검사하며 보류된 CD 복원 작업을 확장하지 않는다.

1370의 커서 비용 차감/복구 저장 경로 회귀는 `cpppj/build/bin/Release/netstorm_cursor_drop_tests.exe`로 실행한다. 창 없이 기존 커서/파일 경로12사례를 검사하며 `--list`·`--filter Cursor`도 지원한다. 실제 Wind 신전 한 건의 객체/SP/저장 파일과 두 정상 종료는1370 원시 TCP 관측으로 확인했다.

1373에서 `--produce-golem`을 추가했다. 실제 사제 메뉴로 Wind 신전을 완성한 뒤 `production:133`의 실제 아이콘을 클릭하여 골렘 한 개를 배치한다. 같은 객체의 SID/자산/owner/좌표/HP·양쪽 SP400 차감·호스트 복구 저장을 대조한다. 기본1024×768/영어와 표준 시작6500 SP를 사용하며 현재 보이는 메뉴와 실제 커서 허용 후보만 선택한다. `--lobby-only`·`--takeover`와 함께 사용할 수 없다.

```powershell
python -X utf8 tools/cpp_lan_opponent.py --exe cpppj/build/bin/Release/Netstorm.exe --game extracted/cpp-reset-all-1325/game --output extracted/lan-production-new --produce-golem
```

골렘 생산의 관련 창 없는 검사는 `cpppj/build/bin/Release/netstorm_selection_key_input_tests.exe --filter InventoryItemGump`다. 실제 자산/아이콘/트리 클릭과 독립 원본 입력2사례를 검사하며1373에서 기존 커서12사례와 함께 통과했다. 실제 TCP에서 골렘HP50/SP1500→1100·두 정상 종료를 확인했다. 추가 건설은1374·기존 ID 재시작 복구는1375에서 완료했으며1380에서 원본 범위를 유지하기로 확정했다.

1374의 `--produce-golem --extra-build`는 같은 실제 게임에서 썬 워크샾800 SP와 단일 다리0 SP를 추가 검증한다. 워크샾은 양쪽 HP3000/abstract 해제를 기다리며 객체가 보인다는 이유만으로 완성 처리하지 않는다. 다리는 실제 아이콘의 pattern0/quality2가 자연 공급됐는지 확인하고 배치 허용 탐색 뒤 정상 클릭한다. 양쪽 워크샾·신규 bridge 전체 행·최종SP300·복구 저장·두 정상 종료를 확인했다.

```powershell
python -X utf8 tools/cpp_lan_opponent.py --exe cpppj/build/bin/Release/Netstorm.exe --game extracted/cpp-reset-all-1325/game --output extracted/lan-extra-build-new --produce-golem --extra-build
```

관련 창 없는 검사는 `cpppj/build/bin/Release/netstorm_construction_current_tests.exe`이며 --list/--filter도 지원한다. 현재 건설 상태·요청·예측 정리와 실제 확정 조각 교체19사례를 실행하며1374에서 전체 통과했다. [건설 완료 조건/실행 근거](../exe/cpp-lan-extra-build-1374-20261127.md). 추가 건설1374·기존 참가자 재시작 복구1375를 완료했으며1380 사용자 결정으로 새 ID 중도 참가를 추가하지 않는다.

1375의 `--restart-peer`는 상대를 정상 종료한 뒤 같은 격리 사용자 폴더의 cfg/Fort/실제 복구 파일로 새 프로세스를 시작한다. 메인 메뉴의 복구 질문에서 Yes를 클릭하며 새 로비/새 ID를 생성하지 않는다. 기존 owner2와 공유 월드·SP·모든 정상 종료를 대조한다. `--lobby-only`·`--takeover`와 함께 선택할 수 없다. 원본은 진행 중 전투의 새 ID 참가를 지원하지 않으며1380 사용자 결정에 따라 이 기능을 추가하지 않는다. 기존 저장 ID 복구만 원본 경로로 유지한다.

```powershell
python -X utf8 tools/cpp_lan_opponent.py --exe cpppj/build/bin/Release/Netstorm.exe --game extracted/cpp-reset-all-1325/game --output extracted/lan-restart-new --produce-golem --extra-build --restart-peer
```

1375에서 원본 epoch 시계·State13의 로컬 SP 복원·Residence의 실제 SavedGame 결선을 교정하고 위 전체 경로를 통과했다. 공유 객체 SID는 유지하고 로컬 player와 flags2로 생성한 island/islandStalag/bridgeConnector의 SID를 구별한다. 다리 frame/수명과 로컬 표면의 색/방향도 비교한다. 창 없는 관련 대상은 `netstorm_lan_clock_tests`25개·`netstorm_cd_presence_tests`14개·`netstorm_lan_residence_tests`91개이며 모두 통과했다. [근거/비교 범위](../exe/cpp-lan-restart-1375-20261127.md).

1380에서 최신 제품1377/ZIP1378과 같은 실행 파일로 위 생산·추가 건설·기존 ID 복구 경로를 재확인했다. 공유 객체7,305/로컬 파생 표면51·양쪽 SP 일치·세 정상 종료를 확인했다. D9는 원본 범위 유지로 해소했으며 새 ID 중도 참가를 추가하지 않는다. [마감 근거](../exe/cpp-original-lan-scope-1380-20261127.md).


## 고정 MOD 구성과 실제 입력 검사

`--mod-probe`는 두 개의 새 격리 사용자에 `shared/modding/lan-v1/examples/tcp-probe.nsmod.json`을 설치·활성하고 실제 게임 TCP/VM/입력을 확인한다. 준비 단계는 저장소의 실제 WB 검증기와 고정 Acorn으로 UTF-8/AST/정규화 원문을 대조하므로 이 선택 검사에는 Node.js가 필요하다. 게임 자체와 기존 기본 봇에는 새 Node 의존을 추가하지 않는다. `python -X utf8 tools/build_mod_lan_probe.py --check`로 고정 예제만 검증할 수도 있다.

```powershell
python -X utf8 tools/cpp_lan_opponent.py --exe cpppj/build/bin/Release/Netstorm.exe --game extracted/cpp-reset-all-1325/game --output extracted/lan-mod-new --mod-probe
```

같은 구성 SHA-256·battleId·합의 seed, 각 VM의 공개 미션 `LAN`·localOwner·sessionId·초기 RNG 표본을 검사한다. 패키지는 첫 tick에 `selectPriest()`를 요청하며 입력 차단일 때만 다시 시도한다. `queued` 결과와 별도로 실제 선택 SID가 소유 사제 객체/HP와 연결되는지 확인한다. 로그의 첫 RNG 표본은 Python의 독립 FNV-1a/xorshift32 계산과 대조한다. 두 참가자의 localOwner/선택/시각이 다르므로 전체 snapshot이 서로 같아야 한다고 요구하지 않는다.

`mod_diag`와 `mod_lan`은 전체 MCP 보고의 탭 구분 JSON 행이다. 앞 행은 마지막 실행 경계의 snapshot·active/sessionId/seed를 복사하며 새 World/VM 관측을 시작하지 않는다. 뒤 행은 고정 구성·seed 준비 여부·로컬 오류 ID·합의 실패를 읽는다. 카메라 전용 보고에는 이 행을 넣지 않는다. `result.json`의 `modProbe`와 각 참가자의 원래 로그/보고를 근거로 보존한다. 모드 없는 기준은 별도 새 실행에서 기존 봇 성공 조건과 VM0/활성 전투 구성 부재를 확인한다.

`--lobby-only`와 `--mod-probe`는 함께 쓰지 않는다. MOD 복구 관문은5b2c/5b3의 후속 작업이다. `--mod-probe --restart-peer`를 선택한 경우 Native Ready/월드/SP 외에도 같은 고정 구성/최초 seed와 재시작 VM을 반드시 요구하므로 VM0을 정상 복구로 통과시키지 않는다. 재시작은 기존 사용자/설치/복구 자료를 덮어 준비하지 않는다. 목록/버전/내용/신뢰 자료 불일치 행렬과 복구 손상/중도 교체는 전체5b3 관문에서 별도로 확인한다.

1415는 원본 simul 설정 읽기와 참가자별 fresh 포트를 복원했다. `raw_network_options`는 실제 bool/로컬 포트, `raw_network_target`은 Native 목적지·실제 TCP9 목적지 포트/IP를 보고한다. 로비와 게임에서 옵션을 대조하고 client는 host 목적지, host 내부9는 외부 TCP 없음(0)을 검사한다. `source=setup.cfg`는 현재 자료에 옵션 키가 없고 명시 override를 생략한 실행 조건을 뜻하며 구성 출처 계측 값은 아니다.

`mod_diag.clockHeldObservations`는 실제 Native 시각 역행 동안 MOD 공개 최대 관측 시각을 유지한 호출 수이며 역행 사건 수는 아니다. `nativeGameSeconds`와 공개 snapshot 시각을 읽어도 시계 관측/VM을 다시 실행하지 않는다. MOD가 생성되지 않은 모드 없음 보고에는 이 두 진단 필드가 없을 수 있다. 실제 첫 명시0 실패와 교정 후 기본1/명시0/off 및 단일 플레이 결과는 [1415 근거](../exe/cpp-mod-network-1415-20261130.md)에 구분했다.

서로 다른 로컬 포트의 기존 ID 복구는5b2c에서 광고 route 저장/선택을 연결할 때까지 완료로 세지 않는다. 원래 로그인은 수신 소켓의 ephemeral 주소로 명단을 갱신하고 복구는 자기 gamePort를 원격 목적지로 쓰므로 fresh 실행 성공만으로 복구를 보장하지 않는다.

복구 기반1416의 `lan_routes` 행은 현재 World가 보유한 subscriber/port 배열이며 자료가 없으면 null이다. 고정 값만 복사하므로 복구 후보·시계·소켓·VM을 다시 관측하지 않는다. 별도 파일 보존/새 프로세스 복원 성공 표식은 아니다. 창 없는 `cpppj/build/bin/Release/netstorm_lan_recovery_foundation_tests.exe`는 광고 경로/실제3자 로비·원문 후보 통지와 실제 CRT 저장 성공/부분 실패를 검사한다. `--list`/`--filter`를 지원하며 실제 게임을 시작하지 않는다. [기반 근거](../exe/cpp-lan-recovery-foundation-1416-20261130.md).

별도 자료 검증1417의 `cpppj/build/bin/Release/netstorm_lan_recovery_capsule_tests.exe`는8사례와 `--list`/`--filter`를 지원한다. `python -X utf8 tools/build_lan_recovery_capsule_vectors.py --check`는 독립 벡터4개의 바이트 동일성만 검사한다. 이 단계는 파일 거래/실제 재접속을 연결하지 않았으며 [형식/검사 근거](../exe/cpp-lan-recovery-capsule-1417-20261130.md)를 따른다.

열기 전 정책1418을 포함한 `netstorm_lan_recovery_foundation_tests.exe`는18사례다. guard 거절의 실제 open0/기존976B·복원 전역 보존·다음 허용·일반 예외/TLS·원문 조기 반환을 검사한다. 파일 거래에는 아직 연결하지 않았다. [1418 근거](../exe/cpp-lan-recovery-guard-1418-20261130.md).

실제 파일 거래1419/삭제1420의 `cpppj/build/bin/Release/netstorm_lan_recovery_store_tests.exe`는18사례와 `--list`/`--filter`를 지원한다. 실제 Native/Win32 파일 실패를 검사하며 게임은 실행하지 않는다. 게임의 저장/reader/Reset All 호출부는1420에서 연결했다. 원본 디스크 재시작27h와 같은 World의 State15 자체63h를 구별한다. [1419 근거](../exe/cpp-lan-recovery-store-1419-20261130.md)·[1420 결선/실제 복구](../exe/cpp-lan-recovery-wiring-1420-20261130.md).

1420부터 `--restart-peer`는 로그인 완료 직전의 끝DWORD1 저장을 복구 가능 저장으로 오인하지 않도록 Native976BYTE의 끝0·참여2명 이상을 읽기 전용으로 기다린 뒤 상대를 종료한다. 원본 완료 callback의 저장→로그인 기한0 순서와10초 정기 저장은 변경하지 않는다. 실제 `mod_recovery` 보고는 마지막 검증/저장 오류의 메모리 사본이며 파일/VM을 다시 관측하지 않는다.

`cpppj/build/bin/Release/netstorm_client_lan_recovery_tests.exe`는 실제 Client/검증 사본/현재 전투·강제 꺼짐·삭제/초기화의 창 없는11사례이며 `--list`/`--filter`를 지원한다. 실제 게임 검사는 위 `--restart-peer`와 `--mod-probe --restart-peer`를 각각 사용한다. 전체 불일치/생산/건설 행렬은5b3로 구분한다.

1421에서 `--mod-probe --produce-golem --extra-build --restart-peer`를 결합했다. MOD가 미리 사제를 선택했다면 실제 메뉴/선택 보고를 보고 첫 우클릭의 선택 해제와 두 번째 메뉴 열기를 구별한다. `--mod-probe --takeover`는 최초 구성/seed/같은 VM 세션도 검사한다. `--restart-peer`의 정상 종료 자료에는 `restart-state.dat`와 존재할 때 `restart-state.dat.lan`을 함께 보존한다. **전체5b3는 미완료**이며 off·simul=0 재시작에서 실제 다리 수명/금 간 표시 차이가 발견됐다. [결과·최초 실패·남은 관문](../exe/cpp-mod-tcp-positive-1421-20261130.md).

1422~1423에서 그 다리 차이가 원본과 같은 host 후속 감소임을 관측하고, 유실 없는 원문→수신/Pop→정상 감소 사슬만 분리하는 비교기를 연결했다. 위 생산/건설/재시작 명령에 `--trace-bridge-recovery`를 붙이면 실제 SID 한 개의 증거를 요구하며 다른 공유 상태/SP 비교는 유지한다. MOD 기본simul=1/off 명시0의 생산·건설·복구와 두 서버 인수를 같은 제품1422로 재검증해 **5b3a를 완료**했다(10프로세스·정상8개 종료0/장애 host2개 강제 종료1). 전체5b3b/c·배포는 남아 있다. [사용법/범위](cpp-bridge-recovery-observation-guide.md)·[1423 검증](../exe/cpp-mod-tcp-proof-1423-20261130.md).

1425의 별도 `tools/cpp_mod_mismatch_lobby.py`는 WB가 검증한 실제 네 패키지/신뢰 자료 차이로 로비 거부·Cancel 후 보존·같은 host의 정상 상대 시작을 검사한다. 기본 봇의 단일 main.js 준비도 검증한 변형 ID/원문을 받을 수 있으며 기본 fixture 바이트/기존 호출은 유지한다. 새 실행 폴더의 API만 다른 runtime 사례도 포함한다. [사용법/입력 차이](cpp-mod-mismatch-lobby-guide.md)·[실제 네 사례/12종료0](../exe/cpp-mod-mismatch-lobby-1425-20261130.md). 기존 ID 복구의 게임 TCP 네 불일치는 별도 미완료다.
