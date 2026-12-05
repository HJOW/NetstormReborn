# E1772 일반 참가자 전투 섬

EL-9e1c2c3a의 일반 Login에 참가자 섬 생성 부모를 연결했다. cpppj 제품1447 `798369eb4`의 `RawCampaignSession::Impl::BuildBattleIsland`와 그 실제 하위 몸체가 기준이다. 중앙/Surrounded 섬(c2c3b), Native FortDescend/snapshot(c2c4), 제품 World 공장/완료·State7~10과 두 앱 Start(c2d/c3/e)는 후속이다.

## 구현

`general-battle-island.js`는 공통 `RawCampaignSessionSkirmish`의 참가자 `buildBattleIsland`만 호출한다. 스커미시 전체 계획이나 일시 모드 변경은 실행하지 않는다. 같은 현재 World의 Territory·PlayerBounds·섬 기록·지형 생성·boss 객체 reader·Graph를 사용한다. 일반 Login의 클라이언트 `buildFort`와 서버 `makeBattleIsland`에 연결했고, 서버 신규 원격 이미지에도 기존 실제 Open/Read 부모를 순서대로 연결했다. 반납한 Login/전체 Session 접근은 기존 수명 관문에서 거부한다.

공통 Login의 `serverFortDevices()`는 기존 웹 미지원 경계를 그대로 제공하고 Electron 일반 Login이 실제 부모를 제공한다. 웹에서는 Electron 모듈을 import하지 않는다. 공통 참가자 섬의 AI 진단은 원문 `[this]`처럼 호출 위치마다 현재 서비스를 재조회한다. 실제 Territory 읽기 도중 진단 장치를 교체하고 현재 지도 범위를 잘못된 입력으로 만드는 검사에서, 새 장치의 예외가 섬 기록 생성 접두를 보존함을 확인한다.

공통 `RawSurfaceWorld`의 자산 소유자 분배에는 생산 변경 카운터를 읽는 함수만 전달하는 기존 연결 오류가 있었다. 실제 `makeAssetOwnerDispatch`의 계약은 읽기/쓰기 `{value}` 참조이므로, 같은 장부를 읽고 쓰는 holder로 교정했다. TEST01 boss 객체 복원 시 C++의 생산 변경9회와 달리 JS는6회만 기록하던 차이가 이 수정으로 해소됐다. 전체15사례가 이 경로의 회귀를 검사한다.

## 실제 C++ 관측

콘솔 관측기는 실제 Client/Session/Login과 보호 원본 TEST01을 읽는 `LocalFort(1)`을 구성한 뒤 실제 `BuildBattleIsland`를 호출한다. Run/게임 Frame·GUI·실제 음향/소켓은 실행하지 않고 원본은 쓰지 않는다. 정상·server·boss/비boss·반복·owner0/9·부모 누락·빈 객체 섹션·19번 영역 선택·잘못된 piece/짧은 Territory 등15사례를 기록한다.

각 사례의 전체 전후 Session/Player/Core/State·SP/RNG·배지/덱/장부·현재 Template와 함께 Pool 전체1,638,400바이트(32,768×50), 공간65536바이트,4단계 해시 전체, 섬3204바이트, Chunk256×12바이트, Graph255×6바이트와4096 DWORD 스택을 보존한다. 비활성 Pool 슬롯이나 Graph 꼬리를 지우거나 생략하지 않는다. 실제 공유 비용·공급원/공장 목록은 `TotalCost()`·`Providers()`·`Factories()`로 관측하며 JS도 같은 현재 공유 목록을 읽는다.

이 관측은 typed SurfaceStorage에 실제 Native Client와 같은 표시 진단 입력을 명시해 준다. typed 생성자의 기본 섬 진단은 `SessionMissing`이므로, 접근 지정자만 공개한 두 임시 헤더로 같은 실제 Islands의 `assertionAt`을 실제 `SurfaceStorage::AssertDisplay`에 연결한다. 객체/Pool/월드 소유자나 메서드 몸체는 바꾸지 않는다. CMake가 만든 헤더가 원문에서 `private:`만 `public:`으로 바꾼 것인지 수집기가 검증한다. 실제 Native 전송/ClientConstructionGlobals 전체 소비자 검증은 후속 c2d/c3이며, 이 진단 연결을 그 완료로 세지 않는다.

외부 생산 표시·효과음·위치 음향은 양쪽에서 동일 요청과 인자를 관측한다. 위치 음향의 반환은 명시 입력 장치가 받은 사운드 항목이며 실제 재생을 뜻하지 않는다. SoundList 초기화도 양쪽에서 수행해 대체 소리 항목이 들어간 같은 표를 사용한다. 이 과정에서 C++ 시험의 누락 효과음/표시 진단/위치 소리 콜백으로 중단된 경우와, 관측기의 비공유 `totalCost` 필드를 읽은 경우를 발견해 시험 장치를 교정했다. 게임 결과를 맞추는 출력 수정이나 마스킹은 하지 않았다.

관측 JSONL은 원문 전부를 gzip으로 가역 압축한다. 실행 파일/DLL·링크 라이브러리·CPP 원문/계열 include·관측/재생 도구·보호 자산과 압축 전후 해시를 함께 저장한다. 기존 고정 자료는 덮어쓰지 않는다.

## 검증

고정 원문116,061,883바이트(SHA-256 `d754bf2cb1848c8c1bca8b433db1d04b8075984399d46333a98b16e3bbe8bb61`), gzip2,754,522바이트(SHA-256 `f3e500fe6e461d79e82cce1d5ba58a409b4abd4aee3a80a4cd3e2db7b1300691`)의15사례가 모두 일치했다. Node26/22 집중은 각각19/19(13.8626981초/14.1339147초), 관련 검사는232/232(37.8700241초) 통과했다. 양쪽 lint도 통과했다. 웹 운영 빌드는73.976초/5,925,706바이트, Electron 렌더러44.015초·호스트10.970초/6,776,660바이트로 성공했다. 대응표는 웹1,160행·Electron211행을 유지하며 웹 경계57파일/직접 throw29곳·15파일, 경계/대응표6/6도 통과했다. 웹 Node26 정기 전체7,173/7,173(655.2282337초)을 실패·취소·미실행·todo0으로 통과했다. Chromium 고정 시각4/4(2.1분)도 통과했고 4:3·16:9·16:10 화면 차이0픽셀,90/130프레임 덤프 허용 밖 차이0을 확인했다. Electron 정기는 E1774, 웹 Node26/22 정기는 E1776이다. 등록된2ah의 자기/원격 Fort→실제 섬→revision, 서버에 설치된 실제 원격 이미지/참가자 섬, 현재 진단 교체/부분 실패와 반납 후 차단을 검사한다. 전체 게임 완료나 Ready를 수동 설정하지 않으며 실제 두 앱 Start 완료로 합산하지 않는다.

검사 로그는 `elecpj/out/e1772-{focus-node26,focus-node22,related-final,web-lint-final,electron-lint-final,web-build-final,electron-build-final,web-full-node26,fixed-time,final-boundaries}.log`다. 원본/CD·AGENTS/README 개요는 변경하지 않았고 로컬 커밋만 수행한다.

커밋 전 공백 검사에서 재생 보조 파일의 끝 빈 줄을 정리했고 CPP 관측을 다시 수집했다. 압축 전후 관측 해시는 모두 동일하며, 출처 해시와 집중19/19(5.6674218초)을 다시 확인했다. 사용자 요청에 따라 이 단위를 마무리한 뒤 목표를 일시 중지하며 다음 구현은 E1773 일반 중앙섬이다.
