# Native 장기 배치 상태와 판정기 — E1941

CPP `ClientConstructionGlobals::BindPlacementGlobals`와 `PlacementPipeline`을 기준으로 실제 Native 저장소·Client 게임 전역을 빌리는 `ClientConstructionPlacement`를 추가했다. 원본 초기 Graph·동맹·TYPE와 현재 FullDeck·강제 배치·진단을 연결하고, 독립 기준점·배치 상태·추가 목록·섬 지역 뷰를 유지한다. 전체 판정기는 같은 Pool·해시·자산·장부·finder로 한 번 구성한다. World 또는 Player 할당은 하지 않는다.

웹 집중·연관 검사 27/27은 실제 자산과 10.78 배치 관측 144행을 포함한다. Electron 실제 Native Session 연관 검사는 2/2다. 검사 작성 중 최초 실패 두 건은 빈 추가 목록에 용량을 할당하지 않은 기대와 이미 초기화된 제품 Player base를 0으로 가정한 기대 때문에 발생했고, 목록 용량을 명시하고 기존 base와 비교하도록 교정했다. 현재 단위는 게임이나 창을 실행하지 않았다.

웹·Electron lint/build, 웹 대응표 1,160행 오류 0·Electron 대응표 원천 일치·공유 경계 검사와 웹 번들 소스 일치 1/1을 통과했다. 트리 셰이킹으로 웹 운영 번들은 6,106,188바이트를 유지한다.

이 소유자는 아직 제품 건설 본체에 설치하지 않았다. 전체 `MayPlace` 호출의 현재 Player·동맹·섬 100기록 동기화와 건설 요청 연결, 무작위·보상·영역·승천 및 실제 Session 자동 대여는 후속이다. 별도 기준점 상태와 파이프라인 상태를 구별하여 판정기의 현재 Graph 갱신이 장기 기준점을 덮어쓰지 않게 했다.
