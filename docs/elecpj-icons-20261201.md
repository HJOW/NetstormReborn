# Electron 원본 favicon·창 아이콘 — WB04-E1524

EL-11e를 연결하고 실제 Windows 배포 창에서 확인했다. 선행은 E1523 패키징(`ea7c11f04`)이다. `elecpj/app/index.html`은 `favicon.ico`를 연결하고, `BrowserWindow.icon`은 Windows에서 같은 ICO, 다른 플랫폼에서 같은32픽셀 원본을 추출한 PNG를 사용한다. 설치된 Electron45.5.0의 `electron.d.ts`도 Windows ICO 사용을 권한다. 웹 소스와 웹 favicon은 변경하지 않았다.

## 바이트와 실제 창

`assets/Netstorm.ico`, `webpj/www/favicon.ico`, `elecpj/app/favicon.ico`는 SHA-256 `bd4c18c5cb5f42bc49a1de0c6d6623643fd5377f575e95a1de60a05f01e4f068`로 같다. 실제 렌더러의 link가 가리키는 `netstorm-app://game/favicon.ico` 응답도 원본 전체 바이트와 같다.

HJOW-Athlon에서 최종 패키지 `elecpj/out/packages/build-vcCoQN/Netstorm-win32-x64/Netstorm.exe`를 독립 사용자 루트로 실행했다. 부모 검사 도구가 직접 실행한 PID15096의 `WM_GETICON`을 읽었다. 작은 아이콘16×16과 큰 아이콘32×32를 원본 ICO의 해당 크기와 비교한 결과 **각각 차이0픽셀**이다. 투명도도 비교하고 완전히 투명한 픽셀의 보이지 않는 RGB만 제외한다. 원본 프레임의 PE 자원 바이트 일치 검사는 E1523부터 함께 유지한다.

제목 표시줄을 포함한 실제 창 화면 `elecpj/out/e1524-icons/icons/window.png`를 열어 원본 노란 NS 아이콘과 정상 메인 메뉴를 확인했다. 검사 코드는 게임에 동봉하지 않는 `tools/window-icon.ps1`이며 렌더러에 OS 권한을 공개하지 않는다. 창 소유 아이콘 핸들은 파괴하지 않는다.

## 검사

- Electron Node60/60, lint 성공.
- 실제 배포 창: favicon 응답 바이트·두 창 아이콘0픽셀·메뉴·1-1 브리핑/전투 진입·설정 저장·정상 종료코드0. renderer 오류0, 관측 HTTP 자료 요청0.
- 결과 `elecpj/out/e1524-icons/report.json`, 작은·큰 아이콘 PNG, 실제 창 PNG. Git 제외로 보존한다.
- 포획·희생·특정 적 공격·승리 시험은 하지 않았다. Windows 이외의 창 아이콘 실제 표시는 각 OS 배포 확인에 남긴다.
