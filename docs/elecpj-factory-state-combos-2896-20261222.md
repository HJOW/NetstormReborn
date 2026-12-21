# EL-9-09 Factory/상태 조합 범위 판정(E2896)

대상은 CPP `RawCampaignProductionBindings::Refresh`(원문 0044f7c0, `cpppj/src/client/RawCampaignProductionBindings.cpp:70`)와 `AppendFactoryProducts`·`FactoryCapacity`가 읽는 분기다. 실제 C++ 경로의 분기만 조합 후보로 삼고, 이미 부분 대조한 입력과의 관계를 적는다. 새 C++ 수집은 하지 않았다(판정 단위).

## 분기와 기존 대조

| 번호 | 분기(소스 근거) | 기존 대조 | 남은 값 |
| --- | --- | --- | --- |
| A | 조기 반환 `!mission && fullDeck` | E2069 Battle·fullDeck0만 | LAN 전투에서 fullDeck≠0 또는 mission 참인 경로는 LAN 밖(캠페인)이라 이 목록에서 제외, 캠페인은 사용자 확인(UV)·기존 L3 몫 |
| B | `getTeleportTechFree` 설정 | E2069·E2071·E2073 모두 1 | 0일 때 무료 기술 TYPE 비활성 유지 |
| C | 소유자 필터 `object[34]!=owner` | E2071은 한 플레이어의 공장만 | 세 Client에서 서로 다른 소유자의 공장이 목록에 섞인 상태(자연 LAN 전투) |
| D | 신전(`flags2&0x200`)의 `templeProduct` 허용 여부 | E2071 신전 기본 생산 허용 상태만 기록 | 허용표에서 금지된 경우 Deck 비활성(LAN 금지 목록) |
| E | 작업장류(`flags1&0x04000000`)의 용량(`raw[11]>>5`+2 = 2~9)과 가상 표(0x509148/0x509210) | E2071 TYPE77 하나·용량 기본 | 업그레이드 용량 변화, 두 가상 표 모두, 용량 소진 |
| F | 내용물 플래그 0x10·중복 TYPE(`seen`)·금지 TYPE | E2071 한 항목 | 같은 TYPE 중복 생산, 금지 TYPE, 서로 다른 TYPE 여러 개 |
| G | 저장 Deck의 TypeNames 변환 | E2073 비항등 한 쌍(150↔153) | 자연 플레이가 만든 저장본(EL-9-07·08) |
| H | 기존 Deck 항목 power→255 재설정 후 chance/remaining/order 보존 | E2069 Deck 두 항목 | 비어 있지 않은 자연 Deck의 chance/remaining 값 |

## 조합 선정(EL-9-10 입력)

실제 C++ 입력 한 번으로 묶어 수집할 수 있는 조합만 고른다(공격·포획·희생·승리 없음, 생산·건설만).

1. **C+E+F(자연 세 창 생산 전투)**: 세 Client가 각자 신전→작업장→유닛 생산을 하고 한 플레이어가 같은 TYPE을 두 번 생산한다. 공장 목록에 세 소유자가 섞이고 용량·중복 분기를 모두 지난다. 전후 Refresh 직전 입력(공장 SID·50바이트·TYPE 플래그·허용·설정·Deck 352바이트)을 E2071과 같은 관측기로 수집한다.
2. **D(금지 목록)**: 같은 조합에서 방 설정의 금지 유닛 한 개(신전 생산과 작업장 생산 각각)를 켠 한 번의 실행.
3. **B(무료 기술 0)**: 설정 `getTeleportTechFree=0` 실행 한 번(`--set` 인수로 가능).
4. **G+H**: EL-9-07·08의 자연 저장 Deck 실행에서 함께 얻는다(별도 수집 불필요).

A(mission/fullDeck)는 LAN 밖이므로 이 묶음에서 제외한다. 제외 근거: LAN 전투는 mission=false·fullDeck=0이고 캠페인 경로는 별도 L3 대조와 사용자 확인 대상이다.

## 관계

- 조합 1~3은 기존 관측기(`NETSTORM_LAN_TEST_PRODUCTION`·`NETSTORM_LAN_TRACE_PRODUCTION`, `elecpj/tools/smoke-lan-battle-start.mjs`)와 독립 C++ 재생기(`extracted/populated-deck-load-oracle` 계열)를 재사용한다. 완전한 C++ 전체 LAN 전투 안의 Refresh 직전 값은 EL-9-10에서 `lan_scene_oracle` 관측기에 Factory 목록 덤프를 더해 한 번에 얻는 편이 낫다(EL-9-74·51에서 쓴 관측기 확장 방식).

## 조합 D(금지 유닛)의 LAN 도달성 판정(E2922, EL-9-78·76·10)

위 2번(방 설정의 금지 유닛)은 근거 없는 입력이었다. CPP 소스로 금지 판정(`RawTotalMade::Allowed` → `restrictions_[type]==0`)의 표 출처를 따라가면 다음과 같다.

- 표는 `UberGump::missionRestrictions_`(256 DWORD, 설치 전·후가 공유) 하나이고, 이 표를 **쓰는** 곳은 캠페인 미션 머리의 `ApplyMissionTechnology`(`UberGump.cpp` 1094행)뿐이다. LAN 로비·`--set`·Fort 파일 읽기·메타 경로에는 쓰는 곳이 없다.
- 캠페인 미션을 마칠 때 `ReleaseCampaignGuideMission`이 `SetTotalMadeAllowAll(restrictions, true)`로 표를 전부 허용으로 되돌린다(`CampaignGuideRelease.cpp`). 따라서 같은 프로세스에서 캠페인을 하고 LAN 전투로 가도 금지 표가 남지 않는다.
- 결론: 일반 LAN 전투의 금지 표는 항상 0(전부 허용)이라 `Allowed`의 금지 분기는 LAN 입력으로 도달할 수 없다. 이 분기는 캠페인 미션의 기술 제한 경로로만 실행되며 JS는 `mission-technology`·`tutorial-one/two/later`·`raw-campaign-production-bindings` 시험이 소유한다.
- 따라서 조합 D의 LAN 수집은 불필요하다(합성 입력 없이는 만들 수 없다). EL-9-09의 조합 2는 이 판정으로 닫는다.
