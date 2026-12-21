# 1523 — 대용량 비교 원시의 로컬 이관과 미푸시 이력 재구성

2026-12-21 사용자 요청에 따라 비교 근거 ZIP6개를 `extracted/evidence/cpppj/`로 이동하고 Git 대상에서 제외했다. 파일을 폐기하거나 재압축하지 않았으며 이동 전후 크기와 SHA-256이 모두 같다. Git에는 설명과 결과 JSON 등 텍스트를 남긴다. 제품1522의 코드·검사·도구 바이트는 그대로다.

## 확인한 원인과 범위

GitHub가 거절한 파일은1520 ZIP297,388,788바이트와1521 ZIP411,304,589바이트였다. 기존 `*.zip` 무시 규칙을 강제 추가로 우회해 커밋한 것이 원인이다. 현재 파일만 추적 해제해도 이전 미푸시 커밋의 큰 blob은 전송 대상에 남으므로 사용자 지시대로 커밋을 취소하고 다시 구성했다.

작업 직전 원격 `main`의 실제 조회와 로컬 `origin/main`은 모두 `d5d3fff0f46f5e0daa7b6489bbd19b8f512694d6`였고, 로컬 `main`만6커밋 앞서 있었다. 작업 트리는 깨끗했다. 대상은 원격에 없는1517~1522의6커밋이며 이미 공개된 커밋은 변경하지 않았다.

기존 끝점 `d85270dc07378d91ee4aeaea5d3e5383079a6f43`은 **로컬 복구 참조 `refs/codex-backups/pre-evidence-cleanup-20261221`**에 보존했다. 일반 브랜치가 아니므로 보통의 `main` 푸시나 모든 브랜치 푸시 대상에 포함되지 않는다. 참조를 삭제하거나 Git 객체 정리를 수행하지 않았다. 현재 브랜치만 원격 기준으로 mixed reset해 작업 파일을 유지한 뒤 아래 원시를 이동하고 코드·텍스트를 합쳐 다시 커밋했다. 원격 업데이트나 강제 푸시는 실행하지 않았다.

## 보존한 로컬 파일

모두 `extracted/evidence/cpppj/` 아래에 있다. 개별 SHA-256과 로컬 위치는 각 단위의 결과 JSON `evidence`에도 기록했다.

| 파일 | 바이트 | SHA-256 |
| --- | ---: | --- |
| cpp-lan-acid-1520-20261221-evidence.zip | 297388788 | d0a3165d4c11c9210959eebeaf9394f1d15bfc33dbc7e29e26d019cc8d0f87df |
| cpp-lan-carrier-1521-20261221-evidence.zip | 411304589 | 363ed932ceaf3a91cac8316af9f3911c75011920ee3e3aea2ba677bb242825d2 |
| cpp-lan-carrier-1522-20261221-evidence.zip | 79600411 | a493e026140f1b16efd36e466149ff06fa3ffda3a3d4f687215b90550d4ac319 |
| cpp-meta-info-1519-20261221-evidence.zip | 28654476 | 817b14ac32c51a2b9b61e6cb3925641293270dd1bd3d5670d4b5ccb8761100f2 |
| cpp-native-core-1518-20261221-evidence.zip | 20648107 | 3e91845f339beae0735f9e2353597cfa25aec026fa5cbfeb218c0c0b0be68925 |
| cpp-native-ready-1517-20261221-evidence.zip | 13014469 | 6c918de87cd26733d4f121a7a28d9fd2ba91f975da8ce6c289ccf136c895c169 |

이동은 대상의 절대 경로가 작업 공간의 `extracted/evidence/cpppj` 안인지, 같은 이름의 대상이 없는지, 이동 전 해시가 맞는지 확인한 뒤 수행했다. 기존 `/extracted/` 무시 규칙이 새 경로 전체에 적용된다. 결과 JSON에는 `committed:false`를 명시하고 이전 ZIP 링크는 로컬 보관 경로로 바꿨다. 새 체크아웃에서 이 로컬 압축파일은 제공되지 않는다.

## 검증과 이후 규칙

제품/검사/도구의 변경 대상 `.cpp/.h/.py`를 reset 전 장부와 전수 비교해 모두 같은 SHA-256임을 확인했다. 제품의 기존 빌드·집중659/659·실제 TCP 검증은 [1522 기록](cpp-lan-carrier-1522-20261221.md)이며 이 보관 작업에서 게임을 다시 실행하지 않았다.

재커밋 전 stage와 재커밋 후 `origin/main..HEAD`의 모든 새 blob 크기를 검사한다. 대상 ZIP은 현재 추적 및 푸시 예정 이력에서 빠져 있어야 하고,100,000,000바이트 이상 blob이 없어야 한다. 결과는 [Git 검증 JSON](cpp-git-evidence-relocation-1523-20261221-results.json)에 남긴다. 코드와 설명을 잃지 않았는지 비교하고 작업 트리도 확인한다.

LEFT_JOBS6절에 비교 원시/이미지/영상은 Git 제외 로컬에 보존하고 설명·결과 JSON만 커밋하도록 명시했다. `git add -f`로 ZIP 규칙을 우회하지 않는다. GitHub의100MB 제한은 에셋에도 적용된다. 이후 코드 작업은 CP-MPBUG-4부터 이어 가며 제품1522와 기존 보류/사용자 직접 확인 범위는 유지한다.
