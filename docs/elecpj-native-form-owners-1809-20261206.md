# E1809 Native Form 본체의 현재 필드와 선택 DWORD

2026-12-06. EL-9e1c3b3b2b1b3c2c2c2a 완료. 장기 부모의 선행인 공개 Gump/Depend Native 본체와 세 Form의 선택/함수 소유권을 복원했다. 실제 Storage 장기 getter·현재 약한 통지/pin 소비는 후속이다.

## 구현

GumpFormHost.bindCurrent/currentType은 현재 전체 TYPE getter와 실제 가상 삭제를 빌린다. Native Create/Take는 같은 공장의 현재 TYPE/생성자를 선택한다. Native owner/parent/setOwner는 원시 필드를 직접 읽고 쓰며 기존 typed의 클래스/free 선검사를 추가하지 않는다. 현재 가상 삭제는 함수 사본을 선택하여 호출한다.

DependFormHost.bindVirtualDestroy는 실제 가상 삭제/검색 시작 진단 두 함수를 요구하고 등록 중에는 호출하지 않는다. Native watcher/notify는 상대의 현재 VT가 고르는 CommonContainedParent를 사용한다. 조회/제거는 먼저 TYPE<70 FormFinder 후보를 고르고 현재 Depend TYPE과 비교한다. 기존 typed와 bindNativeFind 진단 경로는 유지한다. Native 삭제는 현재 함수 사본을 사용한다. 두 호스트의 가상 flags는 unsigned DWORD로 전달하여 JS 비트 연산의 signed 표현을 CPP와 맞춘다.

Gump/Depend/ContentLifetime은 최초 fallback 함수 값을 복사하고 selectedRaw를 공통 삭제까지 전달한다. Content의 효과 함수 묶음도 CPP 값 소유권을 따른다. 외부 입력 객체의 함수 변경이 이미 구성한 본체를 바꾸지 않으며, 내부 함수를 통한 현재 Runtime 조회는 유지한다. World/Runtime 성공 대체나 Native 활성화 flag는 추가하지 않았다.

## CPP 근거

- `elecpj/tools/native-form-owners-probe.cpp`, `native-form-owners-oracle.mjs`, `native-form-owners-oracle/CMakeLists.txt`, `elecpj/tests/native-form-owners.test.mjs`.
- 새 fixture `native-form-owners-cpp-20261206.tsv`·JSON, 252행. 81974바이트. SHA-256 `606da2239f77d184115584f87937e517071d7e67a6a634b25bb8417e6980e9a9`.
- Gump 결합4행은 함수 누락·정상·교체·실패 뒤 기존 현재 owner 유지를 비교한다. Create/Take16행은1/2/3/6/70/187/188/ffffffff의 실제 Factory/Pool·부분 상태와 진단이다.
- Gump 필드80행은 Native/typed×live/wrongTYPE/wrongVT/free/zero/reserved/dead/ownerZero×owner/parent/setOwner/notify/destroy다. 소유 ID 전체 DWORD·실제 원시 슬롯/카운터·가상 선택/첫 예외를 비교한다.
- 선택3행은 세 Form의 외부 fallback 변경 뒤 최초 함수 값/전체 선택 DWORD를, Depend 결합3행은 두 함수 누락/정상을 비교한다.
- Depend140행은 Native/typed×14변형×watcher/has/remove/notify/destroy다. 현재 상대 Form/자산/미지 VT·다른 TYPE/VT·FormFinder 자산 후보·죽은 watched 조기 반환·통지 뒤 필드/진단 정상복귀·notice/find/assert 첫 예외·전체4슬롯/카운터/공통 깊이를 대조한다.
- 가상 flags6행은 Gump/Depend×0/80000000/ffffffff이며 JS signed 입력도 실제 uint32_t와 같은 값을 전달한다.
- 실제 CPP 공개 호스트/공장/풀/공통 삭제기를 사용했다. 독립 TYPE 입력의 네 생성자 주소는 기존 FormTypeInputs의 실제 메타데이터다. 가상 외곽 경계는 기록 후 실패하며 성공 삭제를 합성하지 않는다. 게임 Frame/GUI·소켓은 실행하지 않았다. CPP 라이브러리/EXE·DLL·본문·FormTypeInputs·최종 probe/collector/CMake/독립 입력 SHA18개를 고정했다. 기존 fixture는 바꾸지 않았다.
- E1808 정기 전체 중에는 Git 제외 out 사본에서만 준비했다. 기존 제품 JS의6그룹 실패와 preview246행 일치를 기록했고, 실제 반영 후 unsigned flags까지 확장했다. 초안245/246행은 out에 보존한다.

## 검증

최종 CPP252행 집중7/7, 0.4077923초. Node22 v22.23.5 집중7/7, 2.626198초. 제품 관련31/31, 44.8162908초·웹 관련96/96, 9.7151165초. 양쪽 lint 통과. 대응표/경계15/15, 15.5026879초·양쪽 빌드·번들 신선도1/1, 66.0639482초가 통과했다. 웹5,950,579바이트·Electron6,879,544바이트다. 최종 레시피/실행 파일과 CPP 출처18개의 SHA도 일치한다. 다음 정기는 Electron E1810·웹 Node26 E1812·Node22 E1816이다.

## 남은 작업

GumpFormHost/DependFormHost/ContentFormLifetime을 Electron 분할 원천의 port로 마감한다. 대응표225행(port113·adapt25·partial14·todo60·skip12·-1), root57(port45·adapt12)이다. 고정 웹 대응표 상태는 유지한다.

실제 장기 DependForms/GumpForms·현재 VT 통지/UI와 pin 정상/예외, ContentForms/ContentLifetime·부모/포획 안내·가상50/Reward 결합은 남는다. DefaultProcessAssetHooks/ProcessFormDispatch·자산 효과/실제 선택 해제·Regular/현재 World·private writer/첫 Host·Client3장치/Native Session·제품 설치/guard·두 Ready도 남는다. 이 primitive 판정을 장기 소비의 완료로 합산하지 않는다.

원본/CD·다른 채팅 변경과 공격/포획·희생·승리 검사 제한을 보존했고 push하지 않았다.
