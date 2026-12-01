# 플랫폼 선언과 외장 일본어 글꼴 — WB04-E1508 / EL-2a

기준은 EL-1 `47f020ec8`이다. `new Netstorm({ platform })`가 호스트 이름·기능 선언·선택적 일본어 글꼴 제공자를 받는다. 웹 소스는 Electron 코드를 import하지 않는다. 기능 객체는 복사 후 고정하며 잘못된 불리언·저장 종류·글꼴 제공자는 생성 시 거부한다.

## 연결 범위

웹 기본값은 `kind=web`, `canQuit/hasDisplayModes/hasEditor/hasLan=false`, `storageKind=localStorage`다. 기본 일본어 제공자는 기존 Google Fonts 경로를 유지한다. Electron은 실제 preload 종료 API가 있으므로 `canQuit=true`, 아직 연결하지 않은 해상도/Edit/LAN 기능은 false다. 기능 선언을 UI에 반영하는 것은 EL-5/EL-8/EL-9다. 저장소는 EL-2b·EL-3 전까지 localStorage를 그대로 쓴다.

Electron 진입점은 전용 플랫폼을 주입한다. 일본어는 루트 `fonts/NotoSansJP-VariableFont_wght.ttf`를 앱 주소 `/data/fonts/`로 읽어 `Noto Sans JP` FontFace(가변 굵기100~900)를 등록한 뒤 기존 공용 Canvas 래스터라이저에 전달한다. 성공/취소/실패에서 자신이 등록한 글꼴만 반납한다. 개발 실행도 프로젝트 `fonts`를 읽는다. 배포판은 기존 경로 설계대로 Windows/Linux 실행 파일 옆, macOS Resources의 외장 fonts를 읽으며 EL-11에서 배치를 검증한다.

공유 원본 이식량에 새 플랫폼 모듈을 가산하지 않도록 대응표 도구의 플랫폼 경계 목록에 등록했다. webpj 번들은 소스 변경 때문에 재생성했으며 Electron 전용 코드·글꼴 경로는 웹 배포물에 들어가지 않는다. 원본/CD·오라클·진행 판정 규칙은 변경하지 않았다.

## 검증

- 집중 Node: 웹 플랫폼/기존 일본어9/9, Electron 전체12/12.
- webpj·elecpj lint와 운영 번들 빌드 성공. 웹 번들5,884,916바이트, Electron 번들5,885,877바이트.
- 실제 일본어 Electron 창: 클릭→타이틀→메뉴→Tutorial1 안내 ‘다음’, 로컬 Noto FontFace loaded, 효과음218·음악3·음악 재생 소스, 모드 sessionStart, 렌더러/모드 Node 비노출, 클립보드 읽기 성공. 콘솔/pageerror0·외부 요청0·APPDATA 신규 폴더0. HJOW-Athlon 예외 호스트, Windows x64,1024×768,DPR1. 원문/PNG는 Git 제외 `elecpj/out/e1508-japanese/`.

Chromium 검사는5통과·실제 CDN 접속1건 미실행이다. 4:3·16:9(1280×720)·16:10(1280×800)의90프레임 논리 화면은 기존 cpppj 오라클과0픽셀,90/130프레임 덤프는 기존 허용행(`sp`·`player:*`) 밖 차이0이다. 같은 입력 두 실행의 덤프/픽셀도 같으며 고정 시각이 꺼지면 수동 프레임 진행을 거부한다. 기존 웹 일본어 CDN 차단 뒤 영어 대체도 통과했다.

Node26.13.0 정기 전체 회귀는7,065/7,065, 실패/미실행0으로 통과했다(773.17초, 원문 `elecpj/out/e1508-node26.log`). EL-2b 저장소 어댑터·EL-2c 명시 오류 등록은 다음 단위다. 실제 청취·모국어 문장 교정·다른 OS 배포 실행은 이번 검증 범위에 포함하지 않는다.
