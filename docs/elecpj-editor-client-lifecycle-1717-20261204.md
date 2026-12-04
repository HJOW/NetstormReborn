# E1717 — 같은 앱 재초기화의 편집 소비자 수명

EL-8f는 같은 Netstorm 객체의 destroy/init 뒤 이전 EditorState/이름 UI가 옛 Client 물리를 빌리지 않도록 최종 정리를 연결한다. webpj 작성 소스/번들은 바꾸지 않는다. LAN 로비/메타/전투 본문은 EL-9c~e에 남는다.

## 구현

CPP `ClientMain.cpp` 297행 소멸자의 DisposeMods→ShutdownDevices→menu.reset 순서를 사용한다. Electron은 양쪽 예비 callback 검사를 먼저 통과한 뒤 같은 모드에 destroy 종료를 예약하고 Native 연결표를 닫고 편집 UI/World/State를 반납한다. Player·시계·Gump·표면은 이 동기 구간보다 오래 유지하며, 소켓/기록의 실제 OS 완료 Promise는 기존 quit 장벽으로 기다린다. World 교체에는 최종 Client dispose를 쓰지 않는다.

- `assertClientConnectionIdle`은 실제 RawConnectionRegistry의 device/cleanup 깊이와 현재·잔류 Node 배송 깊이만 검사한다. 깊이/완료/게임 flag를 강제하지 않는다. Meta Runtime의 송신·수신·등록 callback도 효과 없는 예비 검사로 공개한다. Runtime이 아직 없는 편집 Client도 보호한다.
- 플랫폼은 Editor/Network 훅을 합성한다. 단순 spread로 정리 훅을 덮어쓰지 않는다. 예비 검사 실패는 모드 종료·Node·UI·World 반납을 시작하지 않는다.
- Editor는 기존 소비자만 조회해 같은 Root의 이름 모달과 현재 Native State를 반납한 뒤 WeakMap에서 제거한다. 종료 때문에 파일/World/State를 만들지 않는다. 이름 입력 프레임·State Poll·World callback 중에는 반납을 거부한다.
- 실제 local 정체성이 바뀐 이전 Native State는 새 Client 요청을 실행하지 못한다. 다음 실제 편집 명령은 현재 Client로 새 소비자를 만든다. 오디오/글꼴의 기존 앱/World 세대 보호는 유지한다.

## 검증

집중3건을 포함한 최종 연관28/28(44.619824초), 기존/신규 편집 요청 회귀1/1(21.483230초), lint·제품/host 빌드가 통과했다. 실제 Netstorm·TEST01 전체 World·보호 파일 장치에서 Native 순서·모달 반납·callback 거부를 검사한다. 순서 검사에는 실제 ModManager/ModGameHost/ModStore를 사용하고 end/Native/World의 실제 호출만 관찰한다. VM 사건 실행은 이 호출 순서 검사의 범위 밖이다. 최종 전체 회귀에도 강화한 같은 검사를 포함한다.

개발 최종 창 `elecpj/out/e1717-editor-development-complete/report.json`은 ok:true다. 실제 목록에서 TEST01을 두 번 선택해 매번 editor1·loaded:true·phase4·실제 bindings2였다. Edit→SaveGoMain→동일 Netstorm destroy/init에서 새 local/Registry/Player·이전 bindings0을 확인했다. 활성 Editor 직접 destroy/init은 실제 순서 `mods:destroy,native,mods:leave,world,mods:destroy,native`와 World 반납/이전 bindings0이었다. 중복 end/최종 표 정리를 임의로 없애지 않았다. 새 이름 모달을 실제 버튼으로 열고 game quit 종료0까지 확인했다. pageerror/console error0·process/require undefined이며 한글/공백 사용자 폴더다.

현재 최종 x64 배포판은 `elecpj/out/e1717-editor-package-complete/build-Mslc8E/Netstorm-win32-x64/Netstorm.exe`다. 포장/아이콘/자산 검사도 통과했다. 동일 검사 `elecpj/out/e1717-editor-packaged-complete/report.json`도 ok:true·실제 같은 반납 순서·두 Edit 설치/동일 앱 재진입·활성 World 반납·이름 모달 quitResult:true/종료0·오류0으로 통과했다.

