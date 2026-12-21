# 1538 — Pop 잔여 검사4건 교정과 CP-REG-3 마감

2026-12-21 HJOW-Athlon, 마지막 디컴파일 PC도 HJOW-Athlon이다. **CP-REG-3 최초19사례를 모두 마감했고 현재 Pop 전체1,184/1,184가 통과했다.** 제품1529/11.01·원문 fixture·저장/패킷 형식은 유지한다. [전후 결과와 최초19이름](cpp-pop-remainder-1538-20261221-results.json)

## 남은4건의 판정

| 사례 | 원인과 교정 | 유지한 결과 |
| --- | --- | --- |
| DamageablePostDestroy 실제 Host | 검사 TYPE 표의 내장 Form 생성자 주소 누락으로 Regular Form이 자산 후처리에 도달했다. 기존 MakeFormTypeInputs의 원문 생성자 메타데이터를 준비했다. | 양판본·최대HP100/131073·packed count65587/131073·실제 첫 Kernel 호출 인자·Form 반납·난수/SP 불변 |
| PlayerWorld 초기 Regular | Kernel.Clear는 raw 종속 링크를 해제하는 작업이 아니다. 기존 검사는 Clear 직후 남은 링크의 이미 반납한 PID를 조회했다. 실제 Host.Kill로 Form·부모 링크를 함께 반납한 뒤 Clear/FindEvent를 대조한다. | 실제 Player SID/Technology/owner·초기17.25/payload5/count0·같은 Pool/Host/Kernel, 반납 후 NULL과 free/링크0 |
| PacketDispatch 길이/미지원 | NULL 수신기는 FIFO 없이 heartbeat를 기록하고 반환한다. 이 정상 경로를 확인하고 실제 수신기를 등록한 경우에 FIFO 미연결 거부를 검사한다. | 길이/범위/집합4 거부·선택된 지연 FIFO 미연결 예외·수신기 미호출/depth0·외부 events 없음 |
| CD Unpop 현재 진단/종속 분리 | CD 고정 Graph TYPE 스냅샷 뒤 검사 표의 genus를 바꿔 다음 World 설치가 불일치했다. 변형별 고정 표의 Storage를 따로 준비한다. | 각 변형에서 같은 Storage의 두 세대 World 대여·정확한 진단·복귀 뒤 raw TYPE/spot/hash·종속 분리/freeCount |

실제 장치/원문 분기를 유지했으며 보호 검사를 완화하거나 제품에 NULL PID 우회·TYPE 검증 삭제 등을 추가하지 않았다. CD는 고정 입력의 두 세대 대여를 변형3개 모두 유지하며 각 진단2회도 추가 확인한다. 일반 CD 플레이 복원을 뜻하지 않는다.

## 검증과 사용법

수정 전4사례는 각각1체크로 실패했고 수정 후4/4 통과했다. 현재 `netstorm_pop_context_tests` 전체 등록1,184사례는100.019초·종료0·실패0이며 최초19이름이 모두 등록되고 실제 통과 로그에 포함됐음을 대조했다.

CP-REG-3 마감은 룬1515·Pop 송신11건1536·건설3건1537·이번4건1538이다. 세 PE 동결 건설5340행·CD Unpop1402행·양판본 Player840행씩과 실제 Host/프레임/의식/원격HP 검사 등이 전체에 포함된다. 독립 건설/원격HP18/18은1537에서 확인했다. 1514 기본 CTest 전체5,484사례·77실패/237체크는 재집계하지 않았으며 CP-REG-7 최초31사례 판정이 다음 작업이다.

```powershell
cmake --build cpppj/build --config Release --target netstorm_pop_context_tests --parallel 4
cpppj/build/bin/Release/netstorm_pop_context_tests.exe --list
cpppj/build/bin/Release/netstorm_pop_context_tests.exe --filter PlayerWorld_SameSurfaceCoreRecordsAndInitialRegular
cpppj/build/bin/Release/netstorm_pop_context_tests.exe
```

배포 제외 콘솔 대상의 --list는 등록 목록, --filter는 부분 이름 선택이다. 창 없는 부품 검사에 격리 NETSTORM_USER_DATA를 사용했다. 실제 GUI/TCP·자연 플레이 검증을 추가하지 않았고 AI 비용/생산 보류와 기존 사용자 확인은 유지한다.

보호2,817파일·실제 사용자 저장 폴더·이관 ZIP6개·직전1537 근거·제품 해시는 불변이다. 원시 43항목은 Git 제외 `extracted/evidence/cpppj/cpp-pop-remainder-1538-20261221-evidence.zip`(99,315바이트, SHA-256 `3751cb21679a5df26d2b0799a0b385178a57b4f3526ed8694f8ba0cb7a153785`)에 보존한다. Git에는 검사 소스와 텍스트만 반영한다. 다음은1539 CP-REG-7이다.
