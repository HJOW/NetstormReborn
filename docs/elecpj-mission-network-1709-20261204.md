# E1709 — MissionNetwork 참조 묶음·인계 검사 (완료)

EL-9b7a를 참조 묶음/상속 검사(b7a1)와 실제 복합 조정자 결합(b7a2)으로 나눴다. 이 단위는 b7a1이다. `MissionNetwork.h` 기준 `a76499e35e6792f6039adda9a29d6328ac46cba9`의 TCP·UDP·전체 callback lifetime·기존 composite·Editor 다섯 참조를 `src/network/mission-network.js`에 옮겼다. 생성/복제는 같은 참조만 보관하고 OS 접속·새 표·성공 flag·자원 반납을 실행하지 않는다. 생략한 필드는 CPP brace 초기화처럼NULL이다.

`bindInheritedMissionNetwork`는 `CompositeMissionTransport.cpp` 기준 `eabbe0df2bb47241c91d092d7d35583eb417aba6` 생성자의 인계 분기다. TCP/UDP/lifetime 중 하나가 있으면 셋 모두와 LAN 역할·같은 Registry/등록표를 요구하고, TCP→UDP→Editor 순서로 새 World hooks만 연결한다. 실제 Node/token/주소/depth/지연 큐는 재생성하지 않는다. `sharesMissionNetwork`는 같은 파일의 SharesNetwork 조건을 옮겨 현재 coordinator/네 owner 참조와 두 표를 비교한다. 일반 객체의 생략 필드도NULL로 해석한다.

## 검증

실제 Node MessageChannel·보호 main 세션·TCP listener/accepted/client9·UDP12로 두 번의 World 인계 뒤 같은 Node/현재 token/포트/주소·공유 등록표가 유지되고 실제 TCP/UDP 패킷이 새 hooks로 각각 한 번 수신됨을 확인했다. 부분 네트워크·전체 owner 없음·역할/Registry/등록표/실제 TCP·UDP owner 차이는 현재 칸을 바꾸기 전에 거부한다. 집중3/3·TCP/UDP/Editor/대응표 연관43/43(2.9673553초)·lint 통과다. 생략 필드 보완 뒤 집중3/3도 다시 통과했다.

첫 시험의 TCP listener 반납이 반환한 accepted 자식의 닫힘보다 먼저 기다려 정리가 끝나지 않았다. 자식 전체를 먼저 닫은 뒤 listener를 기다리도록 시험 owner 순서를 교정했고 이 시험의 Node 부모/자식만 명령줄로 확인해 중단했다. 중단한 실행은 통과로 세지 않는다. 제품 전송/원문 기대 BYTE를 바꾼 교정이 아니다.

기록은 Git 제외 `elecpj/out/e1709-mission-network-final.log`, `e1709-mission-network-defaults.log`, `e1709-related.log`, `e1709-lint-final.log`다. E1708 웹 Node26이 읽는 source/fixture는 고정했고 Electron 전용 참조 묶음을 독립적으로 준비했다. E1708 Electron816 전체에는 이 단위가 포함되지 않는다. 다음 Electron 전체는 E1711이고 정기 웹 전체는 E1712다.

## 남은 연결

`MissionNetwork.h` 대응표는 partial로 판정한다. 실제 복합 조정자의 역할별 조립·전역 ID 폴링·기존 composite 재사용/RebindWorld와 일반 전투/메타의 자연 호출자는 b7a2·b7b·b5d3에 남는다. 시험의 lifetime/coordinator는 참조 정체성 검사용 데이터 owner이며 실제 MetaConnectionRuntime/Composite 구현으로 세지 않는다. 웹 source/번들·원본/CD·다른 채팅 DN 변경은 수정하지 않았다.
