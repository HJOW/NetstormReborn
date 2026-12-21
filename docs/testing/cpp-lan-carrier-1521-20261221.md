# 벌프의 실제 채집·줍기·Drop과 원격 SP 불일치 (1521)

HJOW-Athlon에서 CP-MPBUG-3을 진행했다. 마지막 디컴파일 PC도 HJOW-Athlon이며 원문 변경·재디컴파일은 없다. **실제 Pickup0x4f 이후 양쪽 내용물 Form이 일치한다. Drop도 같은 월드 객체로 반영됐지만 원격 SP가 Drop마다200 증가하는 별개 불일치를 재현했다. 이 불일치는 아직 수정하지 않았고 CP-MPBUG-3은 열린다.**

## 실제 물리 보고 추가

기존 `object` 보고의 런타임 수량·내용물 개수는 `RefreshCampaignObjects`가 채우지 않은 값형 기본0이었다. 첫 시험은 벌프를 생산했지만 이 수량으로 간헐천을 찾지 못했다. 게임 계산을 고치거나 기본값을 검사 기대에 맞추지 않고 `GameWorld::Report`에 실제 Pool을 읽는 두 행을 추가했다.

| 행 | 탭 뒤 열 |
| --- | --- |
| `raw_resource` | 실제 SID, TYPE 번호, 원문 TYPE 이름, x, y, 실제 수량 WORD(+12), extra BYTE(+40) |
| `raw_carrier_state` | 실제 부모 SID, owner, 운반물 Form SID, kind WORD, flags WORD, argument WORD, 원문 kind 이름 |

`raw_carrier_state`는 현재 Carrier의 `FindContained(parent,0x20,0,0)`을 사용하며 비어 있어도 명시0으로 보고한다. 게임·SP·내용물을 변경하지 않는다. 기존 `object` 행의 형식은 유지했다. 초기 실제 간헐천 수량3000, 빈 운반체0, 채집한 `nugget` kind154·mask32를 확인했다.

## 시험 준비와 입력

새 `tools/cpp_lan_carrier_probe.py`는1520의 기술 준비/합법 배치 탐색을 재사용한다. `AcidPeer.technology_types`의 기본145/76은 유지하고 벌프 시험만135/77을 지정하도록 분리했다. 격리 Fort에서 실제 GetTechnology로 벌프·썬더 제네레이터 기술을 준비하고, 일반 TCP 두 참가자 전투와 상대의 실제1000SP 송금2회를 거친다. 사제 메뉴로 Thunder Temple·Thunder Workshop을 건설하고 제네레이터·벌프를 실제 생산 등록/배치한다.

일반 MP의 CreateAt은 원본대로 금지돼 있어 사용하지 않았다. Storm Crystal을 직접 만들지 않고 실제 간헐천 채집으로 얻었다. 소유자1의 벌프가 자기 사제나 상대 사제를 포획하는 입력은 수행하지 않았다.

초기 이동은 선택 모드가 유지되지 않아 판정하지 않았다. 후속 도구는 출현 중 이동 예약이 끝나고 실제 선택 모드5가 된 것을 확인한다. 자원 근처 생산도 현재 공급/공간 판정을 통과한 위치만 사용한다. 지면이 연결되지 않으면 자연 공급된 무료 다리를 실제 배치·송수신하고 원본 `ValidGeyser`가 참이 될 때만 채집한다. `bridge` 실행은4조각, 최종 `pickup` 실행은16조각을 사용했다. 그래프/좌표/승인 값을 직접 설정하지 않았다.

첫 Drop 뒤 한 번의 이동만으로 Pickup0x4f가 발생하지 않아 입력 준비 실패로 남겼다. 이후 실제 도착 뒤 같은 결정의 직접 줍기 클릭을 재시도한다. 운반 중 표시 자식도 `object`의 nugget 행에 나타날 수 있으므로, 모든 nugget 행의 부재 대신 **실제 새 운반물 Form·종류/mask·기존 바닥 SID 제거**를 확인한다. 앞서 내린 바닥 객체의 제거와 별도의 표시 객체를 혼동하지 않는다.

## 최종 관측 — `extracted/cpp-lan-carrier-1521/pickup`

벌프 SID15254·owner1·HP800을 양끝에서 관측했다. 호스트 역할1/1, 원격 Client0/0이다. 실제 입력·채집·다리 건설·드롭은 제품이 처리했다.

