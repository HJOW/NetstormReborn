# 세 Client 초기 풀 전체 관측 — E2005

기존 세 Native Client 초기 전투 검사에서 실제 TCP와 원래 프레임을 진행해 로그인 완료, 서버 객체의 TYPE·소유자·좌표 일치와 지연 FIFO의 연속 안정 구간을 확인한 직후, 세 풀의 할당된 SID와 각 50바이트 전체를 읽었다. 게임 상태나 성공 신호는 쓰지 않았다. Node26과 Node22에서 각각 독립 실행해 [Node26 관측](../elecpj/tests/fixtures/three-initial-e2005-node26.json.gz)과 [Node22 관측](../elecpj/tests/fixtures/three-initial-e2005-node22.json.gz)을 보존했다. 두 실행은 각각 다른 무작위 장면이므로 서로 같은 맵으로 비교하지 않는다.

| 실행 | Client별 할당 수 | 각 Client의 클라이언트 / 서버 / 예측 SID 수 | 호스트와 첫 피어의 다른 50바이트 슬롯 수 |
| --- | ---: | --- | --- |
| Node26 | 7,320 | 126 / 336 / 6,858 | 2 / 4 / 3,814 |
| Node22 | 9,407 | 122 / 318 / 8,967 | 3 / 3 / 5,247 |

각 실행 내부에서 세 Client의 할당 SID 집합은 같았다. 호스트와 첫 피어의 예측 영역 차이 중 +36 프레임 바이트가 다른 슬롯은 각각 3,745개와 5,181개였다. 두 피어끼리의 예측 영역 차이는 각각 97개와 90개였고, 서버 영역 차이는 각각 3개였다. 양 실행에서 서버 영역의 차이는 +4 또는 +6에 있었으며, 클라이언트 영역의 같은 SID는 서로 다른 TYPE일 수도 있었다. 각 관측의 RNG 상태와 게임 시각은 원자료에 함께 저장했다. 이 수치는 각 한 번의 실제 관측이며 항상 같은 차이가 난다는 뜻은 아니다.

현재 C++ `RawSquidPopParent.cpp`에서 +4는 공간 해시 다음 SID이고 +33은 해시 단계이며, `SquidFrame.cpp`에서 +36은 프레임이다. `RawSquidDestroy.cpp`의 +6은 종속 목록 머리다. 필드 의미를 확인한 것이며, 차이를 정상으로 간주하거나 무시한 것은 아니다. 같은 조건의 C++ 전체 장면·생성 순서와 결과 대조는 여전히 필요하다.

재생 가능한 분석기는 다음과 같이 실행한다. 입력의 정렬·50바이트 폭·할당 비트와 전체 SHA-256을 검사하고 기존 출력은 덮지 않는다. 별도 Python 계산으로 두 관측의 모든 영역·SID 유무·50개 오프셋 집계가 분석기와 일치함을 확인했다. 세 Client 실제 초기 검사는 Node26·Node22 각 1/1, Electron lint·경계·대응표가 통과했다. 게임 창은 실행하지 않았다.

```powershell
node elecpj/tools/analyze-three-initial.mjs elecpj/tests/fixtures/three-initial-e2005-node26.json.gz extracted/new-summary.json
```
