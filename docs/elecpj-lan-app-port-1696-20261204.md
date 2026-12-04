# E1696 — 실제 앱 문서의 LAN MessagePort 인계 (완료)

main/lan-port-controller.js가 최상위 게임 문서 한 개의 현재 owner를 직렬 소유한다. main/main.js는 UUID 하나만 받는 고정 IPC/현재 senderFrame을 검증하고 실제 Electron MessageChannelMain의 port2만 같은 문서에 전달한다. 문서 교체/renderer 소멸은 세대를 올려 이전 준비 요청을 취소하고 실제 자원을 반납한다. 앱 종료는 새 연결을 영구 차단하고 같은 LAN 세션의 실제 OS 반납 뒤 내장 Root worker를 종료한다. renderer 충돌도 실제 반납 완료 뒤 종료1을 요청한다.

sandbox preload는 Electron 사건/임의 IPC/Node 객체 없이 frozen lan.open(UUID)만 공개한다. 같은 요청의 실제 단일 port를 window의 현재 origin으로 넘긴 다음 main 승인/전달 둘 다 끝나야 true를 반환한다. 잘못된/과거 포트는 닫는다. UUID 중복/진행64·전달 예외/승인 실패도 명시 오류다. 두 고정 통로는 netstorm:lan-open과 netstorm:lan-port다.

controller4·preload3·SocketSession5·renderer IO5와 기존 구조/종료/서버 preload/TCP를 합친 집중41/41(2.1787708초), lint를 통과했다. 최초 controller 검사는 실제 이전 문서 close에서 요청이 영원히 대기해1건 실패했다. 고정 terminal 메시지로 교정하고 관련14/14(1.8330495초)를 통과했다.

실제 개발 Electron 두 실행본과 새 x64 Netstorm.exe 두 실행본에서:
- 클릭 시작/실제 메뉴, renderer process/require undefined와 lan.open만 노출.
- 실제 transferable origin/UUID와 현재 모듈의 부분 IO로 TCP7BYTE→반대편·4BYTE 회신.
- 같은 문서의 포트 교체에서 이전 장치 종료 오류·기존 listener 접속 거부.
- 실제 page reload에서 옛 OS 반납·다시 메뉴/새 포트 재연결.
- 연결/새 listener가 열린 상태의 실제 게임 Quit 종료0·포트 반납, 개발 두 번째 앱의 실제 BrowserWindow.close도 종료0.
- LAN 왕복 중 options.cfg BYTE 불변과 종료 뒤 여섯 기존 설정값 보존.

실제 메뉴 screenshot을 육안 확인했다. smoke-lan-port.mjs는 같은 renderer ES 모듈 원문을 변경하지 않고 data URL로 Chromium에 import해 보호된 제품 main/preload와 조합한다. src/network 모듈은 아직 게임 Client owner/로비에 통합되지 않았으며 번들의 제품 LAN 전투 완주로 세지 않는다. 패키지는 build-Jaj85P/Netstorm-win32-x64이고 자산 검증/두 앱 실제 창을 통과했다. 배포 두 번째 창은 실제 게임 Quit이며 개발판 별도 창에서 네이티브 닫기를 확인했다.

첫 두 앱 도구의 마지막 options.cfg 전체 바이트 비교는 정상 Quit의 Settings.save가 기본 키를 추가하는 동작 때문에 실패했다. 통신 단계의 바이트 불변과 종료의 기존 설정값 보존으로 나누었고 두 판본 재검사를 통과했다. 기대 TCP BYTE/종료 코드는 바꾸지 않았다.

별도 내장 Root 실제 창 회귀를 무거운 Electron 전체와 병행했을 때30초 종료 시간 초과1건이 있었다. 로그의 실제 Root stopped와 shutdown은 이미 기록됐다. 따라서 유휴 select가 원인이라는 초기 추정은 기각했고 소켓 wake 코드를 추가하지 않았다. 종료 사건/남은 OS 자원 계측 실행은 before-quit→window-close/closed→will-quit→quit와 종료0을 통과했다. 전체 검사 없이 직렬로 반복한 같은 Root 창 검사3회도 모두 통과했다. 최초 시간 초과의 직접 원인은 미확정이며 해당 실패 보고서를 보존한다. 안정적인 검증을 위해 실제 창 도구와 무거운 전체 검사는 순차 수행한다. worker도 실제 무입력 상태 뒤 stop이 추가 TCP 없이10초 안에 종료되는 검사를 추가했다(최초 단독1/1 통과). 이를 원인 교정으로 세지 않는다.

중간 전체 Electron 실행은 실제 창 시간 초과를 조사하려 중단했으며 통과로 세지 않는다. 새 최종 전체와 E1696 정기 웹 Node26→Node22는 후속이다. 웹 소스/번들은 변경하지 않았다. 게임 Client TCP owner/Registry·지연/모드 입장·UDP/미션 인계는 EL-9b5~7에 남는다.

Git 제외 근거:
- elecpj/out/e1696-two-apps-final/report.json, e1696-packaged-two-apps/report.json
- elecpj/out/e1696-controller-first.log, e1694-1696-focused-terminal.log, e1694-1696-related-final.log
- elecpj/out/e1696-root-regression/report.json(실패), e1696-root-quit-trace/report.json, e1696-root-serial-1..3/report.json
- elecpj/out/e1696-idle-stop-first.log, e1696-package-build.log

도구: smoke-lan-port.mjs [새 결과 경로], NETSTORM_LAN_EXECUTABLE은 배포 Netstorm.exe 선택이다. smoke-local-root.mjs의 NETSTORM_ROOT_TRACE_QUIT=1은 개발 실행의 종료 사건/OS 자원을 stdout에 기록한다. 원본/CD 파일과 실제 사용자 저장본은 수정하지 않는다.

마지막 확장 집중46/46(6.8409359초)·lint도 통과했다. 실제 창을 모두 반납한 뒤 최종 Electron 전체 e1694-1696-electron-full-final.log를 실행 중이다. 해당 실행이 끝난 뒤 정기 웹 Node26→22를 이어간다. 전체 검사 중에는 이 실행이 import한 코드/fixture를 고정한다.

사용자 후속 지시로 Electron 전체는 완료 단위3회당1회로 변경했다. 현재 E1694~E1696 묶음은 실행 중인 최종 전체로 검증하고 다음 묶음 마감은 E1699다. 단위마다 집중/연관 검사·lint와 기존 웹4/8회 주기는 유지한다. E1694/1695는 집중/연관/lint·실제 창 근거로 먼저 마감할 수 있다.

최종 마감: E1694~1696 고정 작업본 Electron751/751(569.8258346초), 정기 웹 Node26 v26.13.0 7,143/7,143(1043.9701898초)→Node22 v22.23.3 7,143/7,143(1331.6786987초), 모두 실패·취소·미실행0·집중46/lint·개발/배포 두 앱으로 마감했다. 같은 전체 실행을 단위별 횟수로 합산하지 않는다. 다음 Electron 전체 E1699, 웹 정기 E1700 Node26/E1704 Node26→22다. E1697의 새 Client TCP owner와 그 helper 수정은 이 마감 뒤 후속 작업이며 이번 Git 커밋에서 제외한다.
