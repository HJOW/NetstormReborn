# CPP1541 로그인·observer 검사 계약 대조(E2878)

WB/EL-CP1546-2 중 CPP1541을 완료했다. 제품 소스/패킷·저장 형식·번들은 바꾸지 않았다. CPP의 [판정](testing/cpp-packet-contracts-1541-20261221.md)과 실제 `MissionLoginTests.cpp`의 고정 기대를 웹 검사에 대조했다.

- 로그인 검사의 기존 `try/catch` 결과에 대한 `typeof boolean`은 성공/실패를 구별하지 못했다. 실제 simulconnect pending−1 수신을 끝까지 실행해 첫 Disconnect1·flags0x4b·Begin1·Fort1·Known1·World 요청1회를 검증한다. 새 참여 입력에서 missionWorld만 끈 별도 장면은 선택된 전투섬 장치 누락의 정확한 오류와 flags0x0b·Fort1·Begin0·World 없음까지 확인한다. 기존 Ready 원문 `016e080002010000`과 boss 진단/대상 송신 단언은 유지했다.
- 클라이언트의 기존8종 등록·가변/고정 관찰기 구별은 이미 올바르다. 새 검사는 같은 등록의 `notifyObserver`를 사용해 가변2a/2b/67/81의 독립 선언 길이22/62/9/44, 수신방향 무변경, 선언 WORD 외부를 포함한64BYTE 전체 보존을 대조한다. 고정29/28/84/6e는 빈 입력과64BYTE 모두 양방향 무변경이다.
- 서버72h도 mutable 등록을 유지한다. 같은 등록에 하위WORD4 입력을 전달해 길이14·전체64BYTE 보존·수신 무변경을 확인한다. DWORD sentinel의 진단 장치 누락은 길이 쓰기 전 거부하고 전체 물리가 그대로 남는지도 추가 확인한다. 기존 이름 정제·중앙섬 장치 누락·자기 metadata 무동작·재조회/부분효과 단언을 유지했다.

웹 관련3파일은 Node26/Node22 각각32/32, Electron의 실제 Native Login/방송 관련2파일은 각각12/12 통과했다. 원본48+157+187행은 기존 검사에 그대로 포함하며 세 fixture가 Git HEAD의 바이트와 동일함을 확인했다. [집계·해시](webpj-packet-contract-2878-20261221.json), 원시 로그 `extracted/packet-contract-2878-*`에 기록한다.

CPP1530~1540·1542~1544와1501·1515의 나머지 감사는 미완료다. Electron 과거 LAN CRT15실패와 실제 배포 두 끝 검증도 이 단위로 완료 처리하지 않는다. 다음은 새 배포 실행폴더의 실제 정상 시작·활동·현재/체크포인트/디스크/재읽기다.

양쪽 lint와 웹 bundle-fresh·분리·대응표 관련12/12도 통과했다. 새 검사1건으로 다음 웹 전체 예상은7,506건이며 직전 E2877의7,505건과 구별한다. 차수는 Electron5/3·Node26 1/4·Node22 4/8이다. Electron의 실패 회차는 초기화로 세지 않는다.
