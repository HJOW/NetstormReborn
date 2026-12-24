# 두 참가자 LAN 희생·랭크 보상 — CP1565

2026-12-24 HJOW-Athlon, 마지막 정밀 디컴파일 PC도 HJOW-Athlon이다. **CM-DAIS-MP-1을 마감한다.** 1564의 후반 결선을 실제 R/Node 메타에서 시작한 두 CPP Client의 준비된 희생 흐름으로 확인했다. **3차 목표 전체는 아직 미완료**이며 유효 메시지12~15 감사(CP-MPMSG-1), 현행 전체 회귀와 최종 ZIP이 남는다. [결과 JSON](cpp-lan-sacrifice-1565-20261224-results.json)

## 실제 결과

R32980과 Node33180의 두 게임 모두 실제 시작 타이머 종료/복구 허용/활동 수신을 확인한 뒤 시험 상태를 준비했다. 주최 owner2·상대8, 기존 실제 사제 WORD8과 제단 WORD8을 유지했다. 실제 7Eh 공유 예약 수신과 Dais 최종 삭제가 양쪽의 기존 FinishSacrifice를 실행했다.

- 주최자의 내부 rank0→1과 실제 New Rank Achieved/표시 Rank2를 확인하고 일반 OK 입력으로 닫았다.
- 상대에게 실제 종류17 Warning `Your priest has been sacrificed by ~rDirectHost`가 표시됐다. 같은 serial을 여러 프레임에서 관측한 것이며 여러 번 생성됐다고 합산하지 않는다. 현재 Tell 섹션도 MultiplayerPriestDead다. 원문 tell.english에서 이 섹션은 별도 HTML창 없이 inline Warning을 생성한다.
- 두 실행의 주최 현재 Core·디스크 Fort·976BYTE !state.dat의 owner2 Core는 모두 `01000000010010000000`이다. 실제 기술 재구성 뒤 랭크를 저장하는 snapshot/복구 경계도 통과했다. 같은 프로필 재실행을 새로 검사한 결과는 아니다.
- Client4개 정상 종료0·Node 정상 stop/종료0·보호 해시 불변이다. 실제 자연 포획/공격/승리·실물 LAN/WAN은 사용자 확인 범위를 유지한다.

## 시험 준비와 진단

CLI UI-script 전용 `test-prepare-lan-sacrifice rank`는 현재 작업 루트 extracted 안의 NETSTORM_USER_DATA, 실제 LAN 서버/boss·전투14·시작 완료·정확히 한 상대를 요구한다. MCP나 일반 메뉴에서 제공하지 않는다. 실제 factory/owner/Pop이 Dais와 자동 제단을 만들고, 기존 contained 생성/부착으로 포획 사제158·보상93을 준비한다. 기존 지도 사제는 이 준비 상태의 원래 몸체로 반납하고, 제단M/DaisK의 최종 구간과 실제 공유 Regular24를 예약한다. 피해나 공격 명령을 실행하는 자동 플레이가 아니다.

공유 Regular는 기본 로컬 예약이므로 준비한 현재 객체의 원래 재동기화 writer를 사용한다. 전송 문맥의 사본에서 일시 허용을 지정해 기존7Eh/28BYTE 상태를 작성하고 현재 Native 방송으로 전달한다. 전역 허용 값·준비 승인·시작/완료 판정·ACK를 작성하지 않는다. 실제 수신기가 현존 예약 상태로 상대의 Regular를 구성한다. 원문 수신/타이머/삭제 몸체와 wire/fort 형식은 그대로다.

읽기 전용 `raw_tell_current`는 현재 Tell 조회 이름이다. 원문은 실패한 조회도 이름을 저장하므로 이 값 하나를 성공으로 판단하지 않는다. 최종 관문은 실제 Warning 내용·7Eh 수신·양끝 종료·랭크/저장을 함께 요구한다.

처음 두 실행은 **게임 완료 안내 kind10을 WarningMessages 공장의 오래된 허용 목록이 차단**해 양쪽 종료1이었다. MessageGump 본문에는 이미6/8/10이 복원돼 있었다. 공장은 같은 실제 생성자의 지원 종류/판본 검사를 사용하도록 바꾸고, 실제 Board 공장에서6/8/10의 문구/기한/음향·수명·미지원19의 반납을 검사했다.

중간 시험 준비에는 중복 제단, 상대의 공유24 누락, 재동기화 허용 문맥 누락이 있었다. 랭크만 관측되거나 양쪽 종료0이어도 관문 실패로 남겼다. 임시 체인 진단은 송신 쪽61/24와 상대의 로컬46/21만 존재함을 구별했고, 최종 제품에서 제거했다. 실패 원시는 모두 보존한다.

## 집중 검사와 사용법

Release 게임/R 및 관련 집중 빌드 종료0. 메뉴/Session256·선택/실제 Warning76·Dais24, 합계 **356/356·실패 체크0**이다. 최종 전체 CTest를 새로 실행한 기록은 아니다.

```powershell
python -X utf8 tools/cpp_direct_server_probe.py --output extracted/my-new-sacrifice --mode root --port 32980 --sacrifice
python -X utf8 tools/cpp_direct_server_probe.py --output extracted/my-new-node-sacrifice --mode node --port 33180 --sacrifice
```

각 출력은 새 폴더이며 자기 서버/Client만 소유한다. 포트 충돌은 기존 최대3회 정책을 쓰고 다른 세션 프로세스를 종료하지 않는다. !state.dat·Fort도 이 폴더 아래에만 작성한다. 실행 후 코드/문서/결과 JSON만 Git에 기록하고 원시 사진/보고/로그는 `extracted/evidence/cpppj/dais-lan-1565-*`에 보존했다. 원본·fixture·AGENTS 변경/재디컴파일은 없다.

`netstorm_menu_session_tests.exe`·`netstorm_selection_key_input_tests.exe`·`netstorm_dais_multiplayer_tests.exe`는 게임 배포판에 넣지 않는 콘솔 검사다. 인수 없음은 각 전체, `--list`는 목록, `--filter <부분 이름>`은 해당 사례다.

제품 Netstorm.exe SHA-256 `8515cd1ca4deffd95f8bd3ff47e13c2f670c9f1bc1f66f31d6568033f04f9675`, R.exe `edb31e20e2a0a6e2fcc38bd5bb21b1f5d02ec019729dccac45261acdf94b2898`다. 최신 배포 ZIP1557은 새 제품을 담지 않았다. 다음1566은 CP-MPMSG-1이다.
