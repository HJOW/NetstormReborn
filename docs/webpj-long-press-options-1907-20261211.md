# WB04-E1907 — 메인 Options의 길게 누르기 설정(WB-LPRC-1b)

## 구현과 판정

CPP1451 `b72689dfc`의 `RawGameMenus::Options`, `UberGump`의 정규화된 토글/시간 목록과 정확 Tell 처리를 공통 계약 2.5절에 맞춰 반영했다.

- 메인 Options의 `Tell Tips at Startup` 바로 뒤에 `Long Press Right Click` 체크 행과 `Long Press Time`의 다섯 시간 선택을 둔다. 현재값에 체크하고 토글은 반전 후 저장할 명시0/1을 Tell로 전달한다.
- `Patch1101.SetLongPress(0|1)` 및 `Patch1101.SetLongPressMs(1000|1500|2000|2500|3000)`의 정확한 전체 문자열만 해석한다. 대소문자는 무시하며 부호·공백·선행0·뒤 문자는 거부한다. 조회만으로 저장하지 않는다. CPP처럼 유효 직접 Tell도 같은 처리기에 들어간다.
- 게임 중 `RawGameMenus.options()`와 원본 비교용 `includeAll` 메뉴는 그대로다. 실제 입력 변환은 WB-LPRC-2에 남아 있으며 시간 설정 변경은 그 구현에서 다음 누름부터 읽어야 한다.
- 한국어 `webpj/translations/xlat.korean`에7키를 추가하고 자산을 준비했다. 기존 원문 바이트와 LF를 보존하고7블록42줄만 덧붙였다. 일본어·독일어·프랑스어·스페인어는 CP1451의 공개 자산을 그대로 사용한다.

웹 대응표의 `RawGameMenus.cpp` 행은 웹②·Electron② 공유 메뉴로 판정하고 base를 `b72689dfc`로 올렸다. `UberGump.cpp`는 CP1451 메뉴/정확 Tell 부분을 양쪽②로 기록하되 CP1452 입력/UI 대상이 남아 base는 유지했다. CPP 대응표 밖 `LongPressRightClick.cpp/.h`의 명령/라벨 부분도 이번에 소비했다. Electron에는 공유 메뉴를 중복 구현하지 않는다.

## 검증

- 웹 집중47/47: 새 설정·새 옵션·popup·게임 중 메뉴·설정 전송·Reset All.
- 최종 옵션 재검사4/4: 명시 명령/저장·메뉴 조회 무쓰기·ESC/원본 비교 제외·6개 언어의7키 실제 공개 번역표.
- Electron 연관7/7: 설정 파일 저장소·대응표.
- 양쪽 전체 lint 및 보강한 검사 파일 lint 통과. 자산 복사본/manifest 일치.
- 경계 목록은 메뉴와 Tell 처리 두 파일의 정규화 해시만 갱신했고57파일·직접 throw28곳/15파일을 유지했다. 웹 대응표1,160행·오류0.
- 양쪽 빌드 통과: 웹 번들6,083,492바이트(한도9.9MB), Electron 번들7,541,436바이트. `RawGameMenus.cpp` 행 판정 뒤 CPP 미판정은8행이다.
- Electron/웹 Node22 정기 전체는 순차 실행했다. Electron 첫 실행 로그는 `webpj/extracted/elecpj-e1907-full.log`다.
- 최종 Electron 전체:3,201/3,201·실패/취소/skip/todo0·578,253.4825ms·exit0(`elecpj-e1907-full-final2.log`). 두 차례의 실패는 아래 이력으로 보존한다. 웹 Node22 v22.23.3 최종 전체는 `webpj/extracted/webpj-e1907-node22-full-final.log`에 보존했다.

## 정기 회귀에서 발견한 기존 준비 코드 누락

Electron 첫 전체에서 `native-session-binds.test.mjs`의4건이 `장기 가상 삭제의 현재 Native editor owner 미연결`로 실패했다. E1905 `31024faa3`가 `bindConstructionCore/Runtime`의 Native 분기를 같은 저장소13부품으로 바꾼 뒤에도, 이 E1837 검사는 전송 장치만 등록하고 World를 먼저 획득하고 있었다. 이번 옵션 변경은 해당 제품 모듈을 바꾸지 않았다.

