# 1534 — 다이스·윈드 타워 검사의 원시 저장 입력과 전송 연결

2026-12-21 HJOW-Athlon, 마지막 디컴파일 PC도 HJOW-Athlon이다. **CP-REG-2의2사례를 검사 입력/실제 전송 준비 누락으로 판정·교정했다.** 제품1529/11.01과 패킷·저장 형식은 유지한다. [전후 결과와 남은 이름](cpp-saved-inputs-1534-20261221-results.json)

## 원인과 교정

다이스와 윈드 타워 모두 Fort의 파싱 보조 객체만 수정해 현재 로더가 읽는 원시 저장 stream에는 준비 입력이 없었다. 기존 `ReadySectionScanner`가 요청받을 때 실제 일반 객체 범위도 수집하게 했다. 다이스 검사는 Terr의 첫 소유자1 거주 구역89 레코드 하나를 다이스165로 바꾼다. 현재 TYPE의 저장 번호를 역변환하고 플래그/버전별 필드 폭으로 초기 상태를 기록한 뒤 재파싱 성공 시 검사 사본만 교체한다. 청크 개수·배치·객체 순서와 선택 범위 밖 바이트는 유지한다. 검사에서도 바뀐 섹션이 Terr 하나뿐인지 추가 확인한다.

다이스는 원래 단언 그대로 실제 로더의 첫 Pop에서 다이스/제단을 하나씩 생성하고 현재 Player의 두 등록 값·제단 owner1/Regular21·같은 좌표·정리 깊이0을 확인했다.

윈드 타워는 기존 `AddReadyConstructionInput`으로 실제 저장 stream에 준비142 부품을 넣고, 기존 `UseWorldTestLogin`으로 실제 로컬 로그인 전송을 연결했다. 이전의 `실제 로컬 전송 없는 mutable Chat 송신` 예외를 보호 검사 완화 없이 해소했다. 실제 UserInput 우클릭0/2/4/6·25BYTE 요청·29BYTE 서버 배치·실제 Builder/완공·코드L/M/N/O와 각4면 방어 총16판정을 유지해 모두 통과했다.

## 결과와 사용법

직전1533 완료 기록의 같은3실패/3체크를 수정 전 기준으로 사용했다. 수정 후 개별 실행은2통과·1실패/1체크다. 두 공식 집중 전체도 실제 등록 수와 같은 남은 이름을 대조했다.

| 공식 집중 대상 | 현재 전체 결과 | 종료 코드 |
| --- | --- | --- |
| `netstorm_guide_release_tests` | 319사례: 318통과·1실패·1실패체크 | 1 |
| `netstorm_world_generation_tests` | 333사례: 332통과·1실패·1실패체크 | 1 |

CP-REG-2의 최초27사례는26마감·1남음이다. 남은 `CampaignForwardBattle_NaturalTempleAssault`는 현재 합법 배치와 신전 사격 가능 후보의 교집합이 없어 실패하며 별도 조사가 필요하다. 전체 집중은 계속 실패다. 1514의 기본 CTest 전체5,484사례·77실패/237체크는 이번에 재집계하지 않았다.

```powershell
cmake --build cpppj/build --config Release --target netstorm_world_generation_tests netstorm_guide_release_tests --parallel 4
cpppj/build/bin/Release/netstorm_world_generation_tests.exe --filter CampaignDais_SavedRecord
cpppj/build/bin/Release/netstorm_world_generation_tests.exe --filter CampaignWindTower_RightClick
cpppj/build/bin/Release/netstorm_world_generation_tests.exe
cpppj/build/bin/Release/netstorm_guide_release_tests.exe
```

기존 배포 제외 콘솔 대상의 `--list`는 등록 목록, `--filter <부분 이름>`은 선택 실행이다. 창 없는 부품 검사와 격리 NETSTORM_USER_DATA를 사용했다. 실제 GUI/TCP 상대·자연 공격/포획/희생/승리나 다른 판본 검증을 추가하지 않았다. AI 비용/생산 보류는 유지한다.

보호2,817파일·실제 사용자 저장 폴더·이관 ZIP6개·직전1533 근거·제품 해시가 불변이다. 원시17항목은 Git 제외 `extracted/evidence/cpppj/cpp-saved-inputs-1534-20261221-evidence.zip`(59,070바이트, SHA-256 `34f54b5db08bb444b299f9fe039e344872e1f032ad2520416e886415c5f008a0`)에 보존한다. Git에는 검사 소스와 텍스트만 반영한다.

다음은 전진 배치1사례다. CP-REG-3/7·공통 번역·최종 ZIP과 기존 보류·사용자 확인도 남는다.
