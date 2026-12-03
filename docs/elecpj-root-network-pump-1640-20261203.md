# E1640 — R NetworkPump와 현재 소켓 순회

EL-9a2d의 기존 미추적 초안을 cpppj `NetworkPump.cpp/.h`(`150b6019874e87d4535b5d65d5f2c786fc5eed6f`)와 대조했다. `elecpj/src/root/network-pump.js`는 같은 ConnectionState 일반256/대기32/Challenge51×40과 NetworkState를 빌린다. 실제 Node Select는 await하되 처음 한 번 캡처한 DWORD 시각을 끝까지 유지한다. 상위 Transport/서버 owner/앱 기동은 후속이다.

일반/대기 read+error, 일반 미연결 write, Challenge read와 세64칸 상한/중복 보존·분기별 진단1545/1563/1600을 옮겼다. 타임아웃은 signed DWORD 차이와 getter 뒤의 현재 옵션, 일반 listener/no-timeout 예외를 유지한다. Challenge 참가자는 타임아웃 전에 센다. 현재 최고 핸들은 signed64로 비교하며 안전 정수보다 큰 +1은 BigInt로 보존한다. 보조 집합 getter의 조건부 두 번째 호출도 그대로다.

Select 반환이 오류여도 대기1..31→Challenge 수신/현재 송신→일반 수신/현재 비영 슬롯 flush→현재 보조 poll을 실행한다. callback 뒤 같은 칸의 새 token을 다시 조회하고, 예외 앞의 효과를 되돌리지 않는다. LAN의 첫 빈 참가자 stamp와 엄격한 timeout 초과/비복귀 exit를 보존한다.

첫 집중 검사에서 대기0칸 timeout의 `-index`가 JS -0으로 전달되는 차이를 발견했다. 원문 signed int의 정수0과 같게 `(-index)|0`으로 고쳤다. 최종 집중8/8(2.493초)과 lint가 통과했다. 세 집합/현재 슬롯/Select 오류 후 순서·시간 감김·현재 옵션 변경·64개 이후 진단·signed64/안전정수·보조 재호출·LAN 유휴/타임아웃 전 참가자·부분 실패·미선택 장치를 검사했다. 마지막 검사는 E1639의 실제 UDP 소켓/Select에 연결해 BYTE가 같은 수신/flush로 전달되는지 확인했다. 가짜 게임/참가자나 전투 승리를 만들지 않았다.

Electron 전체472/472(703.221초)·정기 웹 Node26 7,143/7,143(1709.215초)→Node22 7,143/7,143(1427.825초)이 순차 통과했다. 실패·취소·미실행0이다. 대응표는 현재 부모를 port로 판정한다(210행/todo132·partial3·port47·skip12·adapt15·제외1). 실제 Transport/서버 owner는 후속이다. 증거는 Git 제외 `elecpj/out/e1640-focused.log`, `e1640-lint.log`, `e1640-electron-full.log`, `e1640-web-node26-full.log`, `e1640-web-node22-full.log`다. 웹 소스/번들은 변경하지 않았다.

정기 Node22를 기다리는 동안 독립 단위 E1641~E1643의 집중/전체와 마감 커밋을 먼저 완료했다. E1640 검사의 웹 소스/번들은 전 기간 고정했으며 E1641~E1644의 새 Root 전용 모듈/시험을 웹7,143건에 섞어 세지 않았다. 단위별 Electron472/475/484/490은 각각 해당 시작 시점의 작업본 전체이며 수치를 합산하지 않는다.
