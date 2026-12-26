# 소스코드 배포판 만들기

저장소 루트의 `package-source.bat`를 실행하고 **배포본을 저장할 새 디렉토리 또는 빈 디렉토리**를 입력한다. 입력한 디렉토리 안에 저장소의 상대 경로를 유지하여 파일을 배치한다. 압축파일은 만들지 않는다. 빈 값을 입력하면 아무것도 만들지 않고 종료한다.

```bat
package-source.bat
package-source.bat "D:\배포\NetstormReborn-source"
package-source.bat -DryRun
```

첫 번째 인자로 저장 디렉토리를 지정할 수도 있다. 따옴표·공백·한국어·환경 변수(`%USERPROFILE%` 등)를 지원한다. 상대 경로는 명령을 실행한 현재 위치가 기준이며, 원천은 항상 bat가 위치한 저장소다. Windows 10/11의 Windows PowerShell 5.1을 사용하고 Git·Python·개발 SDK는 필요 없다. 실제 처리는 함께 배포하는 `tools/package-source.ps1`이 수행한다.

`-DryRun`은 경로·확장자 기준의 예상 파일 수·전체 용량·최상위 경로별 파일 수를 표시하며, 파일을 복사하거나 디렉토리를 만들지 않는다. 대용량 자료 폴더를 빠르게 확인하도록 일반 파일의 내용은 읽지 않는다. 확장자를 위장한 실행 파일의 헤더 판별은 실제 배포 때 수행하므로 실제 포함 수량은 줄어들 수 있다. 완료는 종료 코드 0, 오류는 1이다. 빈 값 입력에 의한 취소도 0이다.

## 포함되는 자료

- `cpppj`, `dotnetpj`, `webpj`, `elecpj`의 소스·프로젝트 설정·검사 소스·고정 검사 데이터.
- `analyzeManager`, `tools` 및 서브프로젝트 내부의 자체 분석·변환·검증 도구 소스와 문서.
- 루트 문서와 `docs`, 인수인계 문서와 보관본, 소스 스냅숏, 존재하는 디컴파일 텍스트 등 개발 자료.
- `PREPARE.ps1`, `PREPARE.sh`, 빌드·패키징 스크립트, 의존성 잠금 파일, 벤더 소스·라이선스.
- `assets`, `fonts`, `webpj/www/data`, 제품 아이콘과 `cpppj/src/app/Loading-147.bmp` 등 빌드/실행 입력.

현재 작업 폴더의 파일을 읽으므로 **Git 미추적·무시된 소스도 포함**한다. 다른 작업에서 소스나 에셋을 수정하는 동안에는 배포 스크립트를 실행하지 않는 것이 좋다.

`cpppj` 배포와 `dotnetpj`·`elecpj` 빌드가 쓰는 영어·독일어 인트로 `englishintro2x.smk`, `germanintro2x.smk`는 저장소의 `cpppj/assets/MOVIE/`에 있고 같은 자리에 담는다(2026-12-26 CM-ORIG-1, 그 전에는 `originalCD/MOVIE/`에서 복사했다). 게임에 쓰는 영상 에셋이며 작업 중 촬영한 동영상은 아니다. 없으면 복사 전에 오류로 종료한다.

## 제외되는 자료

- `originals`, `originalCD`, 구판 원본 폴더와 `originalPatches`의 설치/패치 바이너리. 자체 작성한 `originalPatches/README.md`는 포함한다.
- `screenShots`, `playingVideos`, 제품 에셋 경로 밖의 이미지·음성·영상 캡처. `docs`와 검사 fixture에 들어 있는 화면 캡처도 제외한다. 해당 캡처를 참조하는 문서의 링크나 화면 비교 검사는 배포본만으로 사용할 수 없을 수 있다.
- 모든 깊이의 빌드 출력(`build`, `bin`, `obj`, `out`, `dist`, `publish`, `Debug`, `Release`, CMake 캐시가 있는 디렉토리 등), EXE/DLL·목적 파일·라이브러리·디버그 파일·WASM·컴파일 캐시·배포 압축파일.
- 확장자가 없거나 다른 확장자로 바뀐 PE·ELF·Mach-O 실행 파일. 실행 에셋과 검사 데이터인 `.bin`, `.dat`, `.tarc`, `.shp`, `.mus`는 확장자만으로 제외하지 않는다.
- `node_modules`, Python 가상환경·캐시, Git 메타데이터, 로컬 AI/IDE 상태, 로그·덤프·시험 출력.
- 심볼릭 링크와 junction. 링크를 따라 원천 밖 파일이나 자기 자신을 복사하지 않으며, 제외한 링크 수를 출력한다. 필수 입력이 링크여서 빠지면 오류로 종료한다.

