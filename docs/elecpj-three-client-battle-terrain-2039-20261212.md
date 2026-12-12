# 세 Client 전투 지형 생성 호출 관측 (E2039, 2026-12-12)

E2038의 최초 생성기는 메인 메뉴 phase3에 속하므로 전투 지형을 따로 추적했다. 서로 다른 두 실제 TCP 세 Client 전투에서 `RawNormalTerrainWorldBinding.generateOriginal`의 각 호출을 감싸고, 그 호출 안에서 실제로 쓰인 `GameRandom` 객체의 동일성으로 Client를 식별했다. 그 수명 안의 `frameAt` 좌표·반환 프레임과 호출 전후 게임 난수 상태를 기록하고 원래 반환과 상태 변경을 그대로 유지했다. 두 관측 모두 식별되지 않은 생성 호출은 0개였고 각 Client에서 메뉴 1개와 전투 관련 영역 4개가 관측됐다. 계측은 실행 시간과 초 단위 재시드 경계에 영향을 줄 수 있다.

각 생성기의 최초 난수 호출 안에서 Client가 식별되므로 첫 `frameAt`의 `beforeGame`은 추정하지 않고 null로 남겼다. `initial.gameRandom`은 그 생성기의 **첫 실제 게임 난수 호출 직전** 값이다. 원본 슬롯 SHA-256과 두 전체 기록은 [Node26](../elecpj/tests/fixtures/three-battle-terrain-e2039-node26.json.gz), [Node22](../elecpj/tests/fixtures/three-battle-terrain-e2039-node22.json.gz)에 보존했다. 두 실행은 독립된 맵이다.

| 독립 실행의 같은 캐시 쌍 | 전투 영역(생성 순서) | 같은 좌표 순서에서 다른 반환 프레임 수 |
| --- | --- | --- |
| Node26 Client 2–3 | 0 / 62 / 63 / 64 | 0 / 0 / 50 / 0 |
| Node22 Client 2–3 | 0 / 67 / 68 / 69 | 0 / 0 / 49 / 0 |

각 쌍의 네 전투 영역에서는 대응 호출 수·좌표 순서와 영역 bounds가 같았다. 달라진 세 번째 영역에서만 첫 난수 호출 직전 상태가 서로 달랐고, 오른쪽 상태는 왼쪽 상태의 게임 난수 LCG 한 번 전진 결과와 같았다. 예를 들어 Node26 영역63은 `2124878251 → 2376086788`, Node22 영역68은 `1277871112 → 2827504667`이다. 이것은 상태가 한 단계 떨어졌다는 관측이며 실제로 어느 코드가 그 추가 호출을 수행했는지는 아직 확인하지 않았다. 마지막 영역의 해당 상태는 다시 같았다. 다른 캐시를 가진 Client 쌍, 서로 다른 두 맵, 생성기의 반환 프레임과 나중의 최종 슬롯을 섞어 일치한다고 판정하지 않는다.

세 Client 실제 시험은 Node26·22 각 1/1, 계측 없는 기본 시험 Node26 1/1, 새 관측·기존 최초 지형/재시드 집중은 각 버전 4/4, Electron lint 통과다. 게임 창은 열지 않았다. 재생은 `NETSTORM_THREE_INITIAL_TRACE_TERRAIN=1`, `NETSTORM_THREE_BATTLE_TERRAIN_TRACE=1`, `NETSTORM_THREE_INITIAL_CAPTURE`에 저장소 루트 `extracted`의 새 파일을 지정한 뒤 `node --test --test-name-pattern='^세 Client 초기 전투:' elecpj/tests/lan-battle-reconnect.test.mjs`로 실행한다. 다음에는 영역 사이 실제 난수 호출·재설정을 관측하고 같은 조건의 C++ 전체 장면과 대조해야 한다.
