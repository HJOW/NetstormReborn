# 아크 스파이어와0×0 이동 유닛의 빔 예외

2026-12-02 사용자 제보: 캠페인3-3 ‘잔혹’(Vicious)에서 두 아크 스파이어 사이의 적 워크샾/건물에 빔이 동작하다 게임이 멈추고 콘솔 오류가 반복됐다. 사용자 자료는 `screenShots/error_webpj_261202_01.png`~`03.png`와 원래 예외 스택이다.

## 원인과 수정

원래 예외는 `RawSquidNeighbors.readObject`의 `TYPE=70 ... foot=0,0` 범위 오류다. 워크샾이 파괴된 뒤 생성되는 작은 이동 유닛(Dude, TYPE70)은 원본 자산에서 정상적으로0×0 발자국을 사용한다. 빔의 `RawLightningPath.initialize`가 이 유닛의 중심을 조회할 때 복원 코드가 두 치수 모두1 이상이어야 한다고 잘못 요구했다. cpppj에도 같은 검증 조건이 있었다.

두 판본 모두 하한을0으로 수정했다. 원래 좌표/중심/모서리 계산과 음수·지도 초과 치수·비유한 좌표의 거부를 유지한다. 정상0×0의 중심은 같은 단정도 x/y다. 아크 스파이어·캠페인 대본·피해량·타이머와 예외 보고 정책을 바꾸지 않았다.

정기 동작의 하위 예외가 전파되면 현재 호출 횟수/다음 실행 시각의 정상 갱신에 도달하지 못한다. 웹 프레임 오류 처리의 다음 프레임 예약이 같은 실패 정기를 다시 만나므로 같은 SID·count의 세 로그가 반복된다. 사용자 자료의 count7/count15와 검사 중 count90의 차이는 실패 당시 상황의 차이다.

## cpppj CP1444

현재 호스트/마지막 디컴파일 호스트는 HJOW-Athlon이다. 기존 C++ 소스와 자산을 사용했으며 원문 변경·재디컴파일은 없다.

`CampaignArcSpire_TwoFactoriesAndBuildingNaturalDestruction`은 실제 Vicious Fort에 동맹 스파이어 두 기와 적 워크샾 두 채/윈드 배터리를 배치한다. 세 계열 조합(86/86, 87/88, 88/86)을 각각150초 동안 실제 Kernel로 실행한다. HP/사망/프레임 결과를 주입하지 않는다. 수정 전 첫 워크샾 파괴 뒤 `TYPE70 ... foot=0,0`의 같은 예외를 재현했다(`extracted/arc-spire-cpp-regression.log`).

사용자 스택의 실제 float 좌표 `(169.4014892578125,115.5985107421875)`도 독립 중심/모서리 검사에 사용한다. 원래 세 PE의 이웃/다리 변환 자료도 재생한다. 장기 실행은 적 자연 파괴와 생존 스파이어의 정기 예약·빔·정리 깊이를 검사한다. 파괴로 인한 수입 등은 허용한다.

수정 후 실제 Kernel 검사2/2가 통과했다. 세150초 장면에서 적 세 객체의 자연 파괴와346/348/351회 빔을 확인했다(`extracted/arc-spire-cpp-final.log`). 독립 중심/손상 입력과 세 PE 자료 재생5/5도 통과했다(`extracted/arc-spire-cpp-neighbors-final.log`). `NetstormCpp`를 빌드해 `cpppj/build/bin/Release/Netstorm.exe`에 반영했다. 이번 cpppj 검증은 창 없는 실제 Session/Kernel 검사이며 실제 GUI 플레이는 수행하지 않았다. 새 Release EXE SHA-256은 `edc80e754f770ec34f066cb3edc9c4a06593ca008efa20b05acc2f8ed0b0baf1`이다.

## webpj WB04-E1611·elecpj 공통

수정 전 실제 Vicious Session의6000프레임/150초 검사에서도 동일한 TYPE70 예외를 재현했다(`webpj/extracted/arc-spire-web-before-fix.log`). 수정 후 같은 자연 워크샾 파괴·Dude 생성·빔·삭제 검사를 통과했다. 사용자 좌표의0×0/음수/초과/비유한 입력과 원본 이웃·아크/빔 fixture도 검사한다.

집중82/82(원본 아크665행·이웃/빔/입자·번들/대응표), 실제 Vicious Session150초1/1, 양쪽 lint/build, Electron 전체357/357(486.934초)이 통과했다. Chromium 실제 캠페인3-3 검사1/1(31.7초): 정상0×0 Dude를 대상으로 한 빔1회와 전체37회 빔, 두 스파이어의 정기 count10/10, 페이지/콘솔 오류0을 확인했다(`webpj/extracted/arc-spire-browser-final.log`, `arc-spire-browser-probe.json`). 실제10초의 자연 프레임을 실행했으며 관측 wrapper는 원래 addBeam의 this/인수/반환/예외를 보존한다. 고정 시각4/4(4:3·16:9·16:10의90/130프레임 화면/덤프)도 통과했다(`webpj/extracted/arc-spire-fixed-time.log`). 웹 번들5,916,017바이트. CPP 대표 수정은 `7f35da31d639d6bc91238082938481c32ff6ff85`다.

브라우저 검사는 실제 미션 시작 입력 뒤 More 안내를 마치고 게임 시계의 정지 해제를 확인한다. 처음 조사에서 More/지식 검토 창 때문에 정기 횟수가1에 머문 실행은 전제 조건 미충족으로 제외했다. 건설 완료 객체를 같은 실제 World의 생성/Pop으로 준비하고0×0 Dude 대상의 실제 빔 호출, 화면 출력, 정기 횟수 증가와 오류0을 최종 기준으로 삼는다.

전체 잔여 작업은 사용자 요청에 따른 중단 상태를 유지한다. 별도로 요청한 이번 오류 수정을 마친 뒤 섬 그림/Session은 E1612로 인계한다.
