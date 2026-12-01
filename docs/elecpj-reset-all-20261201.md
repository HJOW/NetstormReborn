# 확인된 전체 초기화와 종료 — WB04-E1514 / EL-3c

Electron은 Reset All 확인 뒤 사용자 파일 초기화에 성공해야 종료한다. 웹은 기존의 저장 키 삭제·앱 정리·페이지 재로딩을 유지한다. 앱별 호스트 등록소의 `settings.resetAll`과 `presentation.resetAll` 두 경계를 연결했으며, 확인 창이 실제로 열린 뒤 한 번만 받는 기존 제출 토큰도 그대로다. JSON 복사/불러오기는 바꾸지 않았다.

## 파일과 실패 경계

초기화는 메인의 인수 없는 동기 IPC로 수행하고 성공 응답 뒤 기존 quit을 요청한다. 다른 프레임·인수/경로 지정은 거부한다. quit도 응답 전송 뒤 종료하도록 예약한다.

사용자 루트/Saves와 모든 대상 파일의 종류를 쓰기 전에 확인하고 링크/디렉터리를 따라가지 않는다. `options.cfg`를 빈 정상 파일로 남겨 옛 설치/중간 JSON의 설정 재유입을 막는다. 삭제 대상은 `electron-user-state.json`(설정/진행 이행 백업과 모드), `!state.dat`, `fullscreenStateFile.dat`, `!rootservers.dat`, `!state.dat.lan`·`.lan.next`·`.lan.prev`다. 복구 `.lan.lock`이 있으면 변경 전에 거부한다. 실제 TCP 복구 저장과의 동시 거래는 EL-9의 소비 단계에서 다시 확인한다.

성공한 저장소 인스턴스는 setItem/removeItem을 닫아 늦은 모드 저장이 삭제한 값을 되살리지 못하게 한다. 새 프로세스는 빈 cfg에서 정상적으로 기본값을 읽는다. 경로 조회·교체·삭제 실패는 숨기지 않고 UI에 기존 초기화 실패 안내를 보이며 종료를 요청하지 않는다. 여러 파일의 삭제 중 권한이 바뀌면 일부 삭제가 이미 끝났을 수 있는 점은 C++와 같은 명시 파일 초기화 경계다.

커스텀 맵·캡처·로그·이름을 모르는 Saves 파일은 보존한다. 초기화는 이 버전의 실제 모드 저장소(JSON)를 지우며 다른 구현의 미사용 모드 디렉터리를 열거하지 않는다.

## 확인 문구와 실제 창

6개 언어 모두 모드 삭제 안내·확정/취소 단추를 유지하고 마지막 안내 줄만 종료로 바꾼다. 기존 native 확정 문구와 맞췄다. 웹 확인 창 문구는 그대로다.

실제 Electron에서 영어·한국어 각각 확인 창 열기 → 취소 → 값 보존 → 다시 열기 → 확정 → 프로세스 종료 → 같은 루트 재실행을 확인했다. 확인 창에서 종료 문구를 실제 styleText로 검사하고 한국어 화면도 육안으로 확인했다. 재실행은 음량5·welcomeGiven0·빈 진행·모드0이며 클릭 후 Welcome이 열린다. 초기화 전 합성 DoneResetProbe는 실제 승리 증거가 아니다.

`CustomMaps`·`Captures`·`logs`와 `Saves/keep.bin`은 그대로이고 지정한 상태/모드 파일은 없어졌다. 두 언어 모두 페이지/콘솔 오류0·브라우저 대화상자0. `elecpj/out/reset-RYeYVC/report.json`과 `english-confirm.png`·`korean-confirm.png`과 각 `-welcome.png`가 근거다. 실제 사용자 설정/원본 파일은 사용하지 않았다. AGENTS 예외 호스트 HJOW-Athlon/192.168.0.94에서 수행했다.

```powershell
npm --prefix elecpj run build
node elecpj/tools/smoke-reset-all.mjs
```

## 검사

웹 집중11/11, Electron33/33, 양쪽 lint/운영 빌드와 경계 신선도 통과. 처음 경계 검사의 이전 netstorm.js 해시는 검토 후 명시 갱신했다(표지59파일·직접 오류29문장/15파일 그대로).

Chromium 고정 시각·Reset All·JSON 전송8/8이다. 4:3·16:9·16:10 화면의 알려진 차이 밖0픽셀·허용 밖 덤프0을 유지했다. Tutorial6 검사는 진입/안내 가격과 난이도 변경 차단까지만 수행했다. 공격·포획·희생·승리를 강제로 재현하지 않았다.

정기 Node26.13.0 전체 **7,072/7,072**, 실패/미실행0, 781.21초(`elecpj/out/e1514-node26.log`)다. 주기 v26=0/4(다음E1518), v22=2/8(다음E1520). 웹 번들5,887,590바이트, Electron renderer5,889,750바이트이며 호스트 cfg 번들은 별도다. EL-2b의 실제 색표 파일 캐시가 남아 있어 EL-3d 하위 단위로 명시 분리했다. 이를 연결한 뒤 EL-4 로그 공통 구조로 간다.