World 생성 뒤 Reward 장치를 추가하는 첫 수정도 기존 최초 장치 관문에서 거절됐다. 최종 준비는 첫 World 전에 실제 `ClientGameplayGlobals`·`ClientRandomGlobals`·`ClientSpGlobals`·`CampaignTemplateStorage`를 만들고, 같은 권한/GameAux·SP·현재 editor·직렬화 owner를 저장소와 Session에 공유한다. 선택하지 않는 보상/삭제/표시 효과는 계속 예외를 던지므로 성공값으로 우회하지 않는다. 제품의 선행 관문·기대값·기존 fixture는 그대로다.

최종 Native 결선 집중4/4(5,566.8826ms)와 Node22 동일4/4(4,453.5657ms), 수정 검사 파일 lint가 통과했다. 첫 전체는3,197/3,201·실패4·취소/skip/todo0(618,794.7575ms)이며 통과로 합산하지 않는다. 첫 보완 전체는 `webpj/extracted/elecpj-e1907-full-final.log`로 실행했다.

두 번째 전체에서 기존 Return 검사1건이 Core의0→1 변경 기대에 실패했고 단독 재생에서도 재현됐다. 실제 입력 진단은 owner2·신전0·SP6,500·현재 신전 가격5,000·early=true·기존 카운터0이었다. CPP `FinalizeBattleLeave`는 `canLeave`가 거짓일 때만 패널티를 쓰므로 `canLeave`가 참인 현재 입력의 무변경은 정상이다. 기존 검사는 현재 사제·신전·SP·종료 관문에 따라 조건이 달라지는데도 항상 패널티를 기대했다.

실제 신전 없는 Fort를 확인한 뒤 이 검사 전용의 실제 SP 저장소를0으로 설정하여 저장/읽기에도 같은 부족 입력을 유지시켰다. Return의 실제 `LeaveBattle,1`과 기대 카운터·상태·저장 삭제·World 반납은 그대로 검사한다. 배포 기본 자금·게임 규칙·제품 코드는 바꾸지 않았다. 최종 단독1/1(18,699.7249ms, 테스트 본체8,717.7563ms)·검사 파일 lint가 통과했다. `MoveDialog,br`의 기존 미연결 진단은 EL-8b3a2f로 유지하며 이 검사로 그 배치를 완료 처리하지 않는다. 두 번째 전체도 통과로 합산하지 않고 수정 입력으로 전체를 다시 검증한다.

두 번째 전체는3,200/3,201·실패1·취소/skip/todo0(655,370.6725ms)이다. Return의 Node22 단독도1/1·20,297.0123ms로 통과했다. 세 번째 전체는 `webpj/extracted/elecpj-e1907-full-final2.log`에 TAP 형식으로 실행해 실패 상세를 즉시 보존한다.

메뉴 집중 검사에서 실패는 없다. 번역 파일 전체의 줄바꿈 변경은 커밋 전에 원문 바이트로 복원했다. 원본/CD·기존 fixture와 README 개요는 수정하지 않았다. 실제 게임/별도 창은 아직 실행하지 않았다. 물리 길게 누르기·모바일 확인은 WB-LPRC-2/3과 EL-LPRC-2다. Electron cfg의 엄격한 공백 해석·명시 선택 전 기본값 저장 시점·CPP 양방향 왕복은 EL-LPRC-1에서 확인한다.

웹 Node22 첫 전체는7,237/7,238·실패1·취소/skip/todo0(618,590.2173ms)이었다. korean.test.mjs의 기존 메인 Options 번역 기대 목록에 새 한국어2행이 빠져 있었다. 실제 공개 번역표에서 읽은2행을 기대 목록에 추가했으며 제품 코드는 바꾸지 않았다. Node22 한국어/옵션 집중23/23(5,259.5173ms)로 확인하고 전체를 webpj/extracted/webpj-e1907-node22-full-final.log에 재실행한다. 첫 전체를 정기 통과로 합산하지 않는다.

최종 웹 Node22 v22.23.3 전체는7,238/7,238·실패/취소/skip/todo0·627,090.6019ms·exit0으로 통과했다. 수정한 한국어 검사 lint도 통과했다. 다음 정기는 Electron/웹 Node26 E1910·웹 Node22 E1915이며 다음 구현 단위는 E1908 WB-LPRC-2a다.
