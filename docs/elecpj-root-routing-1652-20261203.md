# E1652 — Root 내부 라우팅·원격 참가자 mirror

EL-9a2i의 `Routing.cpp`(`27e5a762cd22f787e7860f5a05d05918da3dbebc`)를 `elecpj/src/root/routing.js`로 옮겼다. 같은 Transport 실제 등록표에17h 길이14/버전1·NULL 가능한 직접 receiver를 설치한다. Relay는 CHAL 진단 뒤 비Root의 현재 일반1번 송신 또는 Root의 현재 receiver를 sender0/NULL로 직접 호출한다. 실제 Send/receiver의 완료와 실패를 기다리며 프레임 검증/시각/기록을 추가하지 않는다. 폐기7f/80은 내부 직접 경로에서도 제외한다.

17h는 종료→음수 sender→signed 존/현재 개수·표→현재 CCh local bit 순서다. 로그 callback 뒤의 현재 표도 다시 읽는다. 원격 mirror 삭제는 활성 여부와 무관한0..39 첫 subscriber의188BYTE 전체를 지우고, 가입은 중복 subscriber 관문 없이1..39 첫 비활성 칸을 E1650 생성자로 초기화한 뒤 wire level을 쓴다. 현재 identity6/core10/position8과 CRT clock은 명시 실제 상위 장치다. 후처리는 제공 CPP처럼 Root 진단 외 추가 방송을 하지 않는다.

집중4/4(1.052초), 공통 바이트/안내 포함11/11(1.007초), lint와 Electron 작업본544/544(727.505초)가 통과했다. 현재 슬롯 변경·실제188BYTE 지정 필드/미작성 tail·로컬/가득 찬 CCh 보존·0번 삭제·개수/물리 경계·직접 호출 await/예외와 Session 대여 반납을 검사했다. 첫 집중에서 존재하지 않는 pins 속성을 읽던 시험은 실제 Session lease 반납/Reset API로 바꿨다. 최종 실패·취소·미실행0이다.

Git 제외 증거는 `elecpj/out/e1652-focused-final.log`, `e1651-1653-focused.log`, `e1651-1654-lint.log`, `e1651-1654-electron-full.log`다. 실제 전체 CCh runtime/OS clock·앱 서버 owner는 후속이다. 문자열/배치 입력 계약 검사를 실제 LAN 전투 완료로 세지 않는다. 웹 소스/번들은 고정이며 같은 고정본 정기 Node26 7,143/7,143(1678.935초), 이후 Node22 순차 검증은 진행 중이다.
