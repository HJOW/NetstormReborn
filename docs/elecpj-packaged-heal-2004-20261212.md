# 수정 후 x64 배포본의 아군 치유 — E2004

E2003의 Native 주문 권한 수정이 들어간 소스로 Windows x64 ZIP을 다시 생성했다. 크기는 319,330,522바이트, SHA-256은 `60eb25332728ad6beecab442e1602450afe1e903f2b241a9a9b7e65a25c5d698`다. 같은 ZIP을 `extracted/e2004-unpacked-host/`와 `extracted/e2004-unpacked-peer/`에 각각 풀고 두 `Netstorm.exe`를 독립 프로필·사용자 자료로 실행했다.

서버 Session에서 시험용 Heal과 HP12/50의 아군 `sunWalker`를 준비한 뒤 실제 사제 메뉴에서 시전했다. 양쪽에서 같은 유닛 SID15213·`(129, 209)`의 체력이 12→31로 변했고 주문 객체와 SP도 일치했다. 이 시험은 주문·피해 상태를 명시 준비했으므로 자연 획득이나 적 공격·포획·희생·승리를 뜻하지 않는다. 결과와 화면은 `extracted/e2004-packaged-heal-attempt1/`에 있다.

양쪽 JavaScript·콘솔 오류와 외부 HTTP 요청 없이 종료 코드 0, 각 저장 파일 976바이트와 대기실·게임 TCP 세 포트 재바인드를 확인했다. 배포 스크립트의 웹·Electron 빌드와 정기 Electron 전체 3,239/3,239(실패·취소·skip·todo 0)이 통과했다. 실제 다른 PC 간 접속과 자연 획득은 별도 범위다.
