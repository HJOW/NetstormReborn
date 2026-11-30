# CPP1428 실제 TCP의 고정 원문과 로컬 오류 복구

2026-11-30 · 제품1428/11.01 · 작업/마지막 디컴파일 PC **HJOW-Athlon**. 원본/디컴파일 소스 변경이나 재디컴파일은 없다. CP-MOD-5b3c2와 전체5b를 완료했다. 배포5c는 남아 있다. EXE SHA-256은 `f23741a0202aa3e2a8a7670a407cc5285d74b8a48697a06f363759dafcea035a`다. [창 없는 계약 대조1427](cpp-mod-frozen-contract-1427-20261130.md)와 실제 실행을 구별한다.

## 실제 검사 도구

`tools/cpp_mod_frozen_recovery.py`는 서로 독립적인 두 정상 TCP 전투를 사용한다. 삭제 사례는 원래 Escape/Options/Manage Mods에서 다음 설정을 끄고 삭제한 뒤, 게임이 쓴 정상 Native976B/원문 기록으로 같은 ID를 새 프로세스에 복구한다. 현재 VM은 삭제로 중지되지 않아야 하고 새 복구 VM도 최초 원문/seed를 사용해야 한다. 관리 설치는 빈 값으로 남아야 한다.

오류 사례는 같은 유효 패키지를 두 참가자에게 설치하고 owner2의30번째 공개 tick에서만 오류를 낸다. 이는 원래 공통 probe를 새 값으로 복사해 WB/Acorn으로 비실행 검증한 변형이다. 저장소 원문·Native 패킷·복구 파일을 변조하지 않는다. 실제 관리 화면에서 다음 설정을 다시 켠 후에도 현재 오류 VM은 중지 상태여야 한다. 새 프로세스의 기존 ID 복구에서도 최초 구성/seed/오류 ID를 유지하고 guest 생성/등록/시작은0이어야 한다. host VM과 전체 공유 객체/접속부·8칸 SP는 정상이어야 한다.

## 최초 실패: MP Escape Players 의존 누락

`extracted/cpp-mod-frozen-recovery-1428/removed1/`의 최초 실행25996은 실제 두 참가자 시작/VM/seed/RNG/p 선택을 마친 뒤 bot의 Escape에서 종료1이었다. host는 정상 종료0이다. 원문 오류는 `게임 메뉴의 선택된 실제 게임/GUI 의존 누락`이며 bot의 stderr/사용자 로그와 host의 실패 관측을 보존했다. 이 실행을 정상 관리/복구 통과로 세지 않는다.

Escape의 `RawGameMenuBar`는 Game/View/Options뿐 아니라 battle인 경우 Players 하위도 즉시 작성한다. `RawGameMenus::Players`의 비미션 가지는 rank/rankPicture/level/format 네 hook을 요구하지만 Session/외부 공급기에 없었다. 캠페인 가지는 이 네 장치를 사용하지 않으므로 기존 미션 검사가 누락을 드러내지 못했다.

후보는 같은 `RawCampaignSession::BindGameMenus`에서 현재 battleOptions의 `BattleSlotRank`, 실제 Player+6c/Core와 현재 TYPE의 `CoreTechnologyWeight`, 현재 icon TYPE의 B/C와 `ChatPrefixIcons`, 원본 바이트의256BYTE CRT 숫자 서식을 연결한다. 사제/제단·leave/shame의 기존 판단과 원문 메뉴 분기는 유지한다. 실제 Session의 옵션 변경·Core/TYPE 변경·아이콘/서식 범위 회귀를 추가했다.

원본 독립 대조 자료는 `extracted/refined/originals/Netstorm.c`다. `004cbf10`의161534~161541은 RefreshPriest→Player+50 체크 캡처→번호→`0041c5b0`→`0042f480`,161587~161589는 이름 뒤 번역→`0042b210(Player+6c)`→`004a89c0(local256)` 순서다. 기술 합계34588~34601과 랭크 아이콘38616~38640/최대값158108~158121도 기존 본체와 대조했다. Game의 shame/leave161448~161479는 이미 실제 장치를 사용하므로 새 판단을 추가하지 않았다.

