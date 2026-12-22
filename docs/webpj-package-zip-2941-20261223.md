# webpj 배포 ZIP 스크립트 (E2941, WB-ZIPPKG-1, 2026-12-23)

AGENTS.md `d606a6e16` 의 새 요구 "배포판 zip 생성 스크립트도 bat, sh 로 개발하여야 한다. 파일 생성 경로를 입력받고, 전체 / 축소(번들 안 된 js 와 debug.html 제외) 여부를 선택받아야 한다"를 구현했다.

## 파일

| 파일 | 용도 |
|---|---|
| `webpj/package-webpj.bat` | Windows 진입점. 인수를 `package-webpj.ps1` 에 넘긴다 |
| `webpj/package-webpj.ps1` | Windows 본체 (PowerShell 5.1) |
| `webpj/package-webpj.sh` | Linux·macOS 본체 (`zip`, 없으면 `python3`) |

## 사용법

```powershell
.\webpj\package-webpj.bat
```

```powershell
.\webpj\package-webpj.bat "D:\배포\NetstormWeb.zip" slim
```

```sh
./webpj/package-webpj.sh /path/NetstormWeb.zip full
```

- 첫 인수는 만들 ZIP의 경로(파일명 포함), 둘째 인수는 `full`(`1`, `전체`) 또는 `slim`(`2`, `축소`)이다.
- 생략한 값은 입력받는다. 빈 값을 입력하면 취소로 보고 종료코드 0으로 끝난다.
- 같은 이름의 파일이 있으면 덮어쓰지 않고 실패한다.
- Node와 `webpj/node_modules` 가 있으면 낡은 번들을 먼저 다시 만든다. 없으면 저장소의 번들을 그대로 담는다.
- ZIP 안 구성: `webpj/www` 의 파일, `LICENSE-Netstorm.txt`, `README-배포.txt`(정적 웹 서버로 여는 방법).
- elecpj 파일은 담지 않는다.

축소판은 `debug.html` 과 `dist/` 밖의 `.js`·`.mjs` 를 뺀다. 번들 `dist/netstorm.bundle.js` 만 남으므로 `index.html` 은 그대로 동작한다.

## 확인 결과

| 검사 | 결과 |
|---|---|
| bat/ps1 전체 ZIP | 웹 파일 2,156개, 약 133.7MB |
| bat/ps1 축소 ZIP | 웹 파일 1,047개, 약 129.5MB |
| sh (WSL Ubuntu-26.04) | 전체 2,156개 / 축소 1,047개 |
| 빈 저장 경로 입력 | ps1·sh 모두 "취소했습니다.", 종료코드 0 |
| 축소 ZIP의 번들 전 js·`debug.html` | 0건 |
| ZIP 안 elecpj 파일·역슬래시 경로 | 0건 |
| 두 ZIP을 새 폴더에 풀어 headless Chromium(ko-KR) 실행 | "클릭하여 시작" → 메인 메뉴 진입, 한국어 표시, 페이지 오류 0건, HTTP 400 이상 0건 |

브라우저 확인은 headless 로만 했다. 실제 창에서의 플레이 확인은 이 단위의 범위가 아니다.
