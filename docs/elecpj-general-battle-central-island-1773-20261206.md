# E1773 일반 중앙섬과 metadata 수신

EL-9e1c2c3b1의 일반 중앙섬을 실제 일반 Login의 등록72h 수신에 연결했다. 기준은 cpppj 제품1447 `798369eb4`의 `RawCampaignSession::Impl::BuildCentralIsland`·`PopulateCentralResidences`·Login metadata와 실제 하위 부모다. Surrounded(c2c3b2), FortDescend/snapshot(c2c4), 제품 Start caller(c2d)·LAN 전송/두 앱 Start(c3/e)는 다음 작업이다.

## 구현과 수명

`general-battle-central-island.js`는 기존 공유 `RawCampaignSessionSkirmish.buildCentralIsland`만 호출한다. 같은 World의 원점 배치·장기 중앙 X/Y·지형·거주 구역·군도 분리·Graph를 사용하고 스커미시 전체 계획이나 임시 모드 전환은 실행하지 않는다. 실제72h는 현재 Zone의 중앙섬 표지와 `$` 이름을 확인하고, 안내→군도 BYTE→중앙섬→centralCreated→예측 수 로그의 기존 순서를 유지한다. 실패하면 앞선 쓰기/배치를 보존하며 완료 표지를 쓰지 않는다.

공통 Login에는 중앙섬 장치 확장점을 추가했다. 웹 기본값은 기존 일반/특수 중앙섬의 명시 미지원 오류를 유지하고 Electron 일반 Login만 현재 owner의 일반 중앙섬을 선택한다. 반납한 Login이나 전체 Session은 해당 콜백에서 거부한다. 웹 소스는 Electron 모듈을 import하지 않는다.

공유 중앙섬/거주 구역의 진단은 미리 보관한 콜백 대신 호출 위치마다 현재 `services.ai.assertion`을 다시 읽도록 교정했다. 이는 CPP의 `[this]` 콜백과 같다. 첫 진단 중 장치를 교체한 뒤 두 번째 진단에서 예외를 내는 사례가 이전 장치 재사용을 검출한다. 다른 사례는 진단 중 현재 boss/terrainEnabled를 변경해 이후 선택이 현재 전역을 읽는지도 확인한다.

## CPP 전체 관측

콘솔 관측기는 실제 Client/Session/Login·보호 TEST01 LocalFort와 실제 전체 배치 파이프라인을 준비한 뒤 중앙섬 부모를 실행한다. 게임 Run/Frame·창·소켓·실제 음향 재생이나 원본 쓰기는 실행하지 않는다. 지역 표시 진단 입력만 Native와 같게 연결하고 접근 지정자만 공개한 두 임시 헤더를 사용한다. 원문 메서드/월드 소유자/Pool은 바꾸지 않는다.

24사례는 boss/비boss·terrainEnabled0/1/7·거주 구역·군도/강제 밀도·반복·전투 모드/원점 진단·현재 진단 교체·누락 construction/normal/finish·잘못된 패턴 TYPE·여러 seed·패턴/회전0~3·현재 invalidRegion·맵 크기를 포함한다. 전체 Session/Player/Core/State·Template·덱/장부/SP/RNG와 Pool1,638,400BYTE·공간65536BYTE·4단계 해시·섬3204BYTE·Chunk256×12BYTE·Graph255×6BYTE/4096DWORD 스택·장기 중앙 위치와 모드를 전후로 대조한다. 비활성 슬롯이나 꼬리는 생략하지 않는다.

초기 관측 준비에는 전체 MayPlace 파이프라인이 없어 거주 구역 경로가 명시 오류로 끝났다. 양쪽에 실제 `ConnectGameplayPlacement`/`connectGameplayPlacement`를 준비해 거주 구역 생성까지 비교하도록 교정했다. 성공 반환값/완료 flag로 대신하지 않았다. 이 준비는 독립 typed 관측기의 실제 선행 장치이며 제품 State7의 전체 설치·UI 공개 완료를 뜻하지 않는다.

고정 자료는 원문187,378,578BYTE(SHA-256 `94d09e10c48ed52506a6f1ca3d02d0ca4129363d91036ef9cec6cd51ed844606`), gzip4,810,623BYTE(SHA-256 `f5bd2b7a7878c734bbbe488057b69ae94e56f3e08769322c31166f7e5265af5c`)다. 압축은 가역이며 EXE/DLL·링크 라이브러리·원문과 관측/재생 도구·보호 입력·두 공개 헤더의 출처 해시와 실제 선택 실패 진단을 함께 보존한다. 기존 fixture는 덮어쓰지 않았다.

## 검증

Node26 집중29/29(16.9075123초), 관련 Electron172/172(125.8891545초)·웹73/73(191.3374015초)·중앙섬/군도/경계·대응표14/14(7.7563878초)가 통과했다. 양쪽 lint도 통과했다. Node22 집중29/29(24.5287525초)도 통과했다. 웹 운영 빌드는77.558초/5,925,804BYTE, Electron 렌더러73.311초·호스트26.560초/6,776,758BYTE로 성공했다. 번들 신선도/분리3/3(175.585811초)과 Chromium 고정 시각4/4(5.8분)도 통과했다. 4:3·16:9·16:10의 화면은 차이0픽셀,90/130프레임 덤프는 기존 허용 밖 차이0이다. 웹1,160행·Electron211행 원천 일치와 경계57파일/직접 throw29곳·15파일도 확인했다. 정기 전체는 기존 주기대로 Electron E1774·웹 Node26/22 E1776이다.

실제 등록72h의 생성/중앙 위치·관문/이름 무시·부분 실패·반납 차단과 웹 기본 미지원 오류를 검사했다. 실제 두 앱 Start·공격/포획/희생·승리나 사용자 청취/물리 환경 확인으로 합산하지 않는다. 로그는 `elecpj/out/e1773-*`에 있다. 보호 원본/CD·AGENTS·README 개요와 다른 채팅 파일은 변경하지 않으며 로컬 커밋만 수행한다.
