# E1892 — 실제 LAN 전투 복구 캡처와 준비 seed

2026-12-11, HJOW-Athlon. 선행 `c5573c20e`(E1891). EL-9e3c1f2이며 f3 LAN MOD 실행 뷰·g~i 및 실제 두 창 복구는 남았다. 원본/CD·기존 fixture·사용자 Saved Games는 수정하지 않았다.

## 구현

CPP `UberLan.inc:103~119`와 대조해 실제 일반 World 생성 뒤 같은 recovery lease에 routes·전투 ID·고정 패키지 사본을 묶는다. 공급자는 관리 저장소를 다시 읽지 않으며 활성 MOD는 같은 전투의 Ready/알려진 seed를 요구한다. 빈 MOD는 LanEmpty, 경로 없는 전투는 Ordinary를 유지한다. World의 WeakMap 문맥과 실제 요청이 MOD 전투를 보유하고, 캡처는 약한 전투·오류 통지는 약한 lease를 사용한다.

제품은 host seed를 실제 State7 밀도 초기화/준비 완료 뒤 읽고 외부 State8 접속 전에 고정한다. 게임 RNG에는 쓰지 않는다. 복구 요청은 기존 seed와 recoverySource의 sessionEnd 오류 사본을 합쳐 오류 VM을 제외하며 기존 요청 전투를 재사용한다. 현재 World의 전투 ID·경로·MOD 진단은 실제 readSaved와 다음 복구 요청으로 전달한다. Node reader가 CPP optional seed의 알려진 DWORD0을 거부하던 조건도 null 여부 검사로 바로잡았다.

## 검증

- 집중30/30(47,523.9791ms): 실제 Client State7/8·일반 Ready/두 Client Ready·반납과 실제 IPC FILE 캡처/refresh·복구 사본·LanEmpty/Ordinary 경계.
- 제품 seed 추가1/1(5,554.0754ms): 실제 대기실 예약/일반 World/전송 준비 뒤 RNG 상태가 초기값과 달라지고 MOD seed와 일치한다. guest VM은 실행하지 않는다.
- 연관65/65(28,561.1214ms), 제품 저장/삭제 거래12/12(17,361.0306ms).
- Electron lint/build·226행 대응표·공유 경계56파일/직접 throw28곳·14파일 통과. renderer7,509,282바이트. 웹 소스/번들 변경 없음.
- Electron 정기 전체3,147/3,147·551,079.661ms·실패/취소/skip/todo0. 다음 차례 E1895. 정기 전체와 제품 변경/빌드/실제 창은 순차 진행했다. 다음 웹 정기는 Node26 E1894·Node22 E1899다.

첫 집중은 새 지역 변수 `context`가 기존 인자를 가려 초기화 전 참조로 실패했다. `battleContext`로 교정한 뒤30개 모두 통과했다. 첫 연관65개 중2개는 새 제품 LAN 저장이 Ordinary 대신 LanEmpty가 된 기대값 차이였고, 실제 광고 경로 캡슐을 확인하도록 수정했다. 첫 정기 전체에서도 같은 제품 저장 검사의 오래된 Ordinary/빈 캡슐 기대가 남아1건 실패해 자기 실행을 중단했다(보고1,060개·통과1,059·실패1, 미완료). 관련 제품 저장/삭제 검사도 LanEmpty의 실제 전투 ID/경로/seed0/빈 MOD를 확인하도록 갱신하고12개 통과 후 전체를 다시 시작했다. 독립 Ordinary 거래 검사는 그대로 유지한다. 실패 첫 실행을 정기 통과로 세지 않는다.

이 단위는 고정 캡처와 오류 관찰자의 연결이다. 실제 Worker 오류를 이 전투에 전달하고 Guide 없는 LAN에서 고정 패키지를 실행하는 소비자는 f3다. 실제 두 창의 완전한 복구/입력/전투 검증으로 합산하지 않는다.
