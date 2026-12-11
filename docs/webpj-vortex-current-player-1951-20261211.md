# 신전 소유자의 현재 Player 조회 — E1951

CPP `RawVortexOwner`의 Native 생성자에 맞춰 고정 9기록 외에 현재 기록 getter를 받을 수 있게 했다. getter를 생성 시 호출하지 않고 신전 DWORD의 각 읽기·쓰기 위치에서 다시 선택한다. 고정 기록의 기존 typed 경로와 공개 `records` 결과는 유지한다.

원본 10.78 신전 소유자 관측 864입력과 기존 Session 검사를 포함한 Node26 집중·연관 37/37, Node22 신전/Session 15/15가 통과했다. 별도 검사에서 섬 효과가 Player 기록을 교체하면 앞선 이전 소유자 삭제는 기존 기록에, 후속 새 소유자 등록은 새 기록에 쓰는 것을 확인했다. 잘못된 현재 기록은 조회 시 거부한다. 게임이나 창은 실행하지 않았다.

웹 대응표는 현재 Player getter를 ②로 반영했다. 별도 공통 VT 식별 API·CD 분기와 실제 Native 장기 신전 owner의 섬/영역/생산 결선은 후속이다.

Electron Native Session 연관 2/2, 양쪽 lint/build, 웹 대응표 오류 0·Electron 대응표·공유 경계 통과. 웹 번들 6,114,261바이트, Electron 번들 7,572,447바이트다.