| 구간 | 양쪽 실제 내용물/바닥 객체 | 호스트 owner1 SP | 원격 owner1 SP |
| --- | --- | --- | --- |
| 채집 | Form15321, kind154(nugget), mask32·argument0 | 1600 | 1600 |
| 첫 Drop | Form0, 같은 바닥 SID15322(113,194) | 1600 | **1800** |
| Pickup | 같은 Form15326·kind154·mask32·argument0, 기존 바닥 SID 제거 | 1600 | **1800** |
| 두 번째 Drop | Form0, 같은 바닥 SID15327(113,194) | 1600 | **2000** |

호스트의 수신 목록에 실제 Pickup0x4f가1회 있었다. 원격은 이를 서버처럼 재실행하지 않고 내용물/삭제 방송을 받아 같은 Form을 보유했다. **NB16의 원격 줍기 미반영은 이 조건에서 현행 미재현이다.** Drop의 내용물 제거·월드 생성 자체도 전파됐으나, SP까지 포함한 NB17 판정은 불일치를 고친 뒤 마친다. 이를 원래 NB17의 “Drop 미반영” 증상과 같다고 단정하지 않는다.

양쪽 프로세스는 정상 종료0이지만, 최종 도구는 SP 보존 단언을 유지해 **종료1**이다. 성공으로 바꾸기 위해 기대값을1800/2000으로 고치거나 단언을 약화하지 않았다. 다음 단위는 서버 Drop의 선지급 방지 값/부모 dead 처리와0x2e 수신 뒤 `ContentFormLifetime::PreDestroy`의200SP 선가산 경로를 원문과 대조하는 것이다.

## 검증·보존과 재개

Release NetstormCpp·NetstormRoot·netstorm_menu_session_tests 빌드 종료0, 메뉴 집중256/256·실패체크0·종료0이다. Python 컴파일 검사도 통과했다. 전체 CTest는 반복하지 않았다. 제품 변경은 읽기 전용 진단 보고뿐이며 SP 불일치 수정은 아직 없다.

```powershell
python -X utf8 tools/cpp_lan_carrier_probe.py --output extracted/lan-carrier-new --port 25580
```

Windows·영어1024×768·새 출력 폴더/포트를 사용한다. 현재 SP 불일치까지 도달하면 종료1이 예상된다. 무작위 지면에서 다리 준비가 더 먼저 실패할 수 있으며, 그 경우 재현으로 세지 않는다. 원본·기존 fixture 등 보호2,817파일과 실제 사용자 저장 폴더(파일0·빈 폴더2)는1514 장부와 동일하다. 모든 Client의 `NETSTORM_USER_DATA`는 각 `extracted/cpp-lan-carrier-1521/` 하위이고 소유 자식만 정상 종료했다. 사제 포획/희생·특정 적 공격·승리는 수행하지 않았다.

Netstorm.exe SHA-256 `69d607395fb0b47739aa6d2f046277bc8d94f509074094afb4306ec7535eee67`, R.exe `a7b19cbf923a81deba0a2b04ac4777c99468098f18d8458d941f3c7a0de163f1`이다. [결과 JSON](cpp-lan-carrier-1521-20261221-results.json)·로컬 전5실행 원시: `extracted/evidence/cpppj/cpp-lan-carrier-1521-20261221-evidence.zip`에 준비 실패와 실제 데이터 불일치·MCP 요청·PNG·빌드/검사를 보존했다. 압축 SHA-256·항목 수는 결과 JSON에 있다.

저장/fort/english/패킷 형식은 바꾸지 않았다. 진단 보고는 CPP 전용 API의 추가 행으로 DN/WB/EL 게임 계산의 이식 대상이 아니다. EL-10-04의 NB16 선행 판정은 해소하되 자기 원격 검증은 남긴다. EL-10-05는 SP 불일치 수정/판정까지 대기하며, 다음 제품 수정 때 공통 대응 파일을 다시 대조한다.

**1523 보관 위치 변경(2026-12-21 사용자 요청).** 비교 원시 압축파일은 위 `extracted/evidence/cpppj/`로 바이트 변경 없이 이동했으며 Git 추적에서 제외했다. 본 설명과 결과 JSON만 커밋한다. 압축 안의 기존 이미지·로그는 로컬에 그대로 보존하고, 새 체크아웃에는 포함되지 않는다. SHA-256·크기·로컬 경로는 결과 JSON의 `evidence`에 있다.
