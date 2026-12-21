# 1541 — 로그인 모드와 mutable 패킷 observer 검사 교정

2026-12-21 HJOW-Athlon, 마지막 디컴파일 PC도 HJOW-Athlon이다. **CP-REG-7 패킷3사례는 옛 미지원/등록 기대였고 제품1529/11.01을 유지해 교정했다.** [전후31이름·집중 결과](cpp-packet-contracts-1541-20261221-results.json)

## 원인과 교정

RawMissionLogin의004a7800 부모는 simulconnect에서 pending<0이면 이전 owner 연결을 먼저 닫고 실제 CheckLogin을 계속한다. 검사도 첫 Disconnect1 뒤 flags75·Begin1·Fort1·Known1·World요청1회를 대조한다. 기존 검사는 이미 구현된 이 분기를 미지원으로 기대했다. 두 번째 검사는 앞선 로그인으로 이미 참여한 상태를 재사용해 전투섬 분기 자체가 선택되지 않았다. 새 참여 입력의 missionWorld0으로 선택된 전투섬 장치 미연결을 검사하고 flags11·Fort1·Begin0·World요청없음을 확인한다. Ready 방송의 정확한 `016e080002010000`은 유지했다.

클라이언트8종 중 가변2a/2b/67/81은 현재 mutable 패킷을 받는 packetObserver, 고정29/28/84/6e는 원문의 빈 방향 전용 observer를 등록한다. 옛 검사는 모두 방향 전용 함수를 요구해 실패/빈 함수 호출을 냈다. 실제 등록의 버전1·정책0·수신기·관찰기 종류와 수신방향0 무변경을 확인한다. 가변 송신의 고정 입력은 각각 선언 길이22/62/9/44를 써야 하며 길이WORD 밖의 전체64BYTE가 불변이어야 한다.

서버72의0040b110 observer도 mutable 등록이다. +6 하위WORD4 입력에서 선언 길이14와 나머지BYTE 불변, 수신방향0 무변경을 확인한다. DWORD sentinel ffffffff는 실제 진단 장치가 없으면 길이를 쓰기 전에 거부한다. 원래 서버 이름 정제의 부분효과·이미 생성한 자기Metadata 무동작·중앙섬 선택 장치 누락과 클라이언트 옵션 부분쓰기/잘린 Begin 거부 단언은 유지했다.

## 검증 결과와 사용법

| 대상 | 수정 전 | 수정 후 |
| --- | --- | --- |
| netstorm_login_start_tests 전체 | 19사례·2실패/4체크 | 19/19·종료0 |
| 주 검사 MissionServerPackets_ | 기존 등록1실패 | 2/2·종료0 |
| CP-REG-7 최초31고유 이름 | 19통과·12실패 | 22통과·9실패 |

로그인48·클라이언트157·서버187 원본 동결 입력도 위 집중에 포함해 통과했고 fixture를 재생성하지 않았다. 나머지9실패 체크와 기존19통과도 유지됐다. 31필터의 부분 이름 중복1건을 새 완료로 세지 않는다. 기본 CTest 전체는 재집계하지 않았다.

```powershell
cmake --build cpppj/build --config Release --target netstorm_tests netstorm_login_start_tests --parallel 4
cpppj/build/bin/Release/netstorm_login_start_tests.exe
cpppj/build/bin/Release/netstorm_tests.exe --filter MissionServerPackets_
```

배포 제외 콘솔 대상의 --list는 등록 목록, --filter는 부분 이름 선택이다. 격리 NETSTORM_USER_DATA를 사용한 창 없는 부품 검사이며 실제 GUI/TCP·자연 플레이 검증을 추가하지 않았다. 저장/패킷 형식과 AI 비용/생산 보류는 유지한다.

보호2,817파일·실제 사용자 저장 폴더·이관 ZIP6개·직전1540 근거·제품 해시는 불변이다. 원시 118항목은 Git 제외 `extracted/evidence/cpppj/cpp-packet-contracts-1541-20261221-evidence.zip`(70,560바이트, SHA-256 `df3a4c59ecf1c2ea8c074f794029dadef299ffcda7496656d075b54344165f44`)에 보존한다. Git에는 검사 소스와 텍스트만 반영한다. 다음1542는 Storage2건이며 기타7·공통 번역·최종 ZIP과 기존 보류/사용자 확인도 남는다.