`extracted` 관찰/시험 사본에서는 디컴파일 코드·자체 도구·문서·JSON/TSV 등 텍스트 자료만 포함한다. 반복 복사된 게임 데이터와 실행 상태의 바이너리는 제외하고, 제품 에셋은 정식 관리 경로에서 포함한다.

웹 `www/dist`와 Electron `app/dist`의 번들도 빌드 출력이므로 제외한다. `webpj`와 `elecpj`에서 각각 의존성을 복원하고 빌드해야 한다.

```bat
npm --prefix webpj ci
npm --prefix elecpj ci
npm --prefix webpj run build
npm --prefix elecpj run build
```

다른 프로젝트의 환경 구축·빌드 방법은 루트 `README.md`, `cpppj/README.md`, `analyzeManager/README.md`를 따른다. 의존성 설치에는 네트워크가 필요할 수 있다.

**원본 바이너리를 요구하는 기존 작업의 한계:** C++ 제품과 시험은 `originals` 없이 컴파일하고 돌릴 수 있다. 원본 실행 파일이나 CD판이 필요한 시험은 건너뛴다. C++ 배포 스크립트는 2026-12-27부터 `originals`가 없으면 `assets/game-data`와 `assets/original-maps`를 쓴다([근거](originals-free-build-20261227.md)). 원본 대조·재디컴파일 도구도 원본 설치본이 있어야 한다. 닷넷 배포 스크립트가 동봉할 11.01 `R.exe`는 포함된 C++ 소스로 다시 빌드해야 한다. 원본 파일이 필요한 동작까지 독립 실행 가능한 게임 배포본으로 바꾸는 작업은 이 소스 복사 스크립트의 범위 밖이다.

## 대상 보호와 복사 검증

저장소 내부·저장소 자체·저장소를 포함하는 상위 디렉토리, 링크를 경유하는 경로와 비어 있지 않은 대상은 거절한다. 파일 덮어쓰기·삭제는 하지 않는다.

복사한 모든 파일의 SHA-256을 원천과 대조하며, 전부 성공한 뒤 대상 루트에 `SOURCE_DISTRIBUTION.json`을 만든다. 장부에는 배포 상대 경로·원천 상대 경로·크기·SHA-256이 들어 있고 사용자 절대 경로는 들어 있지 않다. 완료 장부 자체는 장부의 파일 목록에 포함하지 않는다.

도중에 실패하면 일부 파일이 대상에 남을 수 있으므로 오류를 해결하고 다른 빈 디렉토리에 다시 실행한다. 완료 장부가 없는 결과는 완성된 배포본으로 취급하지 않는다. 생성된 배포본에서 다시 `package-source.bat`를 실행할 수도 있다.

집중 검사는 `powershell -NoProfile -ExecutionPolicy Bypass -File tools/tests/package-source.tests.ps1`로 실행한다. 게임을 실행하거나 별도 GUI 창을 만들지 않는다.

## 확인 기록 (2026-12-26)

- 인트로 영상 위치를 `cpppj/assets/MOVIE/`로 바꾼 뒤 집중 검사 106개 단언과 실제 저장소 `-DryRun`이 통과했다.

## 확인 기록 (2026-12-20)

- Windows PowerShell 5.1 집중 검사 **105개 단언 통과**. 실제 bat의 한국어·공백·셸 특수문자가 있는 경로 입력, 포함/제외 규칙, 해시 장부, Git/CD 없는 재배포, 빈 입력 취소, 기존 대상/원천 내부/드라이브 루트/junction 보호, 필수 에셋 누락을 확인했다.
- 실제 저장소 `-DryRun` 종료 코드 0. 예상 **250,382개 파일·36,390.8MiB(약 35.5GiB)**, 링크 78개 제외. 작업용 분석 텍스트와 옛 소스 사본까지 포함하므로 일반 게임 배포본보다 크다. 수량과 용량은 현재 파일 구성에 따라 바뀐다.
- 실제 파일 복사와 SHA-256 대조는 임시 가상 저장소에서 확인했다. 위 약 35.5GiB 전체를 별도 디렉토리로 복사한 검증은 수행하지 않았다.
