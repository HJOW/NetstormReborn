# E2568 LAN 진입 전 메뉴 생성 관측

현재 cpppj 빌드 SHA-256 `1aab88beb6d43bb90f66734fe4fa98ed26df6025b68101bfe6c5812ad043c729`를 격리 사용자 디렉터리에서 실제 창 한 개로 실행해 메인 메뉴→Multiplayer→이름 입력→Fort를 관측했다. 세부 입력·보고·화면과 종료 전후 원본 설정 바이트 확인은 `extracted/e2568-cpp-menu/host`, 관측 스크립트는 `extracted/e2568-menu-observer.py`다. 정상 종료 0이며 원본 설정은 불변이다. 첫 준비는 Python import 경로 누락으로 실제 창을 열기 전에 실패했고 수정해 실행했다.

CPP 메인 메뉴 보고는 count 185·serial 371·NSInfo 루트 serial 200·메인 메뉴 부모 serial 355다. 이름 입력 창은 221/592, Fort는 201/592다. 별도의 E2396 JS 재생에서 초기 메뉴는 167/335·NSInfo serial 182, 이름 입력 창은 221/556, Fort는 201/556이었다. 이전 자료의 CPP 실행 파일과 이번 실행 파일은 다르지만 Fort의 보고 수치는 같다. 이 수치는 서로 다른 실행의 관측이며 정확한 단계 일치까지 입증하지 않는다. JS 진단은 host begin State의 868 대 832에서 실패했다(`extracted/e2568-js-observation.log`, 원래 테스트 위치 기준 진단 복사본 `extracted/e2568-js-observation.test.mjs`).

CPP는 메인 메뉴 부모와 돌 버튼들을 실제 Gump로 생성하지만 웹 메뉴는 별도 UI를 사용한다. 첫 NSInfo 루트 serial 차이 18과 최종 차이 36에 이 경로가 기여할 가능성이 있으나 전체 생성 순서와 빠진 각 노드의 대응은 미확정이다. 임의 serial 보정이나 성공 주입 없이 EL-9-46·51에 남긴다. 실제 입력은 메뉴·이름 작성뿐이며 제품 소스를 변경하지 않았다.

정기 차수는 Electron 3/3, 웹 Node26 2/4, Node22 7/8이다. 다음은 Electron 정기 전체 회귀다.