## UTF-8 보고와 검사 장치의 최초 실패

첫 메뉴 수정의 빌드97114와 집중81/81은 통과했다. 실제 `removed2`는 관리 화면까지 진행했지만 `raw_html_body`가 원본 글꼴 바이트를 그대로 JSON에 실어 Python의 엄격 UTF-8 reader가 실패했다. 최초 reply는1,137,717바이트/SHA-256 `882ac8f66781bcf403da316aa37911b9a865844c503b5db4e12bfd0a5e75300b`, 첫 잘못된 바이트는16552이며 표시의 middot `0xb7`이었다. 같은 본문에는 한글 표시 토큰도 있었다. 본체 fatal 로그는 없고 reader가 끊긴 하네스가 bot을 종료1로 반납했으며 host는0이다.

전체 원시는 최초 result.json과 `extracted/cpp-mod-frozen-recovery-1428/mcp-invalid-removed2-reply.bin`에, LF로만 나눈 정확한 행 요약은 같은 폴더의 `mcp-invalid-removed2-summary.json`에 보존했다. 글꼴 제어 바이트를 Python splitlines의 행 경계로 오인하지 않는다. 실행 reader에 대체 디코딩을 넣지 않았다.

`RawMenuControls::Report`의 표시 문자열6경계(NSInfo 제목·HTML 버튼/본문·도움말 본문·메뉴 제목/항목)에 `DecodeDisplayText`와 TSV 줄/칸 정리를 적용했다. 실제 UI/원본 버퍼는 바꾸지 않는다. 큰 프로토콜 오류 원시는 별도 파일로 보존하고 도구 JSON/콘솔에는 요약만 남긴다.

검사 소스를 새 집중 대상에 함께 넣은 빌드2는 기존 Editor fixture helper가 빠져 링크1이었다. 필요한 helper가 이미 있는 main_popup 대상의 이름 필터로 옮기고 새 메뉴 대상은11건으로 유지했다. 빌드3은 종료0이며 선정111은110통과·새 UTF-8 검사1건의2check 실패였다. Latin 문자는 이미 UTF-8로 나왔으나 독립 MenuClient의 원문 파서 기본false가 한글을 제거했다. 진단 빌드4/해당1건, 글꼴만 맞춘 빌드5/해당1건의 실패도 보존했다.

기대 한글/1252 문자열은 유지하고, 이 검사에만 제품과 같은 외부 Galmuri11과 `extendedText=true`를 설정했다(ClientMain.cpp의266/817). 다른 원문 fixture의 기본false는 바꾸지 않았다. 빌드6 종료0·해당1/1 통과이며 나머지110건을 반복하지 않았다.

실제 `removed3`는 한글/특수문자 보고를 정상 읽었으나 도구가 버튼을 본문에서 기다려 timeout이었다. 둘 다 정상 종료0이며 원시를 보존했다. 본문과 실제 표시 버튼 행을 구별하도록 조건을 고쳐 `removed4`로 확인했다.

## 최종 결과

| 실제 사례 | 현재/복구 VM과 다음 설정 | 공유 객체 / 로컬 파생 객체 |
| --- | --- | --- |
| removed4 | 비활성/삭제 후 현재 VM1, 새 기존 ID 복구 VM1·생성/등록/시작 각각1, 설치/관리 파일 빈 값 | 6,070 / 52 |
| fault1 | owner2 공개 tick 오류 후 VM0·이미 실행한 누계1, 다음 설정 다시 켜도 현재 오류 유지, 새 복구 guest 생성/등록/시작0 | 7,419 / 46 |

두 사례 모두 최초 구성/전투 ID/seed를 유지했다. 양쪽 subscriber `0x610001`/`0x610002`, LocalHost/OpponentBot, flags `0x43`와 owner1/2가 같고8칸 SP는 각6500이다. 공유 객체/접속부 전체를 엄격 비교했으며 다리 차이를 임의 허용하지 않았다. 각 사례의 host/기존 bot/새 복구 bot, **최종6프로세스 모두 종료0**이다. 최초 제품/프로토콜/도구 실패는 이 정상 집계에 넣지 않는다.

