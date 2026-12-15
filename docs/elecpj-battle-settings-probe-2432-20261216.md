# 메타 전투 설정 관측 빌드 (E2432, 2026-12-16)

EL-9-47을 완료했다. 기존 독립 빌드는 `HudNsInfoMeta.cpp` 전체가 카메라·CS·옵션 함수 여섯 개를 참조해 링크에 실패했다. 실제 소스 네 파일을 추가하면 다시 커서·Challenge 의존이 생기므로, 임의 대역이나 원문 함수 복제 대신 현행 cpppj 제품 정적 라이브러리 `netstorm.lib`를 연결한다. Windows 시스템 라이브러리도 함께 연결한다. 게임 창은 실행하지 않았다.

기준 소스는 E2431 `9f0d9a26b`이며 `cmake --build cpppj/build --config Release --target netstorm`로 현행 라이브러리를 갱신했다. 추적된 `elecpj/tools/battle-settings-probe`에서 `cmake -S elecpj/tools/battle-settings-probe -B extracted/e2432-battle-settings-build -DREPO=H:/Workspace/git/NetstormReborn`과 `cmake --build extracted/e2432-battle-settings-build --config Release`로 새 디렉터리에서 빌드했다. 다른 위치에서는 REPO를 해당 저장소 절대 경로로 지정한다. MSVC 19.52, x64 Release다.

콘솔 관측기는 실제 `PrepareMetaBattleSettings`를 게임 종류 0~5와 0xffffffff에 호출하고, 각각 서로 다른 초기값을 둔 22쌍을 출력한다. 원래 초안과 새 빌드의 결과가 같고, 새 빌드에서 재실행해도 일치했다. 보존 파일은 7행·688바이트, SHA-256 `58deeb98dfdafb97d5ef7f84fddae83173e27e43d671dc47a349133a22f7b0d6`이며 `.gitattributes`로 원래 CRLF를 보존한다. 제품 라이브러리에서 호출한 C++ 함수의 결과이지 원본 PE 관측이나 JS 제품 검증은 아니다. 실제 메타 배치 비교와 UI 결선은 EL-9-22·46에 남는다.
