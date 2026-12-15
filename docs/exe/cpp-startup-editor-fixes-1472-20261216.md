# CP1472 시작 화면·Edit 경로 이동 오류 수정

2026-12-16 사용자 제보 두 건을 HJOW-Athlon에서 점검했다. 현재/마지막 디컴파일 PC는 모두 HJOW-Athlon이며 `extracted/refined/`가 있다. 원문 변경·재디컴파일은 없다. AGENTS.md의 해당 호스트 실행 확인 예외를 적용하고 모든 실제 실행은 `extracted/cp1472/` 아래 `NETSTORM_USER_DATA`로 격리했다.

## 원인과 수정

1. **향상 모드 스플래시 출력 보류.** 메인 루프가 `BeginFrameOutput`을 호출한 뒤 State42의 동기식 `RunTitleBitmaps`에 들어간다. 이후 일반 프레임 끝까지 돌아오지 않고 세 장을 기다리지만, `Screen::Update`는 그 기간의 모든 출력을 deferred로 버렸다. `PresentIndependentFrame`으로 동기식 완성 화면만 즉시 출력하며 다음 일반 프레임의 보류는 유지한다. 그림·팔레트·3초 간격·입력 건너뛰기·게임 갱신 횟수는 바꾸지 않는다.
2. **원본 EXE 없는 설치의 로딩 그림 누락.** `assets/game-data`처럼 데이터만 있는 설치에서 `loadingBitmap_`은 원본 EXE 리소스를 열지 못해 비어 있었다. 원본 10.78 RT_BITMAP147을 그대로 보존한 `cpppj/src/app/Loading-147.bmp`를 자체 147번 리소스로 포함하고, 외부 원본 리소스를 읽지 못하면 자체 리소스를 사용한다. 크기는 328×464·8bpp, DIB SHA-256은 `039d495fee732e6fdf94ef4cf169c30a185e1e8727a8d12898d5ac661c2c2466`이다. 글꼴 내장이나 원본 파일 변경은 없다.
3. **Edit 장부의 절대 경로 고정.** 기존 장부는 source/work 절대 identity가 바뀌면 항목 검증 전에 `편집 이관 장부 root identity 불일치`로 종료했다. 설치 이동·다른 배포본 실행·사용자 저장소 이동을 지원하도록 두 이전 identity를 진단용으로 읽고, 전체 서명/항목/상대 키/상태/끝 범위 검증 뒤 현재 identity만 원자적으로 저장한다. 기존 상대 키와 완료 삭제·Pending 기록을 보존하며 기존 편집본을 덮거나 지워진 맵을 다시 이관하지 않는다. 실제 경로 접근은 계속 현재 `EditorFiles`의 보호/링크 경계를 거친다. 저장 실패 owner의 poisoned 처리·잠금·손상 장부 거부는 유지한다.

이전 identity는 경로 접근이나 이전 파일 삭제에 사용하지 않는다. 장부 파일 형식은 v1 그대로다. 이관 초기화나 사용자 실제 저장소 수동 수정 없이 기존 파일을 다음 Edit 진입에서 읽을 수 있다.

## 검증

변경 전 제품1471의 실제 창에서 기본 모드는 세 스플래시를 표시했지만 향상 모드는 약9초 동안 로딩 문자 화면에 머물렀다. 데이터 전용 설치의 로딩 그림은 두 모드 모두 없었다. 같은 정상 v1 장부에 이전 설치 identity를 기록한 Edit 진입은 제보와 같은 오류·종료1로 재현됐으며 장부는 바뀌지 않았다.

