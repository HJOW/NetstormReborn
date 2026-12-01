# 사용자 색표 파일 캐시 — WB04-E1516 / EL-3d

EL-2b에서 남긴 실제 파일 제공자를 연결했다. 공유 웹의 MemoryColorMapFiles는 그대로이고 Electron만 `createColorMapFiles`를 주입한다. 논리 이름은 `cache/!color.dat`, 실제 위치는 사용자 루트의 `Cache/!color.dat`다. 원본 파일 순서 `[2,7,6,4,3,5,1,0,8]`의9표·2304바이트를 평문 그대로 저장하므로 별도 JSON/헤더/바이트 변환을 넣지 않는다.

메인 IPC는 최상위 앱의 고정 read/create/append만 받는다. 파일명·경로·임의 핸들은 공개하지 않는다. 1MiB 한도·일반 파일/폴더·링크 거부·Uint8Array 입력을 확인하고 읽기는 복사본이다. 원본의 즉시 생성/이어 쓰기·짧은 파일 부분 읽기 규칙을 유지한다. 파일 부재만 miss이며 권한·종류·장치 오류는 성공/miss로 숨기지 않는다. 매 쓰기를 닫기 전 동기 반영하므로 Node 파일 핸들을 renderer 수명에 걸쳐 보관하지 않는다. Reset All은 이 에셋 캐시를 보존한다.

## 바이트와 실제 화면

원본 x86 `colorsort-fixed-input-x86.tsv`639행을 독립 입력/기대로 사용해 ClientColorSortInput의9표 전체가 실제 디스크2304바이트와 같음을 확인했다. 새 파일 장치/소유자에 다른 빨강 인수를 주어도 재생성 없이 저장된 같은 표를 읽는다. 부분 파일·사본·닫힘·파일/IPC 실패/경로/권한도 검사했다.

실제 Electron 두 프로세스는 같은 새 사용자 루트를 순서대로 사용했다. 25ms 고정 시각의 시작 그림360프레임 뒤 Tutorial1의90·130프레임에서 **논리 픽셀786,432바이트·BGRX 팔레트1024바이트·Session 덤프가 전부 동일**했다. 두 번째 실행에서 캐시의 SHA-256과 수정 시각도 그대로다. 해시는 `ac1205f05c99c526235676c93f06ad6c6a60c49e161e3fef3cd5a695fa1eaad1`이다. 이 검사는 진입/고정 대기까지이며 공격·포획·희생·승리를 수행하지 않았다.

결과는 Git 제외 `elecpj/out/color-cache-IAxGkU/report.json`과 miss/hit의90·130 PNG·픽셀/팔레트·덤프다. 완전한 논리 화면 비교이며 PNG 압축 메타데이터로 같은 화면을 판정하지 않는다.

```powershell
npm --prefix elecpj run build
node elecpj/tools/smoke-color-cache.mjs
node elecpj/tools/smoke-electron.mjs
node elecpj/tools/smoke-readonly-install.mjs
```

일반 실제 창의 한국어 메뉴→Tutorial1·실제 음향·격리 모드·GIF 캡처·재실행 복원과 캐시2304바이트도 통과했다. 오류0·관찰한 외부 요청0·APPDATA 신규 폴더0(`elecpj/out/e1516-cache-shell/report.json`). 읽기 전용 설치 복사본에서도 사용자 Cache에만 생성됐고 설치 파일 내용 불변·NTFS 쓰기 거부 확인·DACL 복원이 통과했다(`elecpj/out/readonly-ru28p3/report.json`). 검사 복사본에는 미연결 로그 준비 모듈도 들어 있어 파일 수는 그 시점의 작업 트리 기준이다. 원본/실제 사용자 데이터는 변경하지 않았다.

현재 단위 대상 Electron36/36(기존33+색표3), 웹 색표/플랫폼 집중15/15, lint·운영 renderer/host 빌드 통과. EL-4의 미연결 로그 준비 검사4개는 이 단위 집계와 구분했다. 웹 소스/번들은 변경하지 않았다. Electron renderer5,890,343바이트다.

EL-3a~d를 마쳤다. 회귀 주기는 v26=2/4(다음E1518), v22=4/8(다음E1520). 다음은 EL-4의 실제 로그 연결/오류 시나리오다. EL-7의 WebMCP 미지원 대안은 E1515 사용자 결정대로 electron-mcp-server이며 다시 선택 대기로 돌리지 않는다.
