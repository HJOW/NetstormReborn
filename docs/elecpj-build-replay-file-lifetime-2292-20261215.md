# E2292 — 건설 기록 파일을 부착 완료까지 유지

`d2a3c2c2c3a`의 파일 수명 차이를 수정했다. 근거는 C++ `ClientBuildReplay.cpp:66~71`이다. `_wfopen_s` 뒤 `shared_ptr<FILE>`가 판독·현재 Player 조회·실제 `Host.Attach` 복귀까지 유지되고 정상·예외 모두에서 닫힌다.

Electron의 `BuildReplayFile.openLatest()`는 고정 사용자 기록을 실제로 열어 판독한 뒤 descriptor를 메인에 보관한다. 렌더러에는 바이트와 불투명 UUID만 주며, 재생 입력의 `finally`가 동기 `startClientBuildReplay` 부착 복귀 뒤 `release()`한다. 중복 열기·다른/지난 번호의 반납을 거부하고, 읽기 실패·문서 교체·앱 종료에도 반납한다. 기존 단순 바이트 조회 `loadLatest()`는 복귀 전에 닫는 API로 유지한다. 실제 preload는 대여 API를 제공하므로 제품 Ctrl+F7은 새 수명을 사용한다.

임의 경로·Node descriptor·임의 IPC 채널은 노출하지 않는다. 기존 최상위 문서 승인을 세 연산 모두에 적용한다. 파일 바이트는 여전히 메인에서 먼저 복사하므로 C++ 스트림 판독과 다른 외부 동시 수정/판독 실패 시점까지 같다고 주장하지 않는다. 이번 완료 판정은 열린 파일의 부착까지 수명과 예외 반납이다.

## 검증

- Node26 v26.13.0·Node22 v22.23.5: 파일·제품 재생·기존 C++ 판독 fixture 관련 각각 **18/18**, 실패·취소·skip·todo0.
- 실제 OS `fstat`으로 `open → attach → close` 순서와 부착 중 파일 유효성을 확인했다. 닫힌 뒤 `EBADF`, 현재 Player 조회 예외 후 `EBADF`, 읽기 실패·다른 대여 거부·중복 열기·문서 정리·반복 정리를 확인했다. 실제 sandbox preload → 같은 메인 파일 장치 → 실제 Kernel/ProcessForm → Session 송신 검사도 통과했다.
- Electron lint·운영 빌드 성공, 대응표228행 원천 일치·공유 경계56파일/직접 throw28곳 통과.
- 실제 Electron 1-1 창에서 기존 `smoke-build-replay.mjs` 실행: 검사 종료0, Ctrl+F7 후 대상9의 건설 요청25바이트 한 건(TYPE128·10.5,10.5), playing0, 오류0. 자료는 `extracted/e2292-build-replay-lease/report.json`·`scene.png`, 실행 로그는 `extracted/e2292-build-replay-smoke.log`다. 격리 `NETSTORM_USER_DATA`를 사용했다. 포획·희생·공격·승리는 수행하지 않았다.
- 웹 소스·번들 변경 없음. 웹 번들 최신성·배포 분리 **3/3** 통과.

실제 건물 완성 `c3b`와 같은 기록의 C++ 요청·라벨·완성·Session 대조 `c3c`는 남는다. 수입 수집 `c2a/c2b`의 C++ 이동 미연결도 별도 미완료다. 다음 정기 Electron 전체 회귀를 먼저 수행한다.
