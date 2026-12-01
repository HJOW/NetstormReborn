# native 설정·진행 호환과 캡처 저장 — WB04-E1513 / EL-3b

Electron의 설정·진행 저장을 `Saves/options.cfg`에 연결했다. 렌더러의 세 문자열 API와 웹 localStorage 동작은 그대로이며, 모드 패키지는 `Saves/electron-user-state.json`에 남는다. 공유 Config·CP1252 해석·Settings/Progress 정규화기를 순수 CommonJS 호스트 번들로 묶어 메인에서 사용한다. Node API나 호스트 파일 경로는 렌더러/모드에 공개하지 않는다.

## 저장 규칙

- native `currentLanguage` 문자열과 웹 번호를 명시 대응한다: 자동0/빈 값, 영어1, 한국어2, 일본어3, 독일어4, 프랑스어5, 스페인어6. native 언어 번호와 웹 번호를 혼동하지 않는다.
- 원본 `mQdsT` 서명과 `mydoghasfleas` XOR, CP1252 우선 인코딩을 유지한다. CP1252로 나타낼 수 없는 올바른 Unicode는 cpppj EncodeClientOptions처럼 서명 뒤 UTF-8 BOM을 사용한다.
- 실제 cfg를 매번 읽어 미지 native 옵션·주석·다른 그룹·기존 Done*를 보존한다. 쓰기 전에 JSON 전체를 검증하고 같은 폴더의 배타 임시 파일을 flush/close한 뒤 교체한다. 실패하면 이전 파일을 남긴다. 임의 파일명/키와 링크 파일·과대 파일은 거부한다.
- cfg가 없을 때만 E1509 중간 JSON의 설정·진행을 함께 이행한다. 정상 cfg가 있으면 C++ 저장값이 우선이다. 중간 JSON은 복구 자료로 보존하며, 그룹 삭제 뒤에도 빈 cfg 표지를 남겨 옛 값이 다시 이행되지 않게 한다. 실제 전체 초기화/종료는 EL-3c다.

게임의 GIF/PNG/WebM 파일 저장도 메인의 `will-download`에서 사용자 루트의 `Captures`로 보낸다. 앱 소유 다운로드만 받고 파일명 경로 구분자·금지 문자를 제거하며 고유 접두로 기존 캡처를 덮지 않는다. OS 기본 다운로드 폴더나 설치 폴더에 자동 저장하지 않는다. 오류는 취소/보고한다.

## C++ 실제 왕복

`tools/native-options-oracle.cpp`는 기존 cpppj 정적 라이브러리의 SaveClientOptions·Config.LoadBytes를 호출하는 개발 전용 콘솔 도구다. 게임·창·음향·네트워크를 열지 않는다. 원본 파일을 사용하지 않고 검사 폴더만 읽고 쓴다.

```powershell
cmake -S elecpj/tools/native-options-oracle -B elecpj/out/options-oracle -A x64
cmake --build elecpj/out/options-oracle --config Release
npm --prefix elecpj run build
node elecpj/tools/smoke-options-compat.mjs
```

기본 cpppj Release 라이브러리 위치는 `cpppj/build/lib/Release`이며 다른 빌드는 CMake `NETSTORM_CPP_BUILD`로 지정한다. 도구 직접 사용법은 `options-oracle.exe write 출력.cfg`, `read 입력.cfg`, `resave 입력.cfg 출력.cfg`다. read는 코드 페이지와 무관한 값의 UTF-8 hex를 출력한다. 배포 게임에 이 검사 실행 파일을 넣지 않는다.

사용한 netstorm.lib는441,586,048바이트, SHA-256 `5c567605019ba9174dde201f60148c99087bc6551d9d9b8c91a45d098eefef5f`다. **C++ 저장 → Electron 읽기/수정 → C++ 해독/재저장 → 새 Electron 저장소 읽기**가 통과했다. 음량3→4·음악2·한국어→프랑스어·두 합성 Done*와 미지 UnknownNative, 한글/이모지 InstallDir가 보존됐다. 합성 Done*는 실제 승리 검증이 아니다. 결과: `elecpj/out/options-compat-bT20Qz/report.json`.

## 실제 창과 검사

HJOW-Athlon / 192.168.0.94에서 실제 Electron 창의 클릭→타이틀→한국어 메뉴→Tutorial1·로컬 음향/글꼴·격리 모드·재실행 복원을 확인했다. 실제 GIF87a 내보내기가 Captures에 완료됐고 native cfg 존재·재실행 음량4를 확인했다. 오류0·관찰한 외부 요청0·APPDATA 신규 폴더0. `elecpj/out/e1513-native-options/report.json`

읽기 전용 설치 복사본에서도 같은 흐름·native cfg 저장/재실행·실제 GIF 캡처가 통과했다. 설치539파일 해시 불변·NTFS 쓰기 거부 탐침 성공·원래 DACL 복원. `elecpj/out/readonly-2l1Dbm/report.json`

Electron29/29(이행·독립 CP1252/BOM 바이트·미지 키/그룹·교체 실패·다운로드 출처/경로/실패 포함), lint·운영 renderer/host 빌드·대응표/경계 검사 통과. 웹 집중9/9(번들 바이트 일치·기능 선언·호스트 등록/기존 fallback 보존)도 통과했다. 파일명 제어 문자 정리 뒤 다운로드2개와 최종 lint를 다시 통과했다. webpj 제품 소스/번들은 변경하지 않았다. E1512 문서의 마지막 경로/구조 재검사 수는 실제10개로 바로잡았다.

회귀 주기: Node26 3/4(다음E1514), Node22 1/8(다음E1520). 다음은 EL-3c Reset All 후 종료와 늦은 모드 저장 방지다. 사용자 수동/물리 환경 확인·LAN/Edit·표시 기능은 각 후속 단계에 남는다.
