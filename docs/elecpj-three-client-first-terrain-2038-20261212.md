# 최초 지형 생성기의 실제 호출과 전투 프레임 (E2038, 2026-12-12)

서로 다른 두 실제 세 Client TCP 전투를 다시 실행하고, 각 Client에서 **첫 캐시를 만든 `RawTerrainStamp` 인스턴스 하나**의 `frameAt` 호출에 대해 좌표·프레임과 호출 전후 게임/CRT 난수 상태를 기록했다. 원래 함수를 그대로 호출하고 값은 쓰지 않았다. 캐시 생성 당시 여섯 Client 모두 앱 상태는 `mainMenu`, Client phase는 3이었다. 따라서 이 인스턴스의 목록을 뒤에 생성된 전투 지형 전체나 그 생성 순서로 취급하지 않는다. 전체 풀과 원자료는 [Node26](../elecpj/tests/fixtures/three-terrain-frames-e2038-node26.json.gz), [Node22](../elecpj/tests/fixtures/three-terrain-frames-e2038-node22.json.gz)에 보존했다.

| 독립 실행의 같은 시드 쌍 | 최초 인스턴스 호출 | 좌표·반환 프레임·호출 전후 두 난수 | 이후 전투의 같은 예측 SID 중 프레임 차이 |
| --- | ---: | --- | ---: |
| Node26 Client 1–2 | 각 681건 | 모두 일치 | 1,335개 |
| Node22 Client 2–3 | 각 663건 | 모두 일치 | 81개 |

각 인스턴스의 좌표는 원본의 Y 외부·X 내부 순서였고 CRT 상태가 바뀐 호출은 최초 캐시 생성 한 번이었다. 호출 사이에도 게임 난수 상태가 달라진 구간이 있으므로 `frameAt`만 난수를 소비했다고 가정하지 않는다. 두 쌍의 이후 전투 비교에서는 해당 예측 SID의 TYPE·좌표 비트가 일치했고 프레임 DWORD를 별도로 집계했다. 최초 인스턴스 호출이 같다는 사실은 전투 생성기 호출이나 최종 슬롯이 같다는 증명이 아니다. 다른 시드 Client 및 독립 실행끼리는 장면을 같은 것으로 취급하지 않는다.

실제 세 Client 관측은 Node26·22 각 1/1, 계측 없는 기본 시험 Node26 1/1, 새 원자료·기존 지형/재시드 집중은 각 버전 5/5, Electron lint 통과다. 게임 창은 열지 않았다. 관측 재생은 `NETSTORM_THREE_INITIAL_TRACE_TERRAIN=1`, `NETSTORM_THREE_INITIAL_TRACE_FRAMES=1`, `NETSTORM_THREE_INITIAL_CAPTURE`에 저장소 루트 `extracted` 아래 새 파일을 지정하고 `node --test --test-name-pattern='^세 Client 초기 전투:' elecpj/tests/lan-battle-reconnect.test.mjs`를 실행한다. 이후 **전투 단계의 별도 지형 생성기**와 난수 소비·C++ 전체 장면 비교가 남는다.
