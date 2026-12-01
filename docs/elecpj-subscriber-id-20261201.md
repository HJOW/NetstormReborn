# Electron Subscriber ID 생성 — WB04-E1532

EL-8b2a의 원본 `RawSubscriberIdGenerate.cpp`를 `src/editor/raw-subscriber-id-generate.js`로 옮겼다. 대조 커밋은 `a9af29da799a51ce936892efba004b978b2c71ee`다. 실제 등록 설정/Subscriber 스트림과 편집 Session 연결은 다음 장치 단위에 남는다.

생성기는 별도 난수 상태를 만들지 않고 호출자가 제공한 실제 `CrtRandom`을 빌린다. 최초 초기화 플래그가0이면 time32→clock→XOR 시드→현재 플래그+1을 수행한다. 시간/시드 callback이 같은 플래그를 바꿔도 이미 선택한 시드 경로를 끝내고 현재 값을 감겨 증가시킨다. 매 호출100회 버린 뒤, 최대16번의 후보마다 높은 비트부터32회 signed rand의 `%100<50` 결과를 넣는다. 마지막27비트 마스크 뒤64보다 큰 후보를 반환한다. 실패는 원문 level9 로그 뒤 `0xffffffff`이며 앞선 CRT/플래그 효과를 되돌리지 않는다.

검사 기대값은 기존 `subscriber-id-generate-x86.tsv` **1,024행**의 출력 열에서만 읽었다. 실제 공유 CRT, 한두 번 연속 호출, signed 나머지 경계, 시각·시드·rand 장치 재진입/중단, 재시도 소진의 반환·현재 플래그·CRT·전체 trace가 전부 일치했다. 시각 장치가 선택되지 않는 분기와 seed 뒤 현재 플래그 감김,612회 소비 뒤 로그 누락의 부분 효과도 통과했다.

- Electron 전체99/99, 실패/취소/미실행0,23.723초. `elecpj/out/e1532-electron-tests.log`.
- Node22.23.5 집중2/2, 실패0,1.167초. `elecpj/out/e1532-node22-focused.log`.
- Electron lint 통과. 공유 웹 소스·운영 번들·제품 import 그래프는 변경하지 않았다. 실제 게임 실행은 이 순수 부모 단위의 검증 대상이 아니다.

정기 전체 주기는 E1532 완료 뒤 v26=2/4(다음E1534),v22=4/8(다음E1536)이다. 최신 웹 전체는 E1530 Node26과 E1528 Node22 각7,092/7,092다.
