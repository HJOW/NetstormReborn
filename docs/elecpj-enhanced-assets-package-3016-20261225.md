# E3016 — elecpj 배포본의 향상된 에셋 (EL-14-04) (2026-12-25)

작업 PC HJOW-Athlon. elecpj 배포 ZIP과 소스코드 배포판에 두 배 그림 묶음과 출처 고지를 넣었다. 기능 설명은 [E3015](elecpj-enhanced-assets-display-3015-20261225.md)에 있다.

- 위치는 `resources/app/enhanced/`(묶음 `pack-2x/`, 고지 `NOTICE.txt`)다. webpj 자산 폴더와 섞지 않는다.
- 다섯 대상이 같은 `elecpj/tools/package.mjs`를 쓰므로 모두 들어간다. 스크립트는 게임과 같은 규칙으로 묶음 전체의 SHA-256을 검사하고, 목록에 없는 파일(업스케일 도구나 AI 모델)이 섞이면 실패한다.
- 소스코드 배포판에는 `assets/enhanced` 전체가 들어간다.

## 확인

| 항목 | 결과 |
| --- | --- |
| Windows x64 ZIP | 315 MB → 364 MB(묶음 57 MB). 압축 해제본에서 켜기·끄기·재시작·1-1·게임 중 메뉴까지 통과(한국어, 1920×1080) |
| 묶음에서 파일 하나를 지운 배포본 | 켜짐으로 저장돼 있어도 원본 그림으로 시작한다. 로그에 `outputMissing:gif/title7.png`가 남고 행을 눌러 끌 수 있다 |
| Linux x64 ZIP | 281 MB → 329 MB. 만들 때의 묶음 검사만 통과했다. **실행은 확인하지 않았다**(이 PC의 WSL이 시작되지 않는다) |
| 소스 배포판 | 219 MB, `assets/enhanced` 40개 파일 포함 |
| Windows ARM64·Linux ARM64·맥 | 같은 스크립트지만 이번에 새로 만들지 않았다 |

다시 확인할 때는 `NETSTORM_TEST_EXE=<압축을 푼 Netstorm.exe> node elecpj/tools/smoke-enhanced-assets.mjs <새 폴더> korean`을 쓴다.
