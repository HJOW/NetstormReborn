# CP1568 최신 배포판·3차 구현 마감

제품1566/11.01의 새 ZIP **2,138항목 전수·압축 해제·최종 실제 Client18회 정상 종료·실행 뒤 설치 파일 불변**을 확인했다. 현행 기본 전체 회귀는1567의 **5,531/5,531·실패 체크0·종료0**이다. [3차 최종 감사](cpp-stage3-audit-1568-20261224.md)의 구현/자동 검증/배포 범위를 마감한다.

| 항목 | 최종 결과 |
| --- | --- |
| ZIP | `extracted/cpp-final-package-1568/NetstormReborn-11.01-cpppj-1568.zip` |
| 크기/SHA-256 | 210,142,763바이트 / `768c69831f17b334b8dbda339ee1d2d8ba9b28ab4bc893c466808148d61ccb67` |
| 전수 검사 | 원천2,128·생성7·런타임3. 불일치/미대응/필수 누락/금지 파일/EXE 글꼴 내장0 |
| 해제·설치 | 2,138파일·254,531,973바이트 일치. 실제 실행 뒤 추가/삭제/내용 변경0 |
| CLI | 도움말 종료0·QuickJS6/6 PASS |
| 표시 | 영어·한국어·일본어·독일어·프랑스어·스페인어의 팁/기술지원/F1 도움말,6회 종료0 |
| 생산 | 스톤 타워300/썬 디스크 발사기200 SP의 부족/일치/1 SP 초과,6회 종료0 |
| MOD | session-observer·hello-observer의 실제 Tutorial2 진입/3게임초 이상, 각 guest 생성/등록/시작1회·종료0 |
| 멀티플레이 | ZIP의 R(명시 원격 수락1)·Node 각 두 CPP Client. 양끝 시작 타이머0/복구 허용1/64h 수신·준비한 희생·사망 Warning·rank0→1/NewRank·7Eh 수신·Client4개 종료0 |
| 저장 | 두 서버 모두 Fort Core와976BYTE 복구 Core `01000000010010000000` 일치 |
| 보호 | originals/originalCD·기존 fixture·AGENTS 불변. 모든 실제 실행은 extracted 하위 별도 NETSTORM_USER_DATA 사용 |

제품 Netstorm.exe SHA-256은 `a4d1ceda97f3b534a8af701d408a11072bf8308d59d04a29a297f4d73a320c4a`, R.exe는 `dfec0d4a6c4efb19c38868acce62ab6e983bbe2b0d2f392ef75184b66f14d3a8`이다.1566 빌드 뒤 제품 코드는 변경하지 않았다. 패키지는 `package-cpppj.ps1 -NoBuild`로 만들었고 BUILD_INFO의 포장 당시 저장소 HEAD f92f26894·두 실행 파일 해시를 실제 ZIP과 대조했다. CPP 제품 소스 커밋938918a19와 병행 타 판본 커밋이 포함된 저장소 HEAD를 구별한다. 이후1567은 검사 장치/결과 변경이다. 최신 공통 번역 자산을 포함하고 개인 MyOnlineGame.fort 제외 정책을 유지한다.

첫 멀티 준비4회는 실패로 보존했다. 고정 화면 좌표가 현재 카메라에서 링의 빈 공간을 누르거나, 늦게 적재된 상대의 준비 전에 주최가 시작 입력을 보냈다. 이 실행의 host 종료1/bot 종료0을 최종 성공에 합산하지 않는다. `cpp_direct_server_probe.py --exe/--game --native-ring-input`으로 배포본을 지정하고, 링7 좌석0/1 클릭이 원래 게시하는 `ChalSailJoinBattle` 일반 입력 큐를 사용했다. 상대 적재/준비를 위해 시작 이후 계획을1,400프레임 늦춘 최종 R/Node 실행은 모두 통과했다. Ready/Start는 실제 단추 클릭이며 서버 응답/권한/ACK·상태·게임 시각을 합성하지 않았다. 실패/최종 원시는 같은 결과 폴더의 별도 하위 경로에 남긴다.

현재/마지막 디컴파일 PC는 HJOW-Athlon이며 원문 변경·재디컴파일은 없다. 실물 LAN/WAN/P2P 라우터·자연 포획/희생/승리·물리 환경의 사용자 확인은 유지한다. dotnetpj/webpj 인계 문서는 수정하지 않았고 이식 사항은 [CPP 종료 전달 목록](../../LEFT_JOBS.md#cpp-end-handoff)에 기록했다. 로컬 커밋만 만들며 push하지 않는다.

[결과 JSON](cpp-final-package-1568-20261224-results.json). ZIP/로그/화면 원시는 Git 제외 `extracted/cpp-final-package-1568/`에 보존한다. 다음 CPP1569는 추가 지시용이다.
