# E2541 Electron NSInfo 제품 공장 등록

Electron 네트워크 Client 확장에 `hud.createNsInfo`를 등록해 실제 생산 HUD가 같은 Client·공유 메뉴의 NSInfo 소유자를 생성하도록 했다. 기존 공장 수명 경로가 재생성 전 이전 소유자를 정리하고 새 자식을 설치한다.

제품 확장 공장을 실제 생산 HUD에 연결한 생성·재생성·반납과 LAN Client 관련 Node 26.13.0·22.23.3 집중 각 45/45, Electron lint·renderer/host 빌드·대응표·경계 통과. 공장 시험의 전송은 별도 대역이며 실제 메타 장면·메뉴·네트워크의 종단 확인은 EL-9-46에 남는다. 게임 창은 실행하지 않았다. 기준 소스는 E2540 `081e412ee`다.

정기 차수는 Electron 3/3·웹 Node26 4/4·Node22 1/8이다. 웹 Node26과 Electron 전체 회귀를 순차 실행한다.
