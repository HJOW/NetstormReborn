# E3031 — 모드 개발 문서 `moddev`를 elecpj 배포판에 넣기 (2026-12-26)

작업 PC HJOW-Athlon. EL-MODDEV-1을 닫는다. 게임 소스와 번들은 바꾸지 않았다. 공통 문서 [`moddev`](../moddev/index.html)는 cpppj 단위 1581~1582에서 만들어졌다.

## 바꾼 것

- `elecpj/tools/package.mjs`가 `moddev` 폴더를 실행 파일 옆에 그대로 복사한다. 맥은 `Netstorm.app` 옆이라 앱 서명에 영향을 주지 않는다. 다섯 배포 스크립트가 모두 이 도구를 쓴다.
- 같은 도구의 배포 검증이 문서도 본다. 세 언어의 문서가 하나라도 빠지거나, 저장소와 바이트가 다르거나, 목록에 없는 파일이 섞이면 배포가 실패한다.
- `elecpj/source-package.list`에 `moddev`를 더했다. 없으면 소스 배포판에서 배포판을 만들 수 없다.
- 새 시험 `elecpj/tests/package-moddev.test.mjs`(2건)와 새 도구 `elecpj/tools/smoke-moddev-examples.mjs`를 더했다.

webpj 배포판에는 넣지 않는다. AGENTS.md가 요구하지 않는다.

## 확인

| 배포판 | 문서 25개가 저장소와 같음 | HTML 링크 120개 |
| --- | --- | --- |
| Windows x64 ZIP | 같음 | 모두 열림 |
| Windows ARM64 ZIP | 같음 | 모두 열림 |
| 리눅스 x64 ZIP | 같음 | 모두 열림 |
| 리눅스 ARM64 ZIP | 같음 | 모두 열림 |
| 맥 | macOS가 없어 만들지 못했다 | — |

리눅스 ZIP은 이 PC에 리눅스가 없어 `package-linux-x64.sh` 대신 그 스크립트가 부르는 두 도구(`package.mjs`, `package-linux-zip.py`)를 Windows에서 직접 실행해 만들었다.

Windows x64 압축 해제본에서 튜토리얼의 세 예제를 하나씩 켜고 두 번째 훈련(Tutorial2)에 들어갔다. 세 예제 모두 문서에 적힌 기록을 남겼고, 03-selection은 자기 사제를 실제로 선택했다. 오류로 꺼진 모드는 없었다. 예제는 게임의 모드 저장소에 바로 설치했다. 파일 선택 창은 이번에 다시 보지 않았다.

배포 관련 시험 6건, 분리 검사 2건, lint가 통과했다. 소스 배포판(6,506개 파일)에 문서 25개가 들어 있고, 새 폴더에 풀어 빌드와 Windows x64 배포 폴더 만들기까지 됐다([E3032](elecpj-exit-delay-packaged-3032-20261226.md)에서 확인).