제품 번들은6,289,725BYTE이며 SHA-256은 `2af038bfce4707e33321b427499c6a3eff425488cc4f9a3d3c74909627a57b27`다. webpj 소스 SHA-256 `44355e1374faa68e31c132e280eea6ca087e95baaeaec7f9c095859e3ff1262a`·번들 `fc24ead709e9e6dcd82f210a58a9f040be8682c471968401d4d7fff1a9b30012`는 E1716과 같다. 최종 Node v26.13.0 Electron 전체는864/864·412.488741초·종료0, 실패/취소/미실행0이다(`elecpj/out/e1717-electron-full-final.log`). 작성 코드/제품 번들517개 SHA-256이 실행 전후 같다. E1715~E1717 묶음을 검증했고 다음 Electron 전체는 E1720이다. 고정은 해제했다.

## 실패 기록과 남은 확인

- 수정 전 `e1717-before.log`는 실제 종료 뒤 편집 World가 남는 두 경로와 이름 모달 토큰2 잔류로3실패였다. 검사 장면의 미연결 화면/색표 IPC와 메뉴에서 World 전용 입력 프레임을 호출한 초기 설정 오류는 이 재현에 포함하지 않는다.
- 초안 연관49 중1실패는 반납 오류 문구를 바꾼 탓이다. 반납/교체 거부를 나눠 기존 문구를 보존했고 해당 기존 요청 검사1건이 통과했다.
- 첫 정기 Electron 전체는864건 중863통과·1실패(404.680442초, 그 외 취소/미실행0)였다. E1715가 ClientPacketRecord 행을 교체하며 빠뜨린 E1510 호스트 판정 출처를 이전 Git 행과 대조해 복원했다. adapt 계획의 E1715 구현 완료와 E1716 자연 결합 완료를 기록했다. 검사/status를 약화하지 않았고 호스트 판정/대응표4건이 통과했다. 첫 실행 전후517개 코드 해시는 같았다.
- CPP 순서 추가 감사에서 Native가 모드 destroy보다 먼저 선택되는 차이를 실제 ModManager로 재현했다(`e1717-mod-order-before.log`). 예비 검사 뒤 destroy를 먼저 선택하도록 고쳐 Editor 정리의 leave가 최종 종료를 먼저 소비하지 않게 했다. ModStore 검증기를 빠뜨린 초기 검사 설정 오류는 이 재현에 포함하지 않는다. 초안 순서/문구의 이전 배포판은 최종 코드 증거로 쓰지 않는다.
- 첫 배포 시험 `e1717-editor-packaged`(모드 순서 보완 전 LP9dF9 패키지)는 재초기화까지 통과했으나 창 반납 뒤 프로세스 종료가30초를 넘었다. 렌더러/console 오류0이며 시험 PID12284만 종료했다. 같은 제품의 보호 로그 계측 `e1717-editor-packaged-trace`와 비계측 `e1717-editor-packaged-final`은 전체 단계·quitResult:true·종료0이다. 계측의 유일한 WARNING은 시험이 요청한 메인 활동 저장이며 실제 shutdown을 확인했다. 제품/기한/종료 방법을 바꾸지 않았다. E1715 지연과 같은 원인인지는 미확정이고 수정됐다고 주장하지 않는다.
- 설치된 Playwright의 CDP close가 전송 연결만 반납하는 구현을 읽었지만 지연 원인이라는 증거는 아직 없다. 도구는 창 반납 뒤 시간 초과를 다시 만나면 CDP만 반납한 뒤5초의 실제 exit을 추가 진단하되 원래 실패/30초 판정은 유지한다. EL-5a1(E1718)에서 디버거 영향과 디버거 없는 실제 종료를 분리한다.

이 단위의 실제 창은 HJOW-Athlon의 AGENTS 예외로 실행했다. 원본 실행 파일·실제 전투/포획/희생/승리는 구동하지 않았다. dotnetpj 파일/프로세스는 보존했고 TCP 점유 충돌은 관측되지 않았다. 개발 두 번째 Edit와 배포 이름 모달 캡처도 직접 확인했다.


E1718 검증 보강: 기존 스크립트의 숨김 실행에서는 Win32 표시 창 핸들이0임을 확인했다. E1717 렌더러/Client 결합 결과는 보존하며 실제 OS 표시 창 확인은 E1718의 표시 모드·자기 PID 조회·개발/배포 두 앱으로 보완했다. 초기 종료 지연 원인은 여전히 미확정이다. [추가 근거](elecpj-quit-isolation-1718-20261204.md).
