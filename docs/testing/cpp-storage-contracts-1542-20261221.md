# 1542 — 장기 장부와 prepared/Player getter 검사 교정

2026-12-21 HJOW-Athlon, 마지막 디컴파일 PC도 HJOW-Athlon이다. **CP-REG-7 Storage2사례를1175 이전의 지역 수명 기대 오류로 판정·교정했다.** 제품1529/11.01은 유지한다. [전후31이름과 저장소20건 결과](cpp-storage-contracts-1542-20261221-results.json)

## 현행 계약과 교정

[1175 공통 자원 소유권](../exe/cpp-resource-owner-foundation-20261108.md), 커밋 be567d46b에서 공통 후처리 장부와 목록/현재 상태가 RawSurfaceStorage의 장기 소유로 바뀌었다. AcquirePrepared는 이 장부에 쓰지 않고 다음 World가 같은 주소를 빌린다. 일반 Acquire만 기존 fresh 장부/세 표 초기화를 수행한다. 옛 [433 문서](../exe/cpp-totalmade-storage-owner-20261025.md)에도 현행 정정 링크를 추가하고 당시 기록은 보존했다.

첫 검사는 prepared 뒤 제어/독립 fallback이 새 지역0이라고 기대했다. 같은 postPopState 주소와 graphsEnabled/suppressed true·depth7·Cost91을 대조하도록 교정했다. 독립 공급원3/4와 실제 sidLists 공급원31/41을 구별해 같은 값/개수를 보존하는지, owner1의 독립 목록5/6과 다른 빈 목록도 유지되는지 확인한다. 이들은 비영 보존 입력이며 실제 게임 배치 성공을 뜻하지 않는다. TotalMade3×256 전수 값/주소·마지막 owner 수명과 중복 대여 거부는 유지했다.

두 번째 검사는 다음 prepared World에 새 ownerFactories가 있다고 기대해 일반 BindFactory를 다시 호출했다. 실제 목록은 같은 Player owner/행의 현재 getter를 장기로 보존한다. 다음 Player 초기화로 base가 바뀐 것을 확인하고 ReuseOrBindFactory로 같은 연결을 재사용한다. 새 기록의 count0/용량30과 실제 Append 뒤 count1/본문 값을 대조한다. 일반 중복 Bind는 계속 거부되며 Append 뒤 반복 Reuse도 값을 초기화하지 않는다. 고정 목록 주소·Global84의77 보존도 유지했다.

## 검증과 사용법

수정 전은1541의 같은31개별 결과이며 이번 검사 파일의 원래 내용/순서가 해당 커밋과 같은지 대조했다. 수정 후2건 모두 통과하고 같은 파일의 RawSurfaceStorage 전체20/20·종료0을 확인했다. 일반 fresh/Native255 reset 분리·prepared 실패/중복대여·모든 물리 주소/값 보존 검사도 포함된다.

CP-REG-7 최초31고유 이름은24마감·7실패 유지이며 기존22통과와 남은7실패의 체크는 불변이다. 부분 이름 중복1건을 새 완료로 세지 않는다. 기본 CTest 전체는 재집계하지 않았다.

```powershell
cmake --build cpppj/build --config Release --target netstorm_tests --parallel 4
cpppj/build/bin/Release/netstorm_tests.exe --filter RawSurfaceStorage_
```

배포 제외 콘솔 대상의 --list는 등록 목록, --filter는 부분 이름 선택이다. 격리 NETSTORM_USER_DATA로 창 없는 기존 부품 검사만 실행했다. 실제 GUI/TCP·자연 플레이 검증은 추가하지 않았고 AI 비용/생산 보류는 유지한다.

보호2,817파일·실제 사용자 저장 폴더·이관 ZIP6개·직전1541 근거·제품 해시는 불변이다. 원시 105항목은 Git 제외 `extracted/evidence/cpppj/cpp-storage-contracts-1542-20261221-evidence.zip`(59,315바이트, SHA-256 `837fd086f63d463ca8dd4c64f8e94caf69f6b9f8139c96c040e831092a2907a4`)에 보존한다. Git에는 검사 소스와 텍스트만 반영한다. 다음1543은 기타7건이며 전체 회귀·공통 번역·최종 ZIP과 기존 보류/사용자 확인도 남는다.
