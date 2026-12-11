# 신전 삭제 전처리의 현재 Player — E1953

CPP `RawVortexPreDestroy`의 Native 생성자에 맞춰 고정 9기록 외에 현재 Player getter를 받을 수 있게 했다. 결합 시 조회하지 않고 신전 네 DWORD의 실제 읽기·쓰기 위치마다 현재 기록을 선택하며, 기존 typed 고정 기록 경로를 유지한다.

원본 10.78 삭제 전처리 관측 102입력과 신전 owner 관련 검사를 포함한 Node26 집중·연관 30/30, Node22 관련 7/7이 통과했다. Damageable 효과가 Player 기록을 교체한 뒤 새 기록의 두 신전 참조와 복사본만 정리하는 별도 장면도 확인했다. 게임이나 창은 실행하지 않았다.

웹 대응표에 현재 Player getter를 ②로 기록했다. 장기 삭제 전처리 본체의 실제 섬·영역·Damageable·생산 결선 및 신전 상승은 후속이다.

Electron 연관 2/2, 양쪽 lint/build, 웹 대응표 오류 0·Electron 대응표·공유 경계 통과. 웹 번들 6,115,292바이트, Electron 번들 7,573,478바이트다.
