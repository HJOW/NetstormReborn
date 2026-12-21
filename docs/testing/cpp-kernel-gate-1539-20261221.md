# 1539 — Kernel 검사의 실제 로그인 전 데모 게이트 연결

2026-12-21 HJOW-Athlon, 마지막 디컴파일 PC도 HJOW-Athlon이다. **CP-REG-7 최초31사례를 현행 주 검사에서 재확인하고 Kernel15사례를 검사 장치 연결 순서로 판정·교정했다.** 제품1529/11.01은 유지한다. [전후31이름과 실제 결과](cpp-kernel-gate-1539-20261221-results.json)

## 원인과 교정

RunProtectedKernelFrames는 ConnectedServices의 현재 missionOutcome.demo 조회가 참조하는 StartExternal.gate를 실제 로그인 뒤 Effects(gate)에서 연결했다. 로그인도 현재 데모 값을 읽으므로15건 모두 `보호Start의현재데모게이트미연결`로 원래 프레임 검사 전에 중단됐다.

같은 MissionFrameGateState와 기존 demo 입력을 Session 생성/LoadLocalConnection 전에 준비하고 외부 장치가 그 주소를 빌리게 했다. 실제 로그인·Start·Kernel은 그대로 사용한다. 항상0 반환·결과 주입·미연결 보호 검사 완화는 없다. 다른 미션 검사나 제품 서비스를 바꾸지 않았다.

원래15개 검사는 각각400회 실제 PumpLocalConnection/RunFrame을 실행한다. GameClock의25ms 명시 입력으로 초기10초를 진행하고, 로컬 AI 존재는 데모 여부와 대조한다. Tutorial6/GuardMyBack은 현재 펜스 표식 끝점과 포스필드 프레임을 확인하며 최종 깊이0·started1 단언도 유지했다. 실제 완료 로그를15이름 모두에서 대조했다.

## 결과와 남은 항목

| 범위 | 수정 전 | 수정 후 |
| --- | --- | --- |
| CP-REG-7 최초31고유 이름 | 31실패 | Kernel15통과·16실패 |
| Kernel15고유 이름 | 같은 데모 게이트 미연결 | 원래400프레임/AI/현재 상태 단언 통과 |
| 나머지16고유 이름 | 실패 | 같은 실패 체크 유지 |

주 검사 --filter는 부분 이름이다. DissolvedAlliance 필터는 Campaign/데모 두 사례에 걸려 단계마다 실제32사례를 실행했다. 중복1건을 새 완료로 세지 않았고 결과 JSON에 기대/실제 선택 이름을 모두 기록했다. 모두 정상적으로 사례 끝까지 반환했으며 비정상 종료는 없었다. 기본 CTest 전체는 이번에 실행하지 않았고1514의5,484사례·77실패/237체크는 역사 기준으로 유지한다.

남은16은 공유 Session 수명/Template4·패킷3·Storage2·기타7이다. 각각 제품 결함/검사 입력·장치/옛 기대를 계속 판정한다. CP-REG-2/3의 마감을 CP-REG-7 전체 통과로 확대하지 않는다.

```powershell
cmake --build cpppj/build --config Release --target netstorm_tests --parallel 4
cpppj/build/bin/Release/netstorm_tests.exe --list
cpppj/build/bin/Release/netstorm_tests.exe --filter CampaignKernelFrames_
```

기존 배포 제외 콘솔 검사 대상의 --list는 등록 이름, --filter는 부분 이름 선택이다. 격리 NETSTORM_USER_DATA를 사용한 창 없는 초기10초 부품 검사다. 실제 GUI/TCP·특정 적 공격/포획/희생·시나리오 승리 검증을 추가하지 않았다. AI 비용/생산 보류는 유지한다.

보호2,817파일·실제 사용자 저장 폴더·이관 ZIP6개·직전1538 근거·제품 해시 불변을 대조했다. 원시 196항목은 Git 제외 `extracted/evidence/cpppj/cpp-kernel-gate-1539-20261221-evidence.zip`(117,105바이트, SHA-256 `ba004085df13ae49d7b0a67f93f124b3e05c34d27c3ab7556e72e7060d1cc10b`)에 보존한다. Git에는 검사 소스와 텍스트만 반영한다. 다음은1540 공유 수명4건이다.
