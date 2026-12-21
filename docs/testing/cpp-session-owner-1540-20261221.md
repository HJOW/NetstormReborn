# 1540 — 공유 Session 검사의 동일 Template owner 결합

2026-12-21 HJOW-Athlon, 마지막 디컴파일 PC도 HJOW-Athlon이다. **CP-REG-7 공유 수명4사례를 검사 소유자 구성 오류로 판정·교정했다.** 제품1529/11.01과 저장/패킷 형식은 유지한다. [전후31이름과 인접 결과](cpp-session-owner-1540-20261221-results.json)

## 원인과 교정

장기 RawSurfaceStorage는 첫 Template의 FortSerializationGlobals owner를 결합하고 연속 World에서도 같은 로딩 깊이 주소를 사용한다. ProcessHostSession 검사 장치는 매 Session에 기본 새 Template을 만들어 넘겼다. GameWorldSelection 검사도 같은 표면을 재대여할 두 번째 독립 World에서 기본 새 Template을 사용했다. 두 번째 결합이 실제 동일 owner 보호 검사에 걸렸다.

HostSessionDevices가 실제 CampaignTemplateStorage 한 개를 장기 소유하고 매 Services에 넘기게 했다. GameWorldSelection도 두 World에 같은 Template을 전달한다. 실제 Uber와 같은 수명 구성이다. 제품의 owner 동일성 검사를 유지하고 값 사본·가짜 pin·장부 성공값을 공급하지 않았다. 전체 Runtime pin을 변경할 필요 없이 이 owner 교정으로4건의 기존 전체 단언까지 통과했다.

실제 Client Kernel/현재 시각/Boss 동일성, 단일 Clear 뒤 PID1 잔류, 다음 같은 Host의 PID 재사용·예약 횟수/기한, 현재 PID만 반납, 최종 Storage owner만 이전 잔류 정리를 유지했다. SoundList 누락의 부분 생성 실패와 WindowTitle의 Load 실패도 실제 선택 지점에서 재현하고 이전 잔류·세대/대여·현재 바인딩 정리를 대조했다. GameWorld/입력의 같은 선택9DWORD·원시 선택bit 정리와 다음 독립 선택 owner/같은 권한 owner 구별도 그대로다.

## 결과와 사용법

수정 전 기준은1539의 같은 최신 주 검사31개별 결과다. 이번 두 검사 파일이 당시 커밋과 내용/순서가 같은지 대조했다. 수정 후 같은31필터에서 기존 Kernel15는 계속 통과했고 새4건이 통과했으며 나머지12건의 실패 체크는 불변이다. 부분 이름 중복1건을 제외한 **CP-REG-7 고유31은19마감·12남음**이다.

같은 HostSessionDevices를 쓰는 `CampaignStateRetirement_FullProofKeepsRealKernelResidualAndCurrentGlobals`도 추가 실행해1/1 통과했다. 실제 자식 증빙 반납 뒤 현재 전역/Regular 잔류 보존을 확인한다. 주 검사 기본 CTest 전체는 이번에 실행하지 않았으며1514 전체5,484사례·77실패/237체크는 역사 기준이다.

```powershell
cmake --build cpppj/build --config Release --target netstorm_tests --parallel 4
cpppj/build/bin/Release/netstorm_tests.exe --filter ProcessHostSession_
cpppj/build/bin/Release/netstorm_tests.exe --filter GameWorldSelectionGlobals_ActualWorldInputAndCleanupShareCurrentOwner
cpppj/build/bin/Release/netstorm_tests.exe --filter CampaignStateRetirement_FullProofKeepsRealKernelResidualAndCurrentGlobals
```

배포 제외 콘솔 대상의 --list는 등록 목록, --filter는 부분 이름 선택이다. 격리 NETSTORM_USER_DATA로 창 없는 기존 부품 검사만 실행했다. 실제 GUI/TCP·자연 플레이 검증을 추가하지 않았고 AI 비용/생산 보류는 유지한다.

보호2,817파일·실제 사용자 저장 폴더·이관 ZIP6개·직전1539 근거·제품 해시는 불변이다. 원시 107항목은 Git 제외 `extracted/evidence/cpppj/cpp-session-owner-1540-20261221-evidence.zip`(63,008바이트, SHA-256 `28faff25987543d4d3e2f36b86f3167a50c52e5588e7be80db00b357615d8cf6`)에 보존한다. Git에는 검사 소스와 텍스트만 반영한다. 다음1541은 패킷3건이며 Storage2·기타7·공통 번역·최종 ZIP과 기존 보류/사용자 확인도 남는다.
