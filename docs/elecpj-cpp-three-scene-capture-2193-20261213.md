# 실제 C++ 세 Client의 전체 LAN 장면 수집 (E2193)

동일 조건 전체 장면 대조에 필요한 C++ 관측 경로를 마련했다. 기존 제품 MCP는 `SessionStateDump`를 노출하지 않으며 CLI `--ui-script`와 함께 쓸 수 없다. 새 CMake 검사 대상은 기존 `app/main.cpp`와 `netstorm.lib`를 사용하되, 빌드 폴더에 만든 `McpServer.cpp` 사본에 읽기 전용 `netstorm_session_dump`의 이름·스키마·분배만 추가한다. 제품 C++ 소스·라이브러리·원본 실행 파일은 변경하지 않았다. 네 교체 지점은 각각 정확히 한 번 있어야 구성에 성공한다.

HJOW-Athlon에서 실제 검사 실행본 창 세 개를 열었다. 각 창은 새 `extracted/e2193-cpp-three-initial/<역할>/UserData`를 사용하며 실제 사용자 폴더를 쓰지 않는다. 기존 `cpp_lan_opponent.Peer`의 stdio MCP·입력·실패 수집·정상 종료를 재사용하고, 서로 다른 등록 ID/이름·Fort·게임 포트만 선택했다. 게임 상태·패킷 ACK·성공·시드·시계를 주입하지 않았다. 실제 메뉴 입력으로 세 참가자 로비→Start→로컬 로그인14를 진행한 뒤 전체 덤프를 두 시점에 읽었다.

| 관측 | host | peer | remote |
| --- | ---: | ---: | ---: |
| 첫 전체 TSV의 슬롯 행(예약 포함) | 5,066 | 6,760 | 6,760 |
| 후속 전체 TSV의 슬롯 행(예약 포함) | 7,245 | 7,245 | 7,245 |
| 기존 Node 관측과 같은 선택의 할당 슬롯 | 7,240 | 7,240 | 7,240 |
| 클라이언트 / 서버 / 예측 영역 | 133 / 378 / 6,729 | 133 / 378 / 6,729 | 133 / 378 / 6,729 |
| 정상 종료 코드 | 0 | 0 | 0 |

첫 보고는 세 창 모두 `raw_mission_loading`이 남아 있었다. 따라서 로컬 로그인14·PlayerKnown은 전체 수신과 로딩창 종료를 대신하는 조건이 아니다. 후속 보고에서는 로딩창이 사라졌고 서버 SID 집합·TYPE·소유자·좌표가 세 창에서 같았다. 이는 EL-9e4d의 C++ 관측 부분을 보강하며 Electron의 실제 HUD/입력 시작 순서 판정까지 완료한 것은 아니다.

후속 덤프 전체 50바이트를 비교한 결과 host–peer의 서버 슬롯은 378개 중43개가 다르며 차이는 +4 3건·+6 4건·+36 39건이었다. host–remote는43개 차이(+4 2건·+6 4건·+36 39건·+42 1건), peer–remote는41개 차이(+4 3건·+6 2건·+36 39건·+42 1건)다. 각 오프셋 건수는 한 슬롯에서 중복될 수 있다. 예측 영역 전체 슬롯 차이는 각각3,819·3,851·3,720개다. 서로 다른 시각의 관측이며 게임/CRT 난수 상태도 다르다. 차이를 정상이라고 간주하거나 마스킹하지 않았다.

실제 제품이 자연 저장한 Fort는 host/peer 각1,336바이트, remote1,338바이트이며 세 Deck 본문은 모두 `00`이다. 항목 있는 자연 저장 Deck의 일반 로드를 검증한 자료가 아니다. Fort·976바이트 checkpoint·`.lan`·격리 설정과 세 전체 TSV, 기존 분석기용 전체 할당 슬롯 사본·출처/해시는 [새 fixture](../elecpj/tests/fixtures/cpp-lan-scene-e2193/manifest.json)에 보존했다. 원시 MCP 기록·PNG·로그는 `extracted/e2193-cpp-three-initial`에 있다. 시작 때 자료 사본에 없는 intro 영상과 종료 때 선택 캐시 파일 열기 진단이 있었지만 세 게임은 종료0이었다. 해당 로그를 지우거나 무오류로 바꾸지 않았다.

검사 종료 후 네 선택 포트의 TCP listener·UDP endpoint는 모두0이었다(`extracted/e2193-os-ports.json`). 기존 원본/CD·C++ 제품·기존 fixture를 수정하지 않았다. 공격·포획·희생·승리·편집기 유닛/다리 배치는 수행하지 않았다.

재현:

```powershell
cmake -S elecpj/tools/lan-scene-oracle -B extracted/new-cpp-lan-build
cmake --build extracted/new-cpp-lan-build --config Release
python -X utf8 elecpj/tools/capture-cpp-lan-scene.py --exe extracted/new-cpp-lan-build/Release/Netstorm.exe --game extracted/cpp-reset-all-1325/game --output extracted/new-cpp-lan-scene
node elecpj/tools/finish-cpp-lan-scene.mjs extracted/new-cpp-lan-scene extracted/new-cpp-lan-build/Release/Netstorm.exe extracted/new-cpp-lan-pools
```

실제 창 실행은 AGENTS.md의 확인·호스트 예외 규칙을 따른다. 출력은 기존 폴더/파일을 덮지 않는다. `finish`는 기존 판번호1 파서·50바이트 분석기로 모든 행을 검사하며, Node26/22 변환 결과의 압축 해제 바이트가 일치했다. 관련 기존 덤프·해시/종속/시계 검사 Node26/22 각8/8, Python 구문 검사·Electron lint가 통과했다. 정기 웹 Node26 전체는7,344/7,344 통과(170,995.3087ms·실패·취소·skip·todo0).

**남은 기준:** 이 자료는 실제 C++ 전투 전체지만 기존 JS 관측과 같은 입력·시각·맵으로 실행한 장면은 아니다. 같은 저장 Fort·설정·시드/시각·생성 순서의 C++↔JS 대조, 항목 있는 자연 Deck·다른 Factory 상태, 재접속 뒤 전체 복원은 계속 남긴다. 기존 E2065~E2075 부품 대조를 전체 장면 일치로 합산하지 않는다.
