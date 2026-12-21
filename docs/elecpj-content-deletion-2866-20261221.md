# Native 내용물 삭제의 선지급 억제 전파(E2866)

CPP1522의 삭제 연결부를 공유 Native 경로에 반영했다. EL-CP1522-1 제품/통합 검사는 완료했고 EL-10-05의 실제 두 창 Drop/Pickup 반복은 미완료다. HJOW-Athlon, 2026-12-21. [CPP 계약](testing/cpp-lan-carrier-1522-20261221.md)과 현재 C++ `ContentDeletionReplication.h`를 대조했으며 디컴파일·CPP 수정은 없다.

두 독립 실제 Netstorm Client의 준비된 State7 물리에 GeneralBattle 전체 CampaignGameWorld/Session을 생성하고, 실제 벌프/Content 공장·원문2dh writer·Session 수신·가상 삭제·원문2eh writer·원격 Session 수신을 연결했다. 시작 SP1600은 각 실제 ScrambledSpStore 입력이다. 지급된 서버 Content +22가1, 원격이0인 상태에서 삭제하면 수정 전 서버1600/원격1800이었다. 수정 뒤 같은 경로는1600/1600이다. 전송 경계는 실제 writer가 만든 선언 길이의 패킷을 복사하는 메모리 장치이며 OS TCP·창 실행이라고 주장하지 않는다.

새 `content-deletion-replication.js`는 실제 PATCH Content VT만 골라 +22 비영을 flags40000000으로 추가하고, 수신의 실제 가상 삭제 직전에 표식이 있으면 +22를1로 복원한다. 장기 Storage의 기본 Form 삭제와 World 삭제 두 부모에 송신을 연결했다. Session 수신과 World 송신은 기존 Native 선택 때만 실행한다. 원본 writer/receiver/ContentFormLifetime·기존 PE/CPP fixture는 수정하지 않았다. 독립 typed 웹 경로는 기존 동작을 유지한다. 이 의미 확장은11.01 계약이며 구10.78과의 호환성을 새로 보장하지 않는다.

새 통합16검사는 두 송신 경로 × 지급 억제0/1 × 부모 생존/죽음 × 소유자1/2다. 정상 살아 있는 부모의 미지급 Content만 양쪽1800으로 증가하고, 나머지는1600을 유지한다. 다른 소유자 SP1600, 원문8BYTE 헤더/SID·기존 flags0020/최근 표식5와 표식 소비, 실제 반납 상태/카운터·살아 있는 부모의 종속 목록 제거·dead 부모의 head 보존, 실제 SoundPlayer로 전달된 정상 지급 소리 요청을 확인한다. 소리는 기본 비활성 장치에서 호출만 관측했으며 청취 시험은 아니다. 네 공유 검사는 BYTE0/1/255·flags 최상위, 현재 복원/표식 부재, 다른 Form VT 비적용과 CD판의 슬롯 미접근을 다룬다.

초기 Fort 장면은 고정 자원194162 규칙 때문에 지급 차이를 볼 수 없었고, 서로 다른 자동 SID가 이미 사용된 경우도 있었다. 이를 결함/성공 근거로 사용하지 않고 두 Pool의 공통 빈 SID를 실제 공장에 요청하는 준비된 일반 전투로 바꿨다. 최소 Native 준비 장면의 건설 owner·Runtime pin·선택 장치 누락은 실제 앱 공통 서비스와 전체 GameWorld를 사용해 해결했다. 최초 새 통합 검사의 OS 소리 장치 누락, 원격 서버 SID 반납 때 freeCount가 증가한다고 잘못 기대한 단언, 벌프의 기존 Process 종속 머리를0이라고 기대한 단언도 수정했다. 원문 `SidPool.releasePatch`는 원격 서버 SID를 FREE로 표시하고 카운터를 증가시키지 않는다. 기존 Process 목록을 남긴 채 Content만 제거하는 것을 검사한다. 초기 실패/조사 로그는 모두 보존한다.

Electron 관련147/147·최종 host/map5/5, Node22 새 통합16/16, 웹 Node26/22 각각65/65, 공유 관문15/15와 양쪽 lint/build·대응표·경계가 통과했다. 웹 추적 번들은6,173,963바이트다. 대응표 기존 base/상태는 넓혀 표시하지 않고 실제 소비한1522와 새 모듈을 note/모듈 목록에 추가했다. 전체 정기 회귀를 새로 실행한 단위는 아니다. 다음 차수는 Electron2/3·Node26 3/4·Node22 6/8이다.

결과·해시·원시 로그 목록은 [JSON](elecpj-content-deletion-2866-20261221.json)에 있다. 실제 창 두 참가자의 정상 채집→Drop→Pickup→Drop·같은 바닥 결정/내용물·SP와 정상 종료는 EL-10-04/05에서 계속 검증한다. 사제 포획·희생·공격·승리·편집기 배치는 이번에 실행하지 않았다.
