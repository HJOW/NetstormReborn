# 실제 Editor packet source의 약한 수명 — WB04-E1578

CPP `ClientPacketSources.cpp/.h`(50a5a1845edc01699ee215001405e8404d43f92a)의 실제 Editor 공개/주소 선택·App 종료·`WeakNativeBattleSource`를 Electron에 이식했다. `clientPacketSources(registry)`는 같은 실제 Client 연결표마다 하나의 장부를 제공하며 WWW 코드는 변경하지 않는다. Native Fort 준비 부모가 외부 publish 훅 대신 이 실제 장부에 직접 공개한 뒤 Client 기본값을 설치하고 포트를 연다.

장부와 대기 값은 실제 device/network를 WeakRef로만 기억한다. 숫자 sender/phase나 현재 수신 함수 대신 같은 node 객체를 실제로 소유한 경로를 선택한다. 닫힌 node도 원문처럼 Source가 살아 있으면 같은 주소로 판정한다. 배송에서 복구한 값만 실제 장치를 보유하고, device가 만료하면 빈 network/NULL device를 반환한다. Meta/Composite 공개와 전체 LAN coordinator/폴링은 후속이다. 없는 장치를 Editor로 가장하지 않는다.

App 최종 `shutdown`은 진입 당시 실제 Source를 동기 보유한 뒤 Node 정리→해당 listener 정리→경로 제거를 실행한다. Node/Source 정리가 실패하면 이미 수행한 효과와 남은 경로를 보존한다. 종료 도중 새로 공개한 Source는 진입 snapshot에 섞지 않으며 최종 장부 제거는 원문처럼 전체에 적용한다. 일반 State cleanup에는 App 최종 종료를 섞지 않는다.

새6건은 같은 장부/실제 주소/열기 부작용 없음, 대기 값 정체성·값 그릇 분리, 두 실제 Source의 종료 순서, 중간 실패/새 공개, 중복 경로와 재시도, 별도 Node `--expose-gc`의 실제 만료를 검사한다. Native 준비/TEST01 checkpoint와 기존 Editor 전송14건도 함께 실행했다. 첫 종료 시험은 listener까지 닫는 Source 전체 정리를 Node 정리로 호출한 잘못된 기대를 연결표의 실제 `closeAll`로 수정했다. 제품 구현은 바꾸지 않았다. 게임 창은 실행하지 않았다.

Node26 관련25/25(14.951초, `elecpj/out/e1578-focused.log`)·Node22 같은25/25(31.377초, `e1578-node22-focused.log`)와 Electron lint를 통과했다. Electron 전체265/265(120.848초, `e1578-electron-tests.log`)·최종 lint/빌드·대응표210행과 경계57파일도 통과했다. 실패/취소/미실행0이며 Electron 번들은5,927,755BYTE로 유지된다. 공유 소스/번들은E1576으로 고정되어 있다. 정기 웹 Node26 전체7,118/7,118(832.848초)을 완료했고 이어 Node22 전체가 순차 실행 중이다.