오류 사례의 실제 로그는 `frozen-recovery-owner2-fault` 원인2기록을 남겼다. 다음 설치는 enabled=true/lastError=null이며 파일도 남아 있지만 같은 전투 복구는 오류 원문을 재실행하지 않았다. host는 오류 ID 없이 VM1·누계1을 유지했다. 원인 로그/오류가 없는 다음 활성 설정의 추가 검사는 실제 보존 로그/설정으로 재판정했으며 GUI/TCP 전체를 반복하지 않았다.

최신 집중 판정은 **초기 통과110 + 교정한 UTF-8 검사1 + LAN 투영 계약3**이다. 새 전체114건을 한 번에 실행한 결과로 세지 않는다. Python48/48(실제 보고/패키지20·다리22·복구 비교6)도 통과했다. 실제 보고 재판정은 passed 표식 대신 누적 guest·고정 구성/seed/오류·현재/복구 상태·버튼/UTF-8·관리 저장·참가자/8칸 SP를 읽는다.

공통 API/선언/fixture와 실행 원문은 유지하고 CPP 대응표만 검증된 LAN 정책·seed/Ready·복구 상태로 갱신했다. 이 의도한 투영1파일과 나머지13파일을 구별했다. 보호3,232파일/격리 실행 자료1,393파일은 SHA-256 불변이며 실행 자료에는 추가/누락 파일도 없다. Windows/슬래시 경로 표현을 같은 형식으로 비교했다.

[기계 판독 결과와 실제 필수 행](../../cpppj/mod-frozen-recovery-1428.json)을 따른다. 큰 객체 행은 JSON에서 제외했고 엄격 비교에 사용한 전체 TSV/PNG/로그는 위 원시 폴더에 보존했다. 다음은5c 배포, 그 뒤 DN 계획 동기화와 한국어/영어 MOD 제작 문서다. 새 ID 중도 참가·물리 LAN/자연 플레이·사용자 직접 확인의 기존 제외는 유지한다.

## 개발용 실행

```powershell
python -X utf8 tools/cpp_mod_frozen_recovery.py --exe cpppj/build/bin/Release/Netstorm.exe --game extracted/cpp-reset-all-1325/game --output extracted/my-frozen-recovery --case all
cpppj/build/bin/Release/netstorm_campaign_game_menu_tests.exe
cpppj/build/bin/Release/netstorm_main_popup_tests.exe --filter RawMenuControls_
```

출력은 새 디렉터리여야 한다. `--case removed` 또는 `--case fault`로 통과한 다른 사례를 반복하지 않고 선택할 수 있다. 로비/게임/상대 포트는17800/17799/17801 기본이며 서로 다른1..65535로 변경할 수 있다. 기존 사용자의 저장/설치는 읽지 않고, 스스로 시작한 프로세스만 반납한다. 실제 게임 실행 확인 규칙은 AGENTS.md를 따른다.

`netstorm_campaign_game_menu_tests.exe`는 개발용 집중 검사이며 무인자로 등록한 전체11건을 실행한다. `--list`와 `--filter 부분이름`도 지원한다. 빌드 때 지정된 저장소의 보호 자산/원문 fixture를 읽고 실제 Session/메뉴/막대를 창 없이 대조한다. 게임 배포에는 넣지 않는다. 실제 입력/창 관문을 이 검사로 대체하지 않는다. HTML 보고의 UTF-8 회귀는 필요한 Editor fixture helper가 이미 연결된 기존 `netstorm_main_popup_tests`의 이름 필터로 검사한다.

변경15파일의 UTF-8/BOM·Python 구문·JSON, 문서 상대 링크232개·LEFT_JOBS.md CRLF와 diff 공백 검사를 통과했다. 이번에 시작한 게임은 모두 종료했다.
