# E2957 cpppj ↔ elecpj 11.01 LAN 대기실 교차 (2026-12-23)

dotnetpj ↔ elecpj 교차(E2952~E2955)에 이어, 같은 한 PC 방식으로 cpppj 제품 실행본과 elecpj를 11.01 LAN 대기실(Host/Join)로 직접 붙였다.

## 실행

- cpppj 개발 빌드 `cpppj/build/bin/Release/Netstorm.exe`(2026-12-21, 제품 1546 소스), 게임 자료 `originals`, `--mcp` 입력, 격리 사용자 루트. 조작은 기존 `tools/cpp_lan_opponent.py`의 `Peer.prepare`(Multiplayer → 이름 → Connect → Host/Join)를 쓰는 임시 보조 스크립트 `extracted/cpp_lan_side.py`.
- elecpj 개발 실행(현재 소스 빌드), 실제 메뉴 클릭. 임시 스크립트 `extracted/cross-dn-elec.mjs`의 `CROSS_ROLE=elec-host-cpp|cpp-host`(Git 제외).
- 세 포트(대기실·elecpj 게임·cpppj 게임)는 서로 다르다.

## 결과

| 방향 | 대기실 | 전투 시작 | 종료 |
| --- | --- | --- | --- |
| elecpj 호스트 ← cpppj 참가자 | elecpj 명단 2명(`Host`·`OpponentBot 127.0.0.1:<cpppj 게임 포트>`) | elecpj phase14·Ready, cpppj 로그인14·PlayerKnown | cpppj 종료 0, elecpj 정상 종료·오류 0 |
| cpppj 호스트 ← elecpj 참가자 | elecpj 명단 2명 | elecpj phase14·Ready, cpppj 로그인14·PlayerKnown | 같음 |

[화면](elecpj-cpp-lan-cross-2957.png) — 위: elecpj 호스트(왼쪽)·cpppj 참가자, 아래: cpppj 호스트(왼쪽)·elecpj 참가자.

## 시험 조건에서 배운 것

처음 실행에서는 cpppj 참가자가 호스트 게임 포트로 접속하지 못하고(`연결 진단 1039:0` 반복) 메인 메뉴로 돌아왔다. 시험 스크립트가 elecpj의 `gameServerPort`를 설정에만 쓰고 Client 해석(`_interpretClientStateOptions`)을 하지 않아, elecpj가 대기실 봉투에 기본 게임 포트를 광고했기 때문이다(기존 두 창 도구는 해석까지 한다). 해석을 넣자 두 방향 모두 통과했다. DN 교차(E2952~E2955)는 DN이 한 PC 시험 옵션 `--test-peer-port`로 상대 포트를 직접 주어 이 차이가 가려졌다 — 그 결과도 유효하다(DN이 실제로 붙은 포트가 elecpj가 듣는 포트였다). 제품 결함은 아니다.

## 범위

- [EL-9-38·39](../LEFT_JOBS.webpj.md#el-9g)는 R.exe 로컬 서버 선기동/Client 선기동의 **검색(UDP)** 경로 교차라 이 대기실 교차와 다르다. 그 항목은 남는다.
- 전투 안 건설·채팅·인수·재접속의 cpppj 교차는 하지 않았다(같은 입력 재생 E2895~E2945가 세 역할 장면을 대조한다).
