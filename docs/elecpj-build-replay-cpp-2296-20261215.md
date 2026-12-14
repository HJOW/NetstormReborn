# E2296 — 같은 건설 기록의 실제 C++ 실행과 경로 대조

E2294의 `.rec` 원문을 새 격리 사용자 폴더에 복사하고 실제 C++ 관측 실행본에서 재생했다. C++ 제품 소스나 실행본은 바꾸지 않았다. `command ToggleDebug,0,5612676`은 원래 입력 큐의 개발자 보조 키 관문만 켜며, Ctrl+F7이 실제 파일·ProcessForm·건설 전송을 수행한다. 포획·희생·공격·승리는 재현하지 않았다.

- 기록 SHA-256: `6180509603d3a3a8aa24c27eb6ca1bd923ad6421dfbfe1fb3a88b71fef1e91e8`.
- C++ EXE: 기존 E2285 관측 실행본 `7ee00a58ca636649e9450959da24d90bd380ddc5d1b1d5b8d51a2445d5bd584f`.
- C++ 실제 종료0: `extracted/e2296-cpp-build-replay/result.json`·단계표·세 시점 전체 Session·BMP·원래 패킷 기록.
- Electron 재수집도 실제 종료0·오류/외부 HTTP0: `extracted/e2296-elec-build-replay/`. 미완성/완성뿐 아니라 완성 후120프레임의 `settled.session.tsv`도 보존했다.
- 비교 원문: `extracted/e2296-build-replay-comparison.json`. 실제 관측의 필요한 원문 필드·해시는 `elecpj/tests/fixtures/build-replay-cpp-e2296.json`에 별도로 보존했다.

## 일치한 범위

| 항목 | 결과 |
| --- | --- |
| 요청 | C++ 송신201/수신202프레임, 송신 대상9. C++ 송신·수신·Electron 요청의 **25바이트 전체 일치** |
| 최종 제단 | VT·TYPE165·좌표89,123·HP1500·extra132를 포함한 **슬롯50바이트 전체 일치** |
| 건설 | 양쪽 실제 미완성 HP0/extra133에서 완성1500/extra132로 전환 |
| 라벨·등록 | C++ SID15187·Electron SID15186의 각 실제 선택과 네 Player 제단 SID 칸이 자기 건물을 가리킴 |
| SP | owner1 비트 `1161527296`(3000.0)으로 양쪽 재생 전후 동일. UI 단가500과 달리 재생 차감0인 현상도 C++와 같음 |

요청 원문:

```text
013e1900a50000b2420000f642030000000000000000000000
```

완성 직후 Electron 제단의 +6에는 TYPE17 건설 시각 효과의 자식 Form94가 남아 있었다. 실제 `process 36 94 15186`과 해당 Form을 확인했고, 후속120프레임에서 반납된 뒤 전체50바이트가 C++와 같았다. 자식 포인터를 마스킹하지 않았다.

## 전체 Session은 아직 같은 조건 대조가 아니다

전체 행 비교는 무시0으로 **재생 전573행·최종610행 차이**다. 이 결과를 전체 Session 일치로 세지 않는다.

- C++ 재생 전: 프레임180·게임시각10.85. Electron: 프레임67·게임시각1.675. C++는 직접 미션 CLI·110프레임 브리핑 클릭, Electron은 클릭 시작·메뉴·사제 미리보기 탐색을 거쳤다.
- C++의 재생 전 SID15186은 이미 적 다리였다. Electron에서는 그 SID에 제단을 할당했다. 서로 다른 초기 배치/AI 경과와 현재 free 머리를 맞추지 않은 자료다.
- owner0 SP의 C++ 비트3440674와 웹0은 재생 전부터 다르고 이후에도 그대로다. owner1 비용 경로의 차이로 합치지 않는다.
- 최종 전체 차이는 frame/random/process/regular/pool/slot/object/player/sp/graph/totalmade이며 원문 차이 배열을 모두 보존했다.

따라서 이번 단위는 `c3c1` **실제 같은 기록 수집과 요청·건설·선택·해당 물리/SP 대조**까지 완료한다. `c3c2`는 시작 입력을 정렬한 전체 Session 대조 또는 위 차이의 원인별 판정을 더 해야 하므로 c3c 상위는 아직 열어 둔다. 재생 경로의 여섯 조건이 참인 `pathEquivalent`와 전체 장면의 `wholeSession.equivalent=false`를 도구가 구별한다.

## 검증

- Node26·Node22 관련 각각 **21/21**, 실패·취소·skip·todo0.
- 실제 C++ 기록·Electron 기록 해시 및 실제 종료 확인, 비교기 여섯 조건 모두 참.
- Python 구문 검사, Electron lint·대응표228행 원천 일치·공유 경계56파일/직접 throw28곳 통과.
- 제품·웹 소스·번들·기존 fixture 변경 없음.
