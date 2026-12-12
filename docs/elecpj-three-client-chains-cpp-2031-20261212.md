# 세 Client 종속 목록의 실제 C++ 순회 대조 (E2031, 2026-12-12)

E2030에서 원래 풀의 해시와 50바이트를 확인한 두 독립 세 Client 관측을 사용했다. 관측기 `elecpj/tools/three-initial-chain-oracle`은 각 Client마다 별도 C++ `SidPool`에 관측된 부모와 자식의 실제 SID·50바이트를 넣고, `RawSquidDestroy::Destroy`의 PATCH 종속 목록 순회를 실행한다. 원문이 발생시킨 `ReleaseDependent`와 `DestroyDependent` 순서가 같음을 확인하고, 순회 직후 선택 조회에서 의도적으로 중단해 후속 자식 삭제·공간 해제·전체 장면을 실행하지 않는다. 따라서 생성 순서나 실제 삭제 후 상태를 재현한 시험은 아니다.

두 장면, 각 세 Client의 294개 부모에 대해 C++가 방문한 자식 SID·TYPE 순서는 보존된 원본 연결과 모두 일치했다. 6개 풀의 각 49머리·61자식 중 프로세스는 55개이며 나머지는 로컬 목록의 TYPE3 두 개와 TYPE6 네 개다. 결과는 [고정 TSV](../elecpj/tests/fixtures/three-initial-chains-cpp-e2031.tsv)에 두었고 Node 26·22 집중 각 5/5로 원래 관측에서 다시 추출한 294행과 비교했다. Electron lint도 통과했다. 게임 창과 원본 실행 파일은 열지 않았다.

C++ `RawSquidDestroy.cpp` SHA-256은 `5054efd3c642c4e4b4f83cd2afe7edbfeff9d8a3cc55c8d4f2655e5ef0827425`, 연결한 기존 `netstorm.lib`은 `9e6178b4a8bbf60c8fbe52902d61ed6d2eb8412b2834b9778988cafdbbb26975`였다. 독립 예측 지형 생성 순서, 서로 다른 시계의 원인·영향, 같은 조건의 C++ 전체 장면 및 실제 삭제 효과는 계속 남는다.

```powershell
cmake -S elecpj/tools/three-initial-chain-oracle -B extracted/new-chain-oracle -A x64
cmake --build extracted/new-chain-oracle --config Release
node elecpj/tools/three-initial-full-chains.mjs | & extracted/new-chain-oracle/Release/three-initial-chain-oracle.exe
```
