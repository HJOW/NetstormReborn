# 1537 — 건설 데이터 검사의 원문 읽기·PID·부모0 계약 교정

2026-12-21 HJOW-Athlon, 마지막 디컴파일 PC도 HJOW-Athlon이다. **CP-REG-3의 건설3사례/23체크는 옛 검사 기대였고 제품1529/11.01을 유지해 교정했다.** [전체 결과와 남은 이름](cpp-construction-contracts-1537-20261221-results.json)

## 원문 계약과 검사

[1031 통합 기록](../exe/cpp-construction-data-integration-20261107.md)의 PATCH00442760/004427b0·CD004d04d0/004d0540과 현행 RawConstructionData/실제 Host를 대조했다. 오래된 [최초 복원 문서](../exe/cpp-construction-data-reconstruction.md)에는 현행 계약 정정과 링크를 추가하고 당시 결과는 보존했다.

읽기는 부모4BYTE→시작8BYTE→끝8BYTE→추가BYTE를 순차 소비한다. 뒤 필드가 부족해도 완료된 앞 쓰기는 유지한다. 종전 검사는 읽기의 전부 불변을 요구한 데다 같은 필드를 다음 길이에서도 재사용해 이후 쓰기 검사까지 연쇄 실패했다. 쓰기의0..29 부족 길이 불변 단언은 유지하고, 읽기는 길이0..30마다 새 필드로 시작해21에서 시작 시각·29에서 끝 시각·30에서 추가BYTE만 바뀌는지 검사한다. dirty·sound·입력 패킷 전체는 불변이다.

실제 Form getter는 raw+18 DWORD 전체로 Kernel을 조회한다. 별도 Form90이 같은 PID를 가리키면 실제 ConstructionProcess의 끝 시각을 갱신하며 원래 Form5와 두 슬롯/Kernel 개수는 유지한다. 상위 PID 비트가 다른 입력·다른 실제 클래스의 필드 요청은 계속 거부하고 미선택 mask의 NULL 대상은 허용한다. Form 동일성/재부착을 제품에 추가하지 않았다.

부모0은 decoder가 공통 Attach로 전달한다. 별도 검사에서 실제 지정 Form·PID·Kernel·필드를 확인한다. PATCH 공통 Form 부착은 부모0에서 반환한다. CD는 `intoSid`, `\ns\o\Squid.cpp`, `0x3c2` 진단이 정상 반환한 뒤 슬롯0 링크까지 기록하므로 이 요청을 정확히 관측해 반환한다. 첫 실행에서 이 CD 장치가 빠져 새 검사1건이 실패했고, 연결 후 두 분기까지 통과했다. 물리 범위 밖/상위 DWORD 부모·외부 Pool·잘린 신규 수신의 실패/정리 단언은 그대로 유지한다.

## 검증 결과

| 공식 대상/단계 | 결과 | 종료 코드 |
| --- | --- | --- |
| 수정 전 netstorm_remote_hp_tests | 16사례: 13통과·3실패·23체크 | 1 |
| 첫 수정 후 같은 대상 | 18사례: 17통과·새 CD 진단1실패 | 1 |
| 최종 netstorm_remote_hp_tests | 18/18통과 | 0 |
| 최종 netstorm_pop_context_tests 전체 | 1,184사례: 1,180통과·4실패·4체크 | 1 |

건설 데이터의 세 PE 원본 동결 fixture 각1,780행·총5,340행, 실제 지연 완료/삭제, 원격 HP/HP 막대도 같은18사례에 포함해 통과했다. 기존 fixture를 재생성하지 않았다. CP-REG-3 최초19건은15마감·4남음이며 남은 이름은1536의7건에서 건설3건을 뺀 것과 정확히 일치한다. Factory 진단·Player Regular PID/클래스·패킷 미지원 기대·CD 그래프 결선4건과 CP-REG-7은 남는다. 1514 기본 CTest 전체5,484사례·77실패/237체크는 재집계하지 않았다.

```powershell
cmake --build cpppj/build --config Release --target netstorm_remote_hp_tests netstorm_pop_context_tests --parallel 4
cpppj/build/bin/Release/netstorm_remote_hp_tests.exe
cpppj/build/bin/Release/netstorm_pop_context_tests.exe
```

배포 제외 콘솔 대상의 --list는 등록 목록, --filter는 부분 이름 선택이다. 창 없는 부품 검사에 격리 NETSTORM_USER_DATA를 사용했다. 실제 게임 GUI/TCP·자연 플레이 검증은 추가하지 않았으며 CD 일반 플레이 복원 완료를 뜻하지 않는다. AI 비용/생산 보류는 유지한다.

보호2,817파일·실제 사용자 저장 폴더·이관 ZIP6개·직전1536 근거·제품 해시는 불변이다. 원시 30항목은 Git 제외 `extracted/evidence/cpppj/cpp-construction-contracts-1537-20261221-evidence.zip`(115,342바이트, SHA-256 `7a6e9a320ca15ef7a2a1d6df6cd8a0e178a9f85f6602b392a18d37491651e840`)에 보존한다. Git에는 검사 소스와 텍스트만 반영한다. 다음은1538 기타4사례 판정이다.
