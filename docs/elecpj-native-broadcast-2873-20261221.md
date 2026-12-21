# Native 로그인·활동 방송의 현재 연결 장치(E2873)

CPP1528의 Ready/Begin·64h 방송을 이미 있는 Native 장기 장치로 연결했다. EL-CP1528-2의 호출자/부품 검사만 완료했다. 자기 실제 두 끝의 정상 시작·상호 활동·현재/체크포인트/디스크/재읽기와 부분 적재 상실은 EL-CP1528-1·1526-1에 남는다. HJOW-Athlon, 2026-12-21. [CPP 계약](testing/cpp-native-begin-1528-20261221.md).

공유 Login Front의 Ready와 타이머 Begin이 별도 typed 송신 표를 사용했다. 공개 Session의 서버 heartbeat64h도 같았다. 실제 Native Client/전체 GameWorld·Session과 원래 방송 장치를 연결한 새 검사에서 두 경로 모두 장기 Native 호출이0이었다. 수정 전 최종 재현은 `extracted/native-broadcast-2873-before-r3.log`다.

Login의 공통 방송 함수는 Native 때 `storage.broadcastAssetPacket(Uint8Array.from(packet))`을 사용한다. 매 호출의 mutable 사본이므로 장치가 바꾼 BYTE가 원래 const 입력으로 돌아가지 않는다. 현재 Player/Registry/Source 조회·활성/연결/로컬 제외·송신은 기존 장기 Client 장치가 수행한다. 독립 typed는 기존 `tables.broadcast.send`를 사용한다. 공개 Session heartbeat의 서버 방송도 같은 Native 장치로 보낸다. 클라이언트의 대상9 송신은 그대로다. 원문 Ready/Begin/활동 패킷과 순수 writer/receiver/timer·기존 fixture는 수정하지 않았다.

새5검사는 실제 Ready mask4·Begin80000000, 공개 Session heartbeat의 정확 바이트, 호출별 mutable 사본/장치 변경의 입력 보존, Begin 장치 실패의 end0/Begin1 전 접두, 반납된 callback의 송신 전 거절을 확인한다. heartbeat 장면은 실제 공개 Session 준비 API와 같은 장기 Client의 Native 기본/건설/운반 고정 F를 설치했다. 실제 Native 방송을 그대로 실행하고 호출만 관측했다. 이 장면에는 활성 원격 socket이 없으므로 원격 패킷 배달을 확인했다고 주장하지 않는다. 현재 Source/연결의 기존 계약 검사와 함께 검증했다.

첫 heartbeat 장면은 Native 운반 고정 F를 설치하지 않아 보호 검사에 막혔다. 실제 Client 기본/건설/운반 F와 binder를 설치했다. 다음은 내부 단독 전송 장면에 기본 simulconnect의 listen 경로를 선택해 실패했다. 명시 단독 입력(false)으로 선택해 공개 준비가 정상 완료된 뒤 실제 heartbeat를 보냈다. 보호 검사를 없애거나 더미 binder/성공값을 넣지 않았다. 최초 두 준비 실패도 보존했다.

관련 Electron Node26/22 각각64/64, 웹 로그인·타이머 Node26/22 각각51/51, 공유 관문15/15·양쪽 lint/build·host/map5/5·경계 자체2/2와 현재 목록을 확인했다. 추적 웹 번들은6,174,265바이트다. 생성 경계 목록은 실제 바뀐 소스 해시/throw 행 위치만 재생성하고 모듈/throw 식이 같은지 대조했다. [JSON](elecpj-native-broadcast-2873-20261221.json)에 집계/해시·원시 로그 목록을 기록한다.

실제 창·새 배포는 이번에 실행하지 않았다. 이전 E2870 실행폴더는 이 변경을 포함하지 않는다. 두 실제 앱의 정상 타이머 완료·상호64h·저장/재읽기와 부분 적재 중 호스트 상실의 비영 통계 보존이 필요하다. 메타의 서로 다른 두 PC 시작 관측도 기존 잔여다. 사제 포획/희생·특정 적 공격·승리·편집기 배치는 실행하지 않았다.

비회귀1단위로 Electron3/3·Node26 3/4·Node22 2/8이다. 다음은 Electron 정기 전체이며 그 뒤 새 실행폴더와 자기 두 끝 검증을 진행한다.
