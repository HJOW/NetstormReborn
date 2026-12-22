# elecpj 소스코드 배포 ZIP 스크립트 (E2942, EL-SRCPKG-1, 2026-12-23)

AGENTS.md `d606a6e16` 의 새 요구 "elecpj 빌드에 필요한 소스코드와 에셋, 문서만 포함하고 바이너리·기존 게임·타 서브프로젝트 전용 파일은 넣지 않는 소스코드 배포 스크립트(bat/sh)"를 구현했다.

## 파일

| 파일 | 용도 |
|---|---|
| `elecpj/package-source-elecpj.bat` | Windows 진입점 |
| `elecpj/package-source-elecpj.ps1` | Windows 본체 (PowerShell 5.1) |
| `elecpj/package-source-elecpj.sh` | Linux·macOS 본체 (`zip`, 없으면 `python3`) |
| `elecpj/source-package.list` | 두 본체가 함께 읽는 포함 목록 |

## 사용법

```powershell
.\elecpj\package-source-elecpj.bat "D:\배포\NetstormReborn-elecpj-src.zip"
```

```sh
./elecpj/package-source-elecpj.sh /path/NetstormReborn-elecpj-src.zip
```

인수가 없으면 저장 경로를 묻고 빈 값이면 취소한다. 같은 이름의 파일이 있으면 덮어쓰지 않는다.

받은 사람의 빌드 순서 (Node 22.13 이상 또는 24 이상):

```powershell
npm --prefix webpj ci
npm --prefix elecpj ci
npm --prefix elecpj run build
.\elecpj\package-windows-x64.bat
```

## 담는 것과 빼는 것

- 담음: elecpj 의 `main`·`preload`·`src`·`app`(dist 제외)·패키징 도구·설정, 공유하는 `webpj/www`(dist 제외)와 빌드 설정, `fonts/`, `assets/Netstorm.ico`, `cpppj/assets/server`·`modding/v0` 의 두 실행 원문·`third_party/fsr1`, 문서.
- 뺌: `node_modules`·`dist`·`out`·검사 결과 폴더, 실행 파일·라이브러리·압축 파일, `originals/`·`originalCD/` 폴더, dotnetpj 와 cpppj 소스, 시험·복원 도구, webpj 전용 페이지 `index.html`·`debug.html`, 개발 중 저장 게임 `MyOnlineGame.fort`.
- 패키징에 필요한 원본 지도(`.fort`·언어 파일)와 `!rootservers.dat` 는 원본과 같은 바이트로 `assets/original-maps/d/` 에 담는다. 실행 파일은 담지 않는다.

`originals/` 가 없는 배포본에서도 빌드·패키징·개발 실행이 되도록, `elecpj/main/app-paths.js` 의 `legacySourceRoot()` 가 `originals/d` 가 없을 때만 `assets/original-maps` 를 고른다. `main.js`(시작 서버 목록)·`editor-catalog-ipc.js`(편집용 원본 지도)·`tools/package.mjs` 가 같은 함수를 쓴다. 저장소에서의 동작은 바뀌지 않는다.

## 확인 결과

| 검사 | 결과 |
|---|---|
| ps1 배포본 | 6,358개 파일, 약 168MB |
| sh(WSL Ubuntu-26.04) 배포본 | 6,358개 파일, ps1 과 항목 목록 일치 |
| 빈 저장 경로 입력 | ps1·sh 모두 "취소했습니다." |
| `originals`·`originalCD`·dotnetpj·cpppj 소스 항목, 실행 파일·라이브러리 확장자, `MZ`/`ELF` 헤더 파일 | 0건 |
| 저장소 밖 새 폴더에 풀어 `npm ci --offline` → webpj `build` → elecpj `build` (ESLint 포함) | 성공 |
| 그 폴더에서 `package.mjs --platform win32 --arch x64` (배포 검증 포함) | 성공 |

리눅스·맥 패키징은 이 배포본으로 확인하지 않았다. 패키징 결과의 창 실행도 이 단위에서는 하지 않았다.
