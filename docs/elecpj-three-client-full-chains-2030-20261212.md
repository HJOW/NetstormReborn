# 세 Client 초기 종속 목록 전체 관측 (E2030, 2026-12-12)

E2007의 Node 26·22 독립 세 Client 실제 전투 관측을 각각 다시 읽었다. `elecpj/tools/three-initial-full-chains.mjs`는 각 Client의 전체 SID 정렬, 원래 50바이트·SHA-256과 ProcessForm/Kernel 연결을 확인한 뒤, 할당된 모든 슬롯의 +6 머리와 +4 다음 링크를 따라간다. 순환·누락·원본 삭제 순회에서 허용하지 않는 자식 상태를 거부하고 각 머리와 자식의 원본 바이트·순서를 보존한다. 두 실행을 하나의 맵으로 합치지 않는다.

각 여섯 Client 관측은 모두 머리 49개, 자식 61개였다. 머리는 서버 48개와 클라이언트 1개이며, 61개 자식은 실제 RegularProcess 55개, TYPE3 두 개, TYPE6 네 개다. 클라이언트 쪽 한 목록의 순서는 `3,3,46,6,6,6,6`이다. 모든 55개 ProcessForm이 한 종속 목록에서 실제 PID·부모·Kernel과 연결된다. 서버 머리별 TYPE·이벤트·payload·실행 횟수·shared 순서는 각 장면 안의 세 Client가 같았다. 로컬 객체의 SID, 프로세스 시각, 전체 50바이트와 두 독립 맵이 같다고 주장하지 않는다.

Node 26·22의 새 전체 목록·기존 프로세스/시각 집중 검사는 각각 4/4, Electron lint가 통과했다. 독립 Python 원자료 순회도 같은 여섯 Client의 49머리·61자식·55프로세스와 TYPE 분포를 확인했다. 게임 창은 열지 않았다.

```powershell
node elecpj/tools/three-initial-full-chains.mjs > extracted/full-chains-input.tsv
```

출력은 각 실제 풀의 머리·자식 원본을 C++에 넘기기 위한 입력이며 아직 C++ 전체 장면 대조나 시계 차이의 원인·영향 판정은 아니다. 다음에는 이 원본 연결을 실제 `RawSquidDestroy`의 종속 순회에 제공하고 그 결과를 비교한다. 예측 지형 생성 순서와 같은 조건의 전체 장면은 별도로 남는다.
