# 1525 — 두 유닛 단가의 기존 TYPE 리소스 이관

2026-12-21 HJOW-Athlon. 사용자 지정 커밋 `a4aca4317f4cb382fa8f5db5a6525ee4bc65f393`(20261221-17)을 재검토했다. **새 C++ 단가 헤더는 필요하지 않았다.** 기존 `.type`의 `cost`가 단가 원천이고 일반 파일을 아카이브보다 먼저 선택하는 VFS도 이미 있다. `ProductUnitCosts.h`와 ClientMain의 시작 시 덮어쓰기를 제거하고 그 경로를 사용하도록 바꿨다.

## 관리 원천

[assets README](../../assets/README.md)는 `assets/game-data/`를 원본과 분리해 직접 수정하는 클론 실행 데이터 소스로 정의한다. 따라서 원본을 보존하려고 클론의 단가까지 새 C++ 조건문에 둘 필요는 없었다.

| 리소스 | cost | 변경 범위 |
| --- | ---: | --- |
| [sunArcher.type](../../assets/game-data/d/sunArcher.type) | 200 | 기존 클론 아카이브 정의의300에서200 |
| [sunBlocker.type](../../assets/game-data/d/sunBlocker.type) | 300 | 기존 클론 아카이브 정의의400에서300 |

기존 아카이브의 해당 정의를 UTF-8 일반 파일로 분리했고, 각각 비용 숫자의 한 글자만 바꿨다. 길이·공백·주석·이름·HP·프레임 등 나머지 바이트는 같다. 기존 정의는 ASCII라 UTF-8에서도 같은 바이트다. `originals/`·`originalCD/`·기존 fixture·최초 이관 manifest·클론 `netstorm.tarc`는 변경하지 않았다.

기존 `ReadNativeTypeDefinition`·`GameAssets`·`RiftTypeTable`이 같은 `cost`를 그대로 읽는다. 단가별 조건문·새 전용 표·추가 로더는 없다. 원본 자료를 명시한 분석용 로더는 해당 원본의300/400을 읽고, 클론 실행 데이터는 일반 TYPE의200/300을 읽는다. 판본이 아닌 선택한 데이터의 TYPE가 가격을 결정한다.

## 다른 유닛의 가격 변경

`assets/game-data/d/<유닛의 파일 이름>.type`의 `cost`를 수정한다. 일반 파일이 없는 유닛은 기존 도구로 클론 아카이브 정의를 추출하고 해당 파일만 같은 이름으로 옮긴다.

```powershell
python tools/taff.py extract assets/game-data/netstorm.tarc extracted/type-edit-source
```

추출 폴더의 해당 `d/*.type`만 `assets/game-data/d/`에 복사해 `cost`를 편집한다. 원본 전체를 복사해 관리할 필요는 없다. TYPE의 다른 속성을 유지하고 기존 숫자/세미콜론 문법을 따른다.0의 기본 비용 계산·사제 등의 원본 후처리 규칙도 그대로다. C++ 단가 파일을 다시 추가하지 않는다.

## 배포 경로

`package-cpppj.ps1`은 아이콘 등 원본 리소스를 묶기 위해 기본 GameSource로 originals를 사용한다. 이 경로에서도 새 단가가 포함되도록 기존 `Get-GameItems`를 보완했다. **선택 원천에 같은 이름의 일반 TYPE가 없으면** `assets/game-data/d/*.type`를 같은 `game/d/`에 동봉한다. 명시한 원천에 이미 있는 일반 파일은 그 원천을 존중한다. 특정 두 파일 이름이나 가격을 스크립트에 하드코딩하지 않아 다른 유닛의 일반 TYPE도 같은 경로를 사용한다.

`verify_cpp_package.py`도 같은 일반 TYPE를 필수 자료와 실제 원천 대조에 포함한다. 이번 ZIP은2개가 추가된2,139항목이며 원천2,129·생성7·런타임3 전수 확인, 누락/불일치/금지 파일0, 압축 해제 파일 수/크기 일치다. ZIP은 Git 제외 로컬 `extracted/cpp-unit-cost-resources-1525/NetstormReborn-cpppj-1525.zip`,209,713,693바이트, SHA-256 `63f25494d95050e2a3ece11cca805a5fd7ed0e4f270915779145fa6db2d0dea3`이다. 이후 제품 변경이 있으면 최종 ZIP 관문을 다시 수행한다.

## 검증

Release 게임·서버·관련 집중 대상 빌드 종료0이다. 기존 원본 TYPE 전체와 클론의 값형/Native 실제 읽기를 비교하는 단가 검사1/1, Native TYPE 읽기5/5가 통과했다. 두 단가 외 모든 원본 타입 비용은 그대로다. 불필요해진 헤더를 직접 호출하던 기존 검사는 실제 클론 리소스를 읽는 검사로 바꿨으며 단언은 유지했다.

| 자금 경계 | 개발 데이터 | 압축 해제 배포판 |
| --- | --- | --- |
| 스톤 타워299/300/301 SP | 차감0/300/300 | 차감0/300/300 |
| 썬 디스크 발사기199/200/201 SP | 차감0/200/200 | 차감0/200/200 |

부족 시 부족 안내와 잔액 유지, 충분 시 실제 생산/배치·차감을 확인했다. 성공한 게임12프로세스 모두 종료0이다. 최초 배포판 시험은 동봉 인트로의 State40에서 MORE가 없어 종료1이었다. 시험 도구의 `intro=1;welcomeGiven=1;currentLanguage=english`를 명시해 생산 시험의 시작 조건을 맞추고 여섯 경우를 재실행했다. 최초 실패는 삭제하지 않았다. 재사용 도구에는 `--exe`·`--game`를 추가해 배포판도 직접 검사할 수 있게 했다.

```powershell
python -X utf8 tools/cpp_unit_cost_runtime_smoke.py --out extracted/cost-check-new
python -X utf8 tools/cpp_unit_cost_runtime_smoke.py --out extracted/cost-package-new --exe <배포판/Netstorm.exe> --game <배포판/game>
```

공통 자료의 관련 검사도 DN TYPE/설정6개, 웹 자산18개, Electron 자산97개가 통과했다. DN 빌드에 기존 nullable 경고가 있었으며 검사 실패는 없었다. 이는 다른 판본의 생산 UI/실제 자금 경계·배포 확인 완료를 뜻하지 않는다. 웹/EL 수집 목록은 현재 새 일반 TYPE를 포함하지 않으므로 WB-COST-1/EL-COST-1에서 반영해야 한다. 각 판본에 새 하드코딩 표를 만드는 방식 대신 공통 TYPE 원천을 사용하도록 인계했다.

AI 자금 생산 조사는 사용자 보류를 유지했다. 전체 CTest·교전·사제 포획/희생·시나리오 승리는 수행하지 않았다. 보호2,817파일과 실제 사용자 저장 폴더(파일0·빈 Server/logs),1523에서 옮긴 기존 ZIP6개는 모두 그대로다.

[결과 JSON](cpp-unit-cost-resources-1525-20261221-results.json)에 리소스/EXE/ZIP 해시·검사·실제 잔액을 남겼다. 비교 원시70항목은 로컬 `extracted/evidence/cpppj/cpp-unit-cost-resources-1525-20261221-evidence.zip`에만 보존하며 Git에서 제외했다. 마지막 디컴파일 PC는 HJOW-Athlon이며 원문 변경·재디컴파일은 없다.
