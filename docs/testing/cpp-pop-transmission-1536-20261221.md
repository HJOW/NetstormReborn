# 1536 — Pop 검사의 실제 송신 경계 관측 연결

2026-12-21 HJOW-Athlon, 마지막 디컴파일 PC도 HJOW-Athlon이다. **CP-REG-3의11사례를 검사 장치 미연결로 판정·교정했다.** 제품1529/11.01과 패킷·저장 형식은 유지한다. [전후 결과와 남은 이름](cpp-pop-transmission-1536-20261221-results.json)

## 원인과 교정

사제 월드9·프레임1·다이스1 검사가 실제 PATCH Pop의 송신 경계를 연결하지 않아 기존 HP·수명 등의 단언에 도달하기 전에 중단됐다. 기존 룬 검사1515와 같은 BindTransmission 관측 장치를 연결하고 실제 SID·플래그·슬롯 상태를 기록한다. 실제 Activate/Pop/PostPop/Factory/Kernel을 그대로 사용하며 상태 전이 성공값을 주입하지 않는다.

PATCH 송신은 서버 SID 15000 이상이고 flags8이 켜진 상태이며 flags50은 꺼져 있어야 한다. 관측 시점에 void4가 이미 해제됐는지도 확인한다. 사제 Pop은 같은 SID 송신을 postPop 전에 관측한다. CD의 독립 Pop은 이 송신 장치를 호출하지 않는다는 대조도 추가했다.

첫 실행에서는 기존 다이스 단언은 모두 통과했으나 새 단언이 다이스 SID5 송신까지 요구해 실패했다. RunSquidActivate의 클라이언트 SID5..14999 송신 생략 규칙을 대조해 다이스 미송신·서버 제단 송신을 각각 검증하도록 바로잡았다. 중간 실패를 근거에 보존했다. 기존 사제 HP·보호막·낙하·회복·이동·실제 수명, 표시 프레임/공간 해시1→3→1, 다이스 의식/파생 삭제와 장부 정리 단언은 유지했다.

## 검증과 남은 작업

| 실행 | 결과 | 종료 코드 |
| --- | --- | --- |
| 수정 전 CP-REG-3 최초19사례 개별 | 1통과·18실패·38실패체크 | 각 결과 JSON |
| 수정 후 같은19사례 개별 | 12통과·7실패·27실패체크 | 각 결과 JSON |
| 현재 netstorm_pop_context_tests 전체 | 1182사례: 1175통과·7실패·27실패체크 | 1 |

전체 Pop의 남은 이름과 개별7실패가 정확히 일치한다. CP-REG-3은 룬1515와 이번11건을 합쳐 최초19건 중12마감·7남음이다. 건설 데이터3건/23체크와 Factory 진단·Player Regular PID·패킷 미지원 기대·CD 그래프 결선4건/4체크를 다음 단위로 남긴다. CP-REG-7도 남으며1514 기본 CTest 전체5,484사례·77실패/237체크는 재집계하지 않았다.

```powershell
cmake --build cpppj/build --config Release --target netstorm_pop_context_tests --parallel 4
cpppj/build/bin/Release/netstorm_pop_context_tests.exe --list
cpppj/build/bin/Release/netstorm_pop_context_tests.exe --filter RawPriestWorldBindings_
cpppj/build/bin/Release/netstorm_pop_context_tests.exe
```

배포 제외 콘솔 검사 대상의 --list는 등록 목록, --filter는 부분 이름 선택이다. 창 없는 부품 검사에 격리 NETSTORM_USER_DATA를 사용했다. 실제 게임 GUI/TCP·자연 플레이 검증을 추가하지 않았고 AI 비용/생산 보류는 유지한다.

보호2,817파일·실제 사용자 저장 폴더·이관 ZIP6개·직전1535 근거·제품 해시 불변을 확인했다. 원시 74항목은 Git 제외 `extracted/evidence/cpppj/cpp-pop-transmission-1536-20261221-evidence.zip`(98,672바이트, SHA-256 `7aaae7624e22645ca23d4e16af9ea15a8df8bd89e24a0bfa5cd897280a3c4992`)에 보존한다. Git에는 검사 소스와 텍스트만 반영한다. 다음은1537 건설 데이터3사례 판정이다.
