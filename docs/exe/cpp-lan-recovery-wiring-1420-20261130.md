# CPP1420 LAN 기존 ID 복구 결선

2026-11-30 · 작업/마지막 디컴파일 PC **HJOW-Athlon**. 기존 10.78 디컴파일 소스를 읽었으며 재디컴파일·원문 변경은 없다. CP-MOD-5b2c3 완료 기록이다. 전체 TCP 행렬5b3·배포5c와 이후 DN 계획/한영 MOD 제작 문서는 남아 있다.

## 구현 범위

- `ClientLanRecovery`가 Client별 `LanRecoveryStore`와 마지막 검증 사본을 소유한다. 실제 `MakeCampaignClientServices`가 Session별 lease를 만들고 같은 writer 장치를 일반 로그인/재접속에 공유한다. LAN 전투는 정리 뒤 불변 원문·전투 ID·광고 포트 공급자를 결선한다. 활성 MOD의 seed/문맥이 없으면 Native 열기 전 거절하며 일반 저장으로 우회하지 않는다.
- `ReadClientSavedStateImage`는 검증된976BYTE를 고정해 기존 `o::ReadSavedState`에 공급한다. 다시 파일을 열거나 존재를 확인하지 않는다. 구조 검사는 Client 접근보다 먼저 하며, 정상 reader의 경로 Format·Device 조회에 따른 두 파일명 버퍼 갱신은 원래 위치에서 보존한다. Native Player/Core/이전 이름/복원 전역·부호 있는 저장 시각·정상0 반환·미사용 저장 SP 동작을 유지한다.
- 시작/자동 복구는 기록 SHA·현재 신뢰 자료·guest AST·정규 원문/구성·현재 전투를 Native 반영 전에 검증한다. 같은 프로세스의 빈 MOD 전투도 ID/광고 포트와 활성 유무를 비교한다. 강제 꺼짐·고정 시각은 활성 복구의 신뢰 자료 로드보다 먼저 거절한다. 현재 설치/활성 목록을 복구 자료 대신 쓰거나 복구 원문을 재설치하지 않는다.
- 새 프로세스는 원래27h로 살아 있는 기존 상대에게 복구한다. Native World가 없는 cold 자기 서버 인수는 빈/활성 MOD 모두 거절한다. 같은 World의 정상 State15/63h 인수와 광고 포트 교정은 유지한다. 복구 MOD VM은 저장 seed만으로 시작하지 않고 live 입장 합의와 Native Ready를 기다린다. Native RNG를 새 값으로 설정하지 않는다.
- 오류 중지 ID는 같은 Native checkpoint의 metadata만 갱신한다. 이전 sessionEnd의 추가 오류를 정리 뒤 새 로컬 VM에도 합친다. 새 VM/사건 sequence/RNG로 시작하며 JS heap·이미 제출된 입력을 직렬화하지 않는다.
- 실제 World 정리/종료/초기화는 MOD 종료 사건 뒤 lease를 닫는다. Native 삭제/Reset All은 같은 OS 거래 잠금 안에서 명시 metadata도 삭제한다. Native 삭제 실패는 완료 자료를 유지하고 callback의 반환값/errno/DOS/LastError를 잠금 반납 뒤 복원한다. 닫힌 이전 writer는 파일을 되살리지 못한다.
- 검증 거절은 Native poll이 끝난 공통 Tick에서 여섯 언어의 복구 실패 창으로 전달한다. 이미 꺼낸 명령은 유지한다. MCP `mod_recovery`는 마지막 메모리 진단만 조회한다.

## 검토에서 보완한 경계

실제 실행 전 정적 검토에서 한국어 번호7, 고정 시각의 강제 비활성 정책, 빈 MOD를 포함한 cold 인수 차단, 빈 MOD 현재 전투 검사, 검증 사본 reader의 파일명 버퍼 효과, World 없는 부팅 거절 안내를 보완했다. 첫 빌드는 성공했으며 startup 안내를 공통 Tick으로 옮긴 뒤 두 번째 빌드도 성공했다.

## 검증

- 첫 집중83/83: 실제 Client/이미지11·거래18·기반18·자료8·입장22·Reset All6. 실제 파일 교체/삭제 뒤 사본 유지, 잘못된 입력의 Player/전역/파일명 버퍼 불변, 현재 빈/활성 전투 불일치, 강제 꺼짐/고정 시각, 로컬 오류 합집합, 종료/삭제/초기화 후 재생성 차단을 포함한다. Native 삭제 실패의 기록 유지/TLS와 잠금 중 callback 미진입도 확인했다.
- 두 번째 빌드 뒤 Client/이미지11/11을 다시 통과했다. 독립 capsule 벡터4개도 바이트 동일성을 유지했다. 최종 EXE SHA256은 `2b540d4f85c371bf04c536f726926e6af6640b9dd4fa23410bf0db3e7d70b891`이다.
- 실제 TCP off/MOD 각각 host·이전 상대·재시작 상대 세 프로세스가 모두 종료0이다. 원본 기본 simulconnect=1과 서로 다른 로컬16799/16801·호스트 목표16799를 유지했다. off 공유6,778/파생52, MOD 공유7,041/파생50과8개 SP가 양쪽에서 일치했다. MOD는 최초 전투 ID1802341940·seed104120512·구성 해시를 유지했고 새 상대/호스트의 VM1을 확인했다. 새 상대가 실제 사제 선택 입력을 수행했으며 VM0으로 통과시키지 않았다.
- 기록 SHA 손상과 Native digest 불일치의 별도 부팅 두 프로세스는 실제 복구 거절 창·VM0·외부 TCP9 목표0을 확인하고 종료0이다. 실패 원인은 각각 MCP의 cached 진단과 로그에 남았다.
- 실제 네 사용자 저장의 완료 기록/내부 capsule SHA·Native976B digest 결합을 다시 대조했다(off323B/자료219B·MOD3,481B/자료3,377B). 보호3,232파일·실행 자료1,393파일 불변이다. [기계 판독 결과](../../cpppj/lan-recovery-wiring-1420.json)와 `extracted/cpp-mod-recovery-1420/`의 로그/보고/화면·첫 실패를 보존한다.

첫 실제 off 재시작은 질문 대기에서 실패했다(세 종료0). 저장 자료/구성 검증은 성공했고 준비 사본도 있었지만 Native976BYTE의 끝 DWORD가1이었다. 원본 로그인 완료는 저장→`loginEnd=0` 순서(`RawMissionLoginTimer.cpp:183~184`)여서, 빠른 봇 종료가 다음10초 정기 저장보다 먼저 실행됐다. 게임의 원본 순서는 유지하고 봇이 실제 파일의 끝0/참여2명을 읽기 전용으로 기다린 뒤 종료하도록 보완했다. 실패 원시 자료는 `off-restart/`에 남긴다.

원본 근거·파일 거래 한계는 [1419](cpp-lan-recovery-store-1419-20261130.md), 별도 원문 검증은 [1417](cpp-lan-recovery-capsule-1417-20261130.md), 전체 후속은 [모딩 계획](cpp-modding-plan-20261129.md)을 따른다.
