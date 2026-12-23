# E2965 메타 검색 경로의 cpppj ↔ elecpj 교차 (EL-9-38·39, 2026-12-23)

## 결론

cpppj 로컬 서버 `R.exe`(현재 Release, CP-UDPREUSE 포함)와 elecpj Client, elecpj 내장 서버와 cpppj `Netstorm.exe` Client가 **메타 경로(로컬 서버 UDP 검색 → TCP 로그인 → 메타 진입)** 로 서로 만난다. 두 방향 모두 서버 선기동과 Client 선기동(검색 소켓이 먼저 UDP를 잡은 상태에서 서버가 bind) 순서를 확인했다. 검색·입장은 차이 없이 성공했고, **메타 링 전투 Start는 이 단위에서 하지 않았다**(새 항목 EL-9-88로 분리).

그 과정에서 **cpppj 쪽 결함 하나**를 찾았다: Client가 검색에 실패해 스스로 `R.exe`를 띄우는 launch 경로(State37→38)에서 CPP Client 자신은 "Challenge Server connected. Awaiting login reply."(State27)에서 더 나아가지 못한다. CPP 단독 `tools/cpp_root_discovery.py --mode launch`로도 재현되며(E1447 때는 통과), 같은 R.exe에 elecpj Client는 로그인·메타 진입에 성공한다. CP 인계 [0.12](../LEFT_JOBS.md#lan-udp-reuse)에 CP-UDPREUSE-3으로 등록했다.

## 도구

`elecpj/tools/smoke-meta-cpp-cross.mjs <새 결과 폴더>` — `CROSS_CASE`로 사례를 고른다. 게임 자료는 `originals`를 결과 폴더 안에 복사해 쓰고(원본은 읽기만), 포트는 `CROSS_BASE_PORT`(기본 18760, 검색 UDP는 +1)다. elecpj의 State 전환은 같은 프레임에 지나가는 State를 놓치지 않도록 제품 사용자 로그(`logs/*.log`의 `State N`)에서 읽고, CPP는 `tracelevel=29` stderr의 `State N`을 읽는다. 양끝 TCP는 `netstat -ano`의 ESTABLISHED 쌍(서로의 local/remote 일치)으로 판정한다. 실제 창을 띄우므로 AGENTS 실행 확인 규칙을 따른다(이 PC는 예외 호스트).

| 사례 | 의미 |
| --- | --- |
| `cpp-server-first` | CPP `R.exe lan` 선기동 → elecpj 검색 (EL-9-38 서버 선기동) |
| `elec-search-first` | elecpj 검색 시작(UDP 선점) → CPP `R.exe` 기동 (EL-9-38 Client 선기동) |
| `elec-server-first` | elecpj가 검색 만료 뒤 내장 서버(37·38)가 되어 메타 진입 → CPP Client 검색 (EL-9-39 서버 선기동) |
| `cpp-search-first` | elecpj 검색 시작, 약 1초 뒤 CPP 검색 시작. 원본 규칙대로 **토큰이 작은 쪽이 서버**가 되고 큰 쪽은 상대 검색 패킷을 받으면 만료를 +12초 늘린다(`local-server-discovery.js` 수신 분기). 어느 쪽이 서버가 되든 다른 쪽이 그 서버를 찾아야 한다 (EL-9-39 Client 선기동) |

## 결과 (`extracted/meta-cpp-cross-N`, Git 제외)

| N | 사례 | 결과 | State(elecpj / CPP) |
| --- | --- | --- | --- |
| 2 | cpp-server-first | 통과: elecpj 36 발견·메타 33, 자기 이름 표시, elecpj↔R.exe TCP 양끝 일치 | 19·34·35·36·26·27·28·29·33 / — |
| 3 | elec-search-first | 통과: elecpj UDP 18761 선점 뒤 R.exe bind·발견, 위와 같음 | 같음 / — |
| 5 | elec-server-first | 통과: elecpj 내장 서버, CPP 36 발견·메타 33, elecpj 메타 참가자에 `CppMeta`, TCP 양끝 일치 | 19·34·35·37·38·26·27·28·29·33 / 34·35·36·26·27·28·29·33 |
| 8·9 | cpp-search-first | 통과(서버=CPP): CPP가 37·38로 자기 R.exe를 띄우고 elecpj가 그 R.exe를 발견(36)·메타 33, TCP 양끝 일치. CPP 자신은 27에서 멈춤(위 CPP 결함) | 19·34·35·36·…·33 / 34·35·37·38·26·27 |
| 10 | cpp-search-first | 통과(서버=elecpj, elecpj 토큰 `0x6b7a22db`): elecpj 37·38, CPP 36 발견·메타 33, 참가자 `CppMeta`, TCP 양끝 일치 | 19·34·35·37·38·…·33 / 34·35·36·26·27·28·29·33 |

모든 통과 회차에서 elecpj 페이지 오류·외부 접속 0, 종료 뒤 남은 18760/18761 소켓 0이다.

**실패·교정 회차(성공으로 합산하지 않음).** 1: 30ms 화면 표본이 34·26·29를 놓쳐 단언 실패 → 사용자 로그로 State를 읽게 고침. 4: CPP와 elecpj가 같은 게임 포트 6799를 들어 CPP가 `LAN listen 실패 (Winsock 10048)`로 종료 → CPP 게임 포트를 6999로 분리(시험 설정 문제). 6·7: CPP 검색을 먼저 건 설계에서 CPP가 서버가 되는 결과만 보고 "elecpj 내장 서버" 단언이 실패 → 토큰 규칙에 맞춰 판정을 고침. 7에서 CPP가 띄운 R.exe가 남아 도구가 CPP 자손 프로세스도 정리하도록 고쳤다.

**CPP launch 모드 대조.** `tools/cpp_root_discovery.py`를 현재 Release로 다시 돌렸다: `--mode launch`는 원본 사본(`extracted/cpp-root-launch-2965`)과 E1447 게임 폴더(`extracted/cpp-root-launch-2965b`) 모두 34·35·37·38·26·27에서 멈춤(TCP 양끝은 성립, 650프레임 화면 "Awaiting login reply"), `--mode prestarted`(`extracted/cpp-root-pre-2965`)는 34·35·36·26·27·28·29·33 통과.

## 남은 것

- **EL-9-88(새 항목)**: 메타 링 전투 Start 교차 — 같은 메타 서버의 cpppj·elecpj가 같은 링에 앉아 전투를 시작하는 장면. elecpj끼리의 메타 전투 Start 실제 창도 아직 없다.
- 실제 두 PC의 메타 검색은 UV-5(사용자 확인)다.
- CPP launch 경로 멈춤은 CP-UDPREUSE-3(cpppj 담당).
