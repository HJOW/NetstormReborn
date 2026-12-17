# E2633 메타 참가자 표시

기준 `a6c8476cb`의 cpppj `UpdateMetaParticipant`를 이식해 같은 Client의 참가자 CS·Pool·카메라·다중 줄 Gump에 연결했다. 현재 PlayerKnown·활성 기록·SID·객체 상태 관문 뒤 객체 투영과 이름표의 문맥·안내·크기·위치·가시성을 원문 순서대로 갱신한다. 현재 Client 반납이나 표면 교체 뒤 이전 Pool을 사용하지 않는다.

독립 cpppj 제품 라이브러리의 16개 입력에서 조기 반환, 전투 밖과 여덟 좌석, BETA·DEMO, 마스크·클리핑, 배치 해제와 진단의 호출 순서·좌표 비트·참가자 460바이트·객체 50바이트·이름표 문맥이 일치했다. 관측 원문 `elecpj/tests/fixtures/meta-participant-display-cpp-20261217.tsv`의 SHA-256은 `a94e6d45d542b5a2e42fcd982c235c97f9f2dc876c7c500e97d300bc149bdab2`이며 재현 소스는 `elecpj/tools/meta-participant-display-probe/`다. 일반 Fort 제품 Client에서 실제 생성 참가자·이름표·Pool 갱신과 반납 뒤 거부도 확인했다.

Node 26.13.0·22.23.5 관련 각 7/7 및 Electron lint·빌드·대응표·경계가 통과했다. 제품 수명에서 직접 호출한 집중 검사이며 실제 메타 World와 참가자 수신기의 종단 연결은 EL-9-17·20·22에 남는다.
