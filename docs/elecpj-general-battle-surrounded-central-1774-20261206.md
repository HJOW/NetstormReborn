# E1774 Surrounded 중앙섬

EL-9e1c2c3b2의 layout2 중앙섬을 일반 Login의 실제72h metadata 수신에 연결한다. 기준은 cpppj 제품1448 `36f16c42a`의 `Login::SurroundedCentral`·`BuildSurroundedCentral`과 고정 원본 `\D\SURROUNDED.FORT`다. 원본 `netstorm.tarc` 안의 실제3188BYTE 자산을 사용한다. 사용자 현재 Fort를 이 이름으로 바꾸거나 캠페인 `surrounding.fort`로 대체하지 않는다.

## 구현과 반납

`general-battle-surrounded-central.js`는 같은 Template 저장소의 지역 sibling0을 만들고, 같은 Login의 실제 파일 정책을 빌려 고정 자산을 지연 읽는다. 지역 currentSlot은9이고 제목 갱신은 선택하지 않는다. 현재 Template/Player 선택을 파일 읽기용으로 임시 교체하지 않는다.

기존 Territory120BYTE reader를 공유 함수로 분리해 지역 Template의 전체20영역을 읽는다. 같은 World의 SetMap 기본 owner1/경계·실제 PlaceAll·지형 생성·같은 Objects stream 부모를 순서대로 사용한다. 이 특수 분기에 없는 장기 중앙 X/Y 기록·Graph 재구성·centralCreated·예측 수 로그를 보충하지 않는다. 실제 metadata의 안내/군도 BYTE 접두와 실패 효과를 유지한다.

정상·파일 정책 예외·배치 뒤 부모 누락 모두 같은 지역 Template를 반납한다. 지역 헤더/ownedImages가 비었는지 실제 저장소로 확인하며, 이미 변경된 월드나 공유 직렬화 버전은 되돌리지 않는다. 현재 원본 Fort의 manager/헤더는 그대로다. 실제 Login/전체 Session 반납 뒤에는 특수 중앙섬 콜백을 거부한다. 웹 공통 Login의 미지원 기본값과 전체 Fort 생성자의 필수 child 검사는 유지한다.

## 발견과 교정

- CPP 최초16사례는 실제 고정 파일 읽기 뒤 전체 Fort 생성자의 child 검사에서 `invalid_argument`로 끝났다. 영역 표만 필요한 Surrounded가 전체 로더를 만들던 결함이다. [CP1448](exe/cpp-surrounded-territory-reader-1448-20261206.md)에서 같은 Territory 읽기 몸체를 분리하고 실제 부모를 연결했다. 교정 전 관측은 `elecpj/out/e1774-before-cpp-fix.jsonl.gz`와 출처 JSON에 보존한다.
- 기존 검사 장면은 checkpoint 외 VFS 읽기를 명시 거부했다. 같은 원본 아카이브를 등록한 실제 `GameFiles`로 준비해 고정 자산 읽기까지 검사하도록 교정했다. 임의 파일/성공값을 반환하지 않는다.
- 등록72h 검사의 음향 장치 누락과 ‘지역 반납 시 공유 직렬화 버전도 복원된다’는 잘못된 기대를 교정했다. 실제 반납은 지역 manager만 비우며 파일 읽기의 공유 version 쓰기는 남는다. 전체 CPP 대조에서 이 값도 비교한다.

## CPP 관측과 검증

관측기는 실제 Client/Session/Login·자기 TEST01 LocalFort·전체 배치 파이프라인을 준비하고 실제 `Login::SurroundedCentral`을 호출한다. 16사례는 일반/권한/서버·반복·normal/runtime 누락·잘못된 패턴 TYPE·readOnly 예외/누락/비읽기전용 정책·정책 중 현재 owner 변경·noRegion·loadingDepth·군도 강제 밀도·terrainEnabled를 포함한다. 실제 layout2를 입력한다.

전체 Session/Player/Core/State·Template·덱/장부/SP/RNG와 Pool·공간·4단계 해시·섬·Chunk·Graph/스택·장기 중앙 위치/모드를 전후로 대조한다. 비활성 물리도 생략하지 않는다. 관측/재생 원문·링크 라이브러리·EXE/DLL·원본 입력과 접근 지정자만 공개한 두 헤더의 해시를 보존한다. 게임 Run/Frame·창·소켓·실제 음향 재생이나 원본 쓰기는 없다.

고정 관측 원문은130,053,664BYTE(SHA-256 `f564a5786175377554139d5401f75916dd765453644849202e8cd0266e421f8a`), gzip4,029,441BYTE(SHA-256 `f600640a20f93e2f2e99234dd68574091f99d4f24f18a4ccd53f29c72d8ed5bc`)다. 16사례의 전체 전후 결과가 일치했다. Node26 집중20/20(20.5821792초)·Node22 집중20/20(32.4030273초), 관련98/98(68.3233279초)·경계/대응표6/6(7.832226초)과 양쪽 lint를 통과했다. 웹 운영 빌드는100.159초/5,926,038BYTE, Electron 렌더러54.698초·호스트14.573초/6,776,992BYTE로 성공했다. 대응표는 웹1,160행/판정 필요0·Electron211행 원천 일치, 경계57파일/직접 throw29곳·15파일을 유지한다. CPP1448의 두 변경 행을 웹②/EL②로 기록하고 base를 올렸다.

Electron 정기 전체1,390/1,390(752.2822619초)을 실패·취소·건너뜀·todo0으로 통과했다. 다음 Electron 전체는 E1777, 웹 Node26/22 전체는 E1776이다. Chromium 고정 시각4/4(5.0분)도 통과했다. 세 화면비의 화면 차이는0픽셀,90/130프레임 덤프의 허용 밖 차이는0이다. 다음 구현은 E1775 FortDescend/전체 snapshot이다. 제품 Start caller·LAN 전송/두 앱 Start·FortDescend는 다음 단위이며 이 단위의 모듈 검증으로 완료 처리하지 않는다.
