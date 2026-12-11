# 세 Client 초기 서버 해시 링크의 C++ 좌표 대조 — E2006

E2005의 두 실제 초기 풀 관측에서 같은 서버 SID의 +4 WORD가 서로 다른 세 Client 쌍을 모두 추출했다. 두 독립 장면에서 고유 서버 객체는 7개이며 쌍별 행은 14개다. 각 행의 두 링크는 서로 다른 예측 영역 SID를 가리킨다. 각 Client에서 같은 서버 객체와 자신이 가리키는 다음 객체의 +33 수준 및 +14/+18 float32 좌표 비트를 그대로 보존했다.

이 14행의 서버 객체와 양쪽 링크 대상, 총 42개 좌표를 현재 `cpppj/src/o/SquidHash.cpp`의 실제 `SquidHash::BucketIndex`에 넣었다. 각 행에서 세 좌표는 모두 같은 버킷으로 계산됐다. JS의 같은 함수도 C++의 모든 결과와 일치한다. 즉 이번 관측의 다른 링크들은 각자 같은 공간 버킷 안의 예측 SID를 가리킨다. 이것만으로 링크 체인 전체, 삽입 순서, 예측 지형 생성 또는 원본 C++ 전체 장면이 같은지는 판정할 수 없다. +6 종속 목록 차이도 별도다.

C++ 원천 SHA-256은 `f4fdf8ca397ee567f50ea8f8c36f88c4b6808eba265f4a9b5c4e591ec7b79cf9`이며, 실제 C++ 출력은 [고정 결과](../elecpj/tests/fixtures/three-initial-hash-cpp-e2006.tsv)에 있다. 입력은 E2005의 압축 원자료에서 다시 추출한다. Node26·Node22 교차 검사 각 1/1, C++ Release 빌드·실행, Electron lint·경계·대응표와 `git diff --check`가 통과했다. 게임 창이나 원본 실행 파일은 실행하지 않았다.

```powershell
node elecpj/tools/three-initial-hash-input.mjs > extracted/hash-input.tsv
cmake -S elecpj/tools/three-initial-hash-compare -B extracted/hash-compare -G "Visual Studio 17 2022" -A x64
cmake --build extracted/hash-compare --config Release
& extracted/hash-compare/Release/initial_hash_compare.exe extracted/hash-input.tsv
```
