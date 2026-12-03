# 비편집 Fort의 준비 대여와 완료 공개(E1627, EL-8b3a2d1)

## 범위

cpppj `RawCampaignSession.cpp`(`c7cc50ab025acaf574988e8ebceebfaff79435ed`)의 `IsExistingFortEntry`·`adoptMainMenuFort` 생성자 검사와 `WithExistingEditorPrefixUi`·`WithExistingEditorInstallUi`·`CommitExistingEditorInstall`의 비편집 Fort 조건을 기존 Electron 설치에 연결한다. State3 continuation의 State1/2와 일반 복귀6은 같은 Native prefix가 만든 Editor0·missionPost0·Player/Core/연결표를 빌린다. Editor1·missionPost1인 기존 편집 준비 계약은 유지한다.

명시 `adoptMainMenuFort` 없이 State6을 허용하지 않는다. 일반 복귀6의 후처리는 기존 `battleOver` 부모로 넘기며 다음 상태0을 남긴다. State1/2는 다음4를 남긴다. 전체36DWORD 공통 확정·기존 phase/old·현재 블록의 인접 DWORD·같은 checkpoint/UI/Runtime을 확인한 뒤에만 최종 loaded와 실제 수신 대여를 공개한다. 파일 읽기 전에 실행하는 HUD 범위도 같은 진입 조건을 쓴다.

중단 직전의 실패는 비편집 owner에도 편집 전용 지형 삭제 바인더를 적용하면서 발생했다. 해당 바인더는 실제 Editor1에서만 연결하도록 고쳤다. 비편집 Fort에 편집 모드/missionPost/기술/Player를 덮어쓰거나 별도 Session 복사본을 만들지 않는다.

이 단위는 비편집 Fort 설치의 공개 API 조건이다. 실제 State3 continuation·Tell 뒤 EditorPlayers·Guide 요청의 호출자 연결과 일반 LAN 복귀6의 실제 결과 UI/복구 거래는 후속이다. EL-8b3a2d 전체 또는 LAN 완료로 세지 않는다.

## 검사 기록

실제 Native Client·보호 workspace·Template 파일·Session·HUD 준비 범위·RawLocalMissionState 공통 확정으로 State1/2/6을 각각 검사한다. 같은 Player 저장소·Editor0/missionPost0·UI 전 loaded0·최종 loaded1·다음4/4/0·State6의 battleOver 선택·후처리 전후 SP 보존을 확인한다. State3의 파일 전 HUD 진입은 거부한다. 기존 편집/신규 경로·잘못된 State/다른 소유자·실패 접두와 수신 대여 검사도 함께 실행한다.

첫 재개 검사는 지형 바인더 실패를 넘긴 뒤 편집 경로에서 가져온 고정 SP194025 기대값 때문에 실패했다. 이 단위의 조건은 실제 파일 설치 뒤 UI가 현재 SP를 보존하는 것이므로 같은 Session의 checkpoint 직후 값을 보관해 UI 공통 확정 전후의 불변을 검사하도록 고쳤다. 이를 CPP SP 바이트 동일성 대조로 보고하지 않는다. 다음 관련 검사12건 중11건은 통과했고 State6의 마지막 수신 등록이 여전히 State1/2·다음4만 허용하는 것을 발견했다. 수신 등록도 같은 진입 판정과6의 다음0을 사용하도록 맞췄다.

수신 등록 교정 뒤 집중1/1(101.584초)의 세 상태 모두가 통과했다. 최종 렌더러/호스트 빌드38.559초/6.305초·lint·대응표210행(todo146/partial3/port39)·웹 경계57파일/직접throw29곳·15파일이 통과했다. Electron 번들은6188351바이트(Git 제외)다. 최종 전체 Electron398/398(372.359초, `elecpj/out/e1627-tests-full.log`)과 최종 lint도 통과했다. 실패·취소·미실행0이며, 앞서 관련12건 중 남았던 State6 수신 등록 실패도 전체 회귀에 포함해 해소했다. 원본/CD·AGENTS.md·README 개요는 수정하지 않았으며 다른 세션 변경은 stage하지 않는다. push하지 않는다. 이 단위는 실제 창을 열지 않으며 제품 호출자 검증은 후속에서 수행한다. 정기 웹 전체는E1624 Node26/22 각각7135건 통과를 유지하고 다음 주기는E1628 Node26이다. 공유 웹 소스와 웹 번들은 바꾸지 않는다.
