# 배포판 폴더와 `clean.bat`

2026-12-30 사용자 요청으로 만들었다. 다시 만들 수 있는 큰 파일을 지워 디스크 용량을 확보한다.

## 배포판 폴더

배포판은 저장소 루트의 **`dist/`** 에 만든다. Git에는 들어가지 않는다. 배포 스크립트는 저장 위치를 물을 때 이 폴더를 알려 준다. 위치를 직접 입력하는 방식과 빈 값이면 취소하는 규칙은 그대로다.

보관할 배포판은 `dist/` 밖에 복사해 둔다. `clean.bat dist`는 이 폴더의 모든 파일을 지운다.

## 사용법

```powershell
.\clean.bat
```

인자 없이 실행하면 메뉴에서 고른다. 지우기 전에 목록과 크기를 보이고, `y`를 입력했을 때만 지운다. **되돌릴 수 없다.**

| 인자 | 지우는 것 |
| --- | --- |
| `list` | 지우지 않고 전체 목록과 크기만 보여 준다 |
| `dist` | `dist/` 안의 모든 파일 |
| `old` | `extracted`, `elecpj\out`, `elecpj\extracted`, `webpj\extracted`에 흩어진 예전 배포판(압축 파일, 압축을 푼 폴더, elecpj 패키징 결과) |
| `artifacts` | 같은 곳에 쌓인 시험용 .NET 빌드 산출물(`bin`, `obj`). 옆의 로그와 기록은 남긴다 |
| `build` | 개발용 빌드(`cpppj\build`, dotnetpj 프로젝트의 `bin`·`obj`, `elecpj\app\dist`). 지우면 다시 빌드해야 한다 |
| `all` | `dist`, `old`, `artifacts`. `build`는 넣지 않는다 |

뒤에 `/y`를 붙이면 묻지 않고 지운다. 예: `clean.bat artifacts /y`

## 지우지 않는 것

- 원본 게임과 소스, Git이 관리하는 파일이 든 폴더
- 보존 자료: `extracted\evidence`, `extracted\refined`(디컴파일 결과), `extracted\webpj-oracle`, `extracted\dotnet-oracle-data`. 새 보존 폴더가 생기면 `tools/clean-outputs.ps1`의 `$Protected`에 더한다.
- 연결 폴더(정션)의 너머. 연결만 끊는다.
- 실행 중인 프로그램이 든 폴더

이름이 아니라 내용으로 판정하므로, 배포판이 아닌 압축 파일(시험 기록 등)은 남는다. 시험이나 빌드가 도는 중에는 실행하지 않는다.

## 구조와 시험

`clean.bat`이 `tools/clean-outputs.ps1`을 부른다. 도구가 메뉴와 확인, `old`·`artifacts`·`build` 삭제를 맡고, 승인을 받으면 `clean.bat`이 `dist/`를 비운다. `clean.bat`의 실행부에는 한글을 넣지 않는다. Windows 명령 해석기가 줄을 잘못 끊어 읽어 엉뚱한 조각을 실행한 일이 시험에서 있었다.

두 파일을 고치면 `python -X utf8 tools/testing/clean-bat-check.py`를 돌린다. `extracted` 아래에 가짜 저장소를 만들어 실제로 지워 보며, 취소·입력 끊김·정션·읽기 전용·한글 경로·Git 추적 파일을 확인한다.

## 만든 날의 목록(HJOW-Athlon, 지우지 않음)

| 묶음 | 개수 | 크기 |
| --- | ---: | ---: |
| `dist` | 8 | 2.3 GB |
| `old` | 361 | 118.8 GB |
| `artifacts` | 1,424 | 463.2 GB |
| `build` | 22 | 11.0 GB |
