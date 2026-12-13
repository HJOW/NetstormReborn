# E2236 — 생략 TYPE 기술 비트와 첫 요새 로그인 송신

같은 E2233 입력의 Peer907/0/638418323 API1751에서 실제 send가 달랐다. 소켓684·인수535,0·길이535·위치는 같고 wire offset62의 한 BYTE만 C++16/JS17이었다. 이는 Native27h 이미지의 CoreData+6 기술 DWORD다. 기존 관측/기록은 수정하지 않았으며 진단은 요청과 원문 차이만 읽었다.

`webpj/www/assets/type-flags.js`의 빈 TYPE 기술 비트가0으로 초기화돼 techBit 생략 타입을 기술0으로 취급했다. C++ 고정 기준선225553df와 현재 `RiftTypeRecord`는 초기-1이다. [원본 선관측](exe/cpp-type-tech-bit-20261024.md)의0049ebb0/TYPE+1ec 초기 store와 기존 Native fixture가 이를 확인한다. 공유 로더의 기본값을-1로 복원했다. 송신 결과나 기록 BYTE를 덮어쓰지 않는다.

기존 원본 `type-tech-bit-x86.tsv`의27AST·초기188DWORD/최종DWORD, `type-tech-bit-assets-x86.tsv`의 실제 자산/내장/빈칸188필드를 제품 로더와 대조하는 두 검사를 추가했다. 첫 검사 reader는 AST의 비트 숫자를 hex문자열로 오해해 실패했고 unsigned 숫자→float32로 고친 뒤 통과했다. 모든 실제 자산 필드가 원본과 일치한다. C++/원본/fixture는 변경하지 않았다.

실제 세 앱 재생을 첫 Host Ready1716 이후 Peer922 완료/다음 Capture923까지 전역2,593작업·총8,394경계로 확장했다. Peer907 첫 Fort 송신을 포함한 완료 프레임의 모든 IO/CRT 위치·시각 비트·두 난수·State가 일치하며 이후 기록은 미소비로 남긴다. 더 긴 탐색의 첫 차이는 Peer923 입력2에서 CRT 난수(JS973510708/C++2903900415, 게임 난수1253060711은 동일)다. 다른 역할 Ready/전체 Session·장기 전역·픽셀의 완료를 뜻하지 않는다.

Node26/22 앱 각1/1(76,006.3176ms / 67,051.7875ms), 웹 관련 각103/103(3,120.2181ms / 2,957.4499ms), Electron 관련 각9/9(4,953.6112ms / 5,524.8129ms)이 통과했다. 양쪽 lint/build·웹 관문10/10(45,765.4527ms)·대응표228행·공유 경계57파일/직접 throw28곳도 통과했다. 웹 추적 번들6,140,038바이트를 같은 커밋에 포함하고 Electron 제외 번들은7,894,344바이트다.

HJOW-Athlon 예외 호스트에서 새 격리 경로 `extracted/e2236-lan-audio-time`로 실제 두 창을 검증했다. 음향 켜짐/열린 Audio, Start/두 Native14·Ready, T 시간5초 대기 동안 Host1→6초/Peer0→5초와 각 원점9652/7505 유지, 두 저장976바이트·정상 종료0·포트 반납을 확인했다.9관측·오류/consoleErrors/외부 접속0이다. 공격·포획·희생·승리·편집 배치를 하지 않았다. 주기는 Electron1/3·웹 Node26 3/4·Node22 1/8이다.
