# Electron 패키지 배치 검증 — WB04-E1523

## 범위와 근거

EL-11a의 패키징 도구와 실행 폴더 배치를 구현했다. 선행은 E1507 실행 셸, E1508 로컬 글꼴, E1512 사용자 데이터 루트, E1513 native 설정, E1522 전체화면 입력이다. 공유 게임 소스·웹 배포물은 변경하지 않았다. Windows ZIP 스크립트(EL-11b), favicon·실제 창 아이콘(EL-11e), 다른 대상의 실제 실행은 별도 단계다.

도구는 `@electron/packager` **20.3.1**, PE 자원 검증은 `resedit` **2.0.3**, 런타임은 기존 **Electron 45.5.0**으로 고정했다. 설치 감사는 취약점0이다. 패키징 API는 설치된 패키지와 [공식 API](https://electron.github.io/packager/main/interfaces/Options.html)를 확인했다. 실행 중 다운로드·자동 업데이트는 추가하지 않았다.

## 구현과 사용

`elecpj/tools/package.mjs`는 고유 스테이지와 고유 출력 폴더를 사용한다. `main`·`preload`·운영 번들·진입 문서만 실행 코드로 넣고, 개발 의존성·도구·시험·사용자 저장은 제외한다. 두 프로젝트의 번들을 먼저 만든 뒤 다음처럼 실행한다.

```powershell
npm --prefix webpj run build
npm --prefix elecpj run build
node elecpj/tools/package.mjs --platform win32 --arch x64
```

마지막 JSON의 `directory`가 완성된 폴더다. Windows/Linux는 실행 파일 옆 `fonts/`, `resources/data/`, `resources/app/`를 사용한다. 맥 글꼴은 `Netstorm.app/Contents/Resources/fonts`다. 실행 파일 이름은 Windows `Netstorm.exe`, 나머지 `Netstorm`이다. 지원 조합 다섯 개를 제한하고 macOS 패키징은 macOS에서만 허용한다. 실제 맥 ad-hoc 서명은 EL-11d에서 검증한다.

원본 `assets/Netstorm.ico`와 같은 ICO를 패키징에 사용한다. ICO SHA-256은 `bd4c18c5cb5f42bc49a1de0c6d6623643fd5377f575e95a1de60a05f01e4f068`이다. 두 프레임(32·16픽셀)의 색표·DIB·투명 마스크를 완성된 PE의 `RT_ICON`과 바이트로 대조한다. PNG/ICNS도 같은32픽셀 원본에서 추출했다. Windows 파일 속성의 FileVersion/ProductVersion은 **11.01**, 제품명은 **NetStorm 11.01**, 저작권은 **Copyright 2026 HJOW**다. 패키지 매니페스트의 SemVer는11.1.0이다.

공개 자산 매니페스트509파일을 배포 폴더에서 크기·SHA-256으로 전부 검증한다. 글꼴 항목은 외장 `fonts`로 대응하며 저장소의 모든 글꼴과 허가문을 동봉한다. Electron 고지 외에 프로젝트 `LICENSE-Netstorm.txt`, 두 잠금 파일의 설치 패키지401개에 대한 `licenses/manifest.json`과 고지 원문을 넣는다. 개발 의존성의 실행 코드는 들어가지 않는다.

## 검증과 한계

- HJOW-Athlon, Node26.13.0, Windows x64. AGENTS의 실제 창 확인 예외 호스트다.
- `verifyPackage`가 실행 파일·호스트·번들·자료·외장 글꼴·원본 아이콘·개발 디렉터리 비포함을 검사했다.
- 실제 패키지 실행은 `elecpj/tools/smoke-package.mjs`로 독립 사용자 루트에서 확인했다. 클릭→타이틀→메인 메뉴→캠페인1-1 브리핑→전투 진입, 음량 설정3 저장, 정상 종료코드0이다. 화면 두 장을 열어 확인했다. 포획·희생·공격·승리 시험은 수행하지 않았다.
- 렌더러의 `require`·`process`는 undefined, 사용자 루트는 해당 시험 폴더, 관측된 HTTP 자료 요청0, renderer 오류0이다. 시작 이전을 포함한 외부 통신 전수 검증·CSP는 EL-12에 남는다.
- Electron Node 검사60/60, lint·대응표210행·경계59파일/직접오류29곳 검사를 통과했다. 웹 공유 소스를 바꾸지 않아 E1522의 Node26 전체7,092/7,092 결과를 유지한다.
- 초기 패키지의 버전 문자열11.1.0을 PE 재편집으로11.01에 맞췄다. 허가문 추가 시 Electron의 기존 `LICENSE`와 충돌한 최초 실패는 기존 파일을 보존하고 `LICENSE-Netstorm.txt`로 고쳤다. 실패 출력도 삭제하지 않았다.
- 최종 고지 포함 패키지의 첫 재실행은 부모 CDP의 `Runtime.evaluate`10초 제한에 걸렸다(`e1523-package-final-smoke/report.json`). 개별 관측 제한60초·전체 준비180초와 최초 탐색 중 문맥 소멸 재관측을 적용한 뒤 같은 패키지 재실행이 정상 종료까지 통과했다(`e1523-package-final-retry/report.json`). 이 제한은 검사 도구에만 있다.
- ARM64·리눅스·맥의 실제 실행과 각 ZIP 압축 해제 실행을 이 결과로 대신하지 않는다. ZIP 생성은 EL-11b~d에서 검증한다.

검사 산출물은 Git 제외 `elecpj/out/e1523-package-win-x64/`, 최종 `e1523-package-final-retry/{report.json,main-menu.png,mission.png}`, `elecpj/out/e1523-package-final.json`과 `elecpj/out/packages/build-8CY4aT/Netstorm-win32-x64`에 있다. 각 도구는 기존 출력·원본·실제 사용자 설정을 덮거나 삭제하지 않는다.
