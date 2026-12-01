# 파일 저장 어댑터 — WB04-E1509 / EL-2b

기준은 EL-2a `1a6bb541d`다. 공유 게임의 저장 소비자를 플랫폼 경계로 통일하고 Electron은 메인 프로세스의 파일 저장소를 사용한다. 웹 기본값은 기존 localStorage다.

## 구현과 범위

- `getPlatformStorage`는 생성 시 저장 언어 선택·설정/진행/모드 초기화·Reset All·설정 JSON 불러오기에 같은 저장소를 제공한다. Settings·Progress·ModStore·reset-storage는 원래 저장소 주입을 받으므로 해당 본체를 다시 작성하지 않았다.
- 색표 파일도 `createPlatformColorMapFiles`로 생성한다. 웹 기본값은 앱 수명의 기존 MemoryColorMapFiles다. 파일 기반 색표 캐시는 EL-3의 자동 생성 파일 연결에서 처리한다. 제공자가 잘못된 객체를 돌려주면 빈 성공으로 대체하지 않는다.
- Electron의 `window.netstormHost.storage`는 getItem/setItem/removeItem 세 문자열 API뿐이다. sandbox preload의 동기 IPC는 실제 디스크 저장이 끝난 뒤 복귀한다. 파일 경로·임의 IPC 채널·Node 객체를 렌더러나 모드에 공개하지 않는다. 메인은 기존 최상위 앱 문서 확인을 먼저 적용하고 불허 연산/필드/키·비문자열·한도 초과를 거부한다.
- `Saves/electron-user-state.json`에 형식/버전과 세 게임 키를 UTF-8로 저장한다. 읽기는 매번 최신 파일을 사용해 다른 키의 변경을 보존한다. 손상·다른 버전·비일반 파일·과대 파일은 빈 정상 저장소로 덮어쓰지 않는다. 같은 디렉터리의 독립 임시 파일을 write/fsync/close한 뒤 rename하며 실패 시 원래 파일을 보존하고 자신이 만든 임시 파일만 정리한다. 임시 이름의 난수는 메인 프로세스 crypto이며 게임 난수를 소비하지 않는다.

**EL-3과의 경계:** 이번 JSON 파일은 문자열 저장 계약을 실제 디스크에 연결하는 중간 형식이다. cpppj `options.cfg`/Done* 호환·중간 JSON 설정의 이관은 EL-3b, Saved Games 위치 변경은 EL-3a, 초기화 뒤 종료와 늦은 모드 저장 차단은 EL-3c다. 현재 Reset All은 파일 키를 지운 뒤 공유 게임의 기존 새로고침 경로를 따른다. native 파일 저장/초기화 차수를 완료로 세지 않는다. 원본/CD·실제 cpppj 사용자 설정은 변경하지 않았다.

## 검증

- 웹 저장 소비자 집중54/54: 플랫폼·설정 JSON·진행·초기화·모드 패키지/저장. 별도 추가한 주입/색표 생성 검사도 통과했다.
- Electron 전체18/18: 실제 파일을 새 인스턴스에서 읽기, 다른 키 보존, 게시 실패 시 이전 바이트/임시 정리, 손상/한도/불허 키, 공통 설정·진행·모드/초기화 왕복, IPC 호출자·연산/필드 거부와 직렬화 오류 응답 등.
- webpj·elecpj lint/build 통과. 웹 번들5,885,654바이트, Electron 번들5,886,935바이트.
- HJOW-Athlon의 실제 한국어 Electron 창에서 Tutorial1·소리·모드를 실행한 뒤 종료/새 프로세스로 재실행했다. 음량4·합성 `DoneElectronStorageProbe=1`·모드 enabled가 파일에서 복원됐고 localStorage의 설정/진행/모드 세 키는 모두null이었다. 합성 진행 키는 저장 왕복 검사용이며 자연 승리/미션 해제 검증으로 세지 않는다. 콘솔/pageerror0·첫 실행 관측 외부 요청0·APPDATA 새 폴더0. 원문/PNG는 Git 제외 `elecpj/out/e1509-file-storage/`.

웹 Chromium8/8이 통과했다. 세 화면비 고정 시각의 화면0픽셀·허용 밖 덤프0, Reset All 영어/한국어의 취소·확정·최초 실행, JSON 복사/불러오기·오류/취소 보존·한국어 재초기화, Tutorial6 안내 가격/미션 난이도 변경 차단을 확인했다. 정기 전체 회귀의 최신 기준은 직전E1508(7,065/7,065)이며 이 단위의 집중 검사를 전체 회귀로 세지 않는다.

**검사 조립 교정:** 공통 readModPackage는 Acorn parse 주입을 요구하므로 실제 webpj 분석기를 제공했다. Progress.get의 미존재 반환은 undefined이며 파일 저장소 getItem의 null과 구분하도록 기대값을 고쳤다. 제품의 기존 반환 계약은 변경하지 않았다.