| 검사 | 결과 |
| --- | --- |
| Release 제품·R·관련 두 검사 EXE 빌드 | 종료0. 아래4병렬 명령, VS18/MSBuild18. |
| 편집 파일 집중 | **53/53**, 실패0. 설치/사용자 경로 이동·편집본/삭제 보존·이동 중 손상/Pending/쓰기 실패 새4건 포함. |
| 타이틀 수명 집중 | **4/4**, 실패0. 창 없는 실제 DIB에서 일반 보류→독립 즉시 출력→다음 일반 보류를 검사했고 기존 원본33입력/State42/경로 검사도 통과. |
| 로딩 리소스 | 원본과 새 EXE의 RT_BITMAP147 **153,256바이트 전부 일치**. |
| 실제 창800×600 기본/향상 | 두 실행 종료0. 두 모드의 로딩 중앙328×464는 원본 BMP와 RGB 전부 일치. 스플래시 세 장의 완성800×600 화면은 수정 전 기본 모드와 각각 전체 SHA-256 일치. |
| 실제 향상 전체화면 | 논리1024×768→실제1920×1080 레터박스에서 로딩·스플래시 세 장·메뉴를 확인, 종료0. |
| 실제 향상 FSR 전체화면 | 선택1920×1080·논리1280×720에서 스플래시 세 장·메뉴 확인, 종료0. 이 실행은 초기 로딩 캡처를 놓쳤으므로 FSR 로딩 그림 확인으로 세지 않는다. |
| 실제 Edit 경로 이동 | 같은 이전 설치 identity의 장부로 오류 없이 최초/재진입·메뉴 복귀·종료0. 미완료432파일 이관·목록431행. 완료 삭제한 `alerted.fort`는 재등장하지 않음. |
| 실제 Edit 새 프로세스 재시작 | 두 진입 모두 복사0·로딩창0·장부 바이트 불변, 종료0. |

전체화면 최초 시도는 게임 창이 전경이 아니어서 다른 앱 픽셀이 캡처됐다. 해당 PNG는 버렸고 화면 검증으로 세지 않았다. 자체 PID 창을 한 번 활성화하고 실제 전경을 확인한 뒤 두 전체화면 실행을 다시 관측했다. 일반800×600 두 실행과 Edit 최초/재시작을 합쳐 **수정 후 유효 제품 GUI6회 모두 정상 종료0**, 강제 종료0이다. 자연 플레이·음향 청취·전체 회귀·새 ZIP 검증으로 확대하지 않는다.

```powershell
cmake --build cpppj/build --config Release --target NetstormCpp NetstormRoot netstorm_editor_file_tests netstorm_file_tests --parallel 4 -- /p:UseMultiToolTask=true /p:MultiProcMaxCount=4 /p:EnforceProcessCountAcrossBuilds=true
cpppj/build/bin/Release/netstorm_editor_file_tests.exe
cpppj/build/bin/Release/netstorm_file_tests.exe --filter TitleBitmapLifetime
```

검증 원시 자료는 Git 제외 `extracted/cp1472/`와 `extracted/cp1472-build.log`다. `before`/`after`는 실제 시작 화면, `editor-before`/`editor-after`는 제보 오류 재현/수정·재시작, `fullscreen-active`/`fsr-active`는 전경 확인 뒤 실제 전체화면이다. `startup-pixel-check.json`·`loading-resource.json`은 독립 바이트/픽셀 대조 결과이고 `editor-tests.log`·`title-tests.log`는 집중 검사 원문이다.

AGENTS.md·originals·originalCD·기존 fixture 합계 **2,816파일**은 기준 해시와 검사 뒤 이름/전체 SHA-256이 동일하며 추가/삭제0이다(`protected-check.json`). README 개요와 사용자 실제 저장소도 수정하지 않았다.

최종 Release `Netstorm.exe` SHA-256: `1aab88beb6d43bb90f66734fe4fa98ed26df6025b68101bfe6c5812ad043c729`, `R.exe`: `28fa45404933b1165c3d8aa746f8aefaa3aa8d4e82a06b32999d1347ed38806a`. 새 ZIP은 만들지 않았다.

## 다른 판본

- DN `Host/EditorCatalogLedger.cs`와 Electron `main/editor-catalog-workspace.js`에도 identity 고정 거부가 남아 있어 [DN-CP1472-1](../../LEFT_JOBS.dotnetpj.md#dn-cp1472)·[EL-CP1472-1](../../LEFT_JOBS.webpj.md#el-cp1472)로 후속을 등록했다. 이번 작업은 CPP 제품 수정이며 해당 판본 구현 완료로 세지 않는다.
- DN 타이틀은 `HostTitleBitmaps.Present`에서 실제 `Display`를 호출하고 향상 출력은 미구현이다. WB/EL은 비동기 TITLE 상태·Canvas 출력이고 향상은 잠겨 있다. 같은 동기식 deferred/GDI 리소스 결함은 없다. webpj는 Edit 제외다.
- 다른 판본의 중지·재개 순서, 자연 플레이/실물 LAN 등 기존 사용자 확인 범위는 유지한다. 새 ZIP은 만들지 않는다.
