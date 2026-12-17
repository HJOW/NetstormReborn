# E2644 메타 참가자 21h 제거 본문

참가자 범위와 활성 진단, 진입 CS의 전투 좌석·버전, Chat 제거, Rig 이탈, 이미지 배열 반납과 460바이트 초기화 순서를 이식했다. 패킷 인원 수는 각 제거 뒤 현재 값을 다시 읽으며 마지막 NSInfo 갱신은 빈 목록에도 실행한다. 송신 관찰은 진단 복귀 뒤 현재 인원으로 길이를 쓴다.

독립 cpppj 제품 라이브러리의 정상·전투·비활성·범위·짧은 패킷·이탈 방향 여섯 제거 사례와 수신·송신·진단 중 개수 변경 세 관찰 사례에서 전체 기록·패킷 및 호출 순서를 대조했다. 관측 원문 `elecpj/tests/fixtures/meta-participant-remove-cpp-20261217.tsv` SHA-256은 `00e46d5e93aac73ce8ba582c4f83edefc9fedc16c1bfaea4af733eff547c8bd3`, 재현 소스는 `elecpj/tools/meta-participant-remove-probe/`다.

Node 26.13.0·22.23.5 관련 각 7/7, Electron lint·빌드·대응표·경계 통과. 실제 Chat 기록 제거, Client/Rig 및 21h 수신표 연결은 EL-9-22에 남는다.
