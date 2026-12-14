# E2294 — 실제 창의 건설 기록 재생·제단 완공

`d2a3c2c2c3b`를 캠페인1-1 실제 Electron 창에서 확인했다. `smoke-build-replay-complete.mjs`는 실제 사제 메뉴로 제단 미리보기를 들고 원래 포인터 판정이 합법인 위치만 선택한다. 미리보기를 Escape로 취소한 뒤 새 격리 사용자 폴더의 기록을 Ctrl+F7로 재생한다. 게임 객체·SP·건설 성공값은 쓰지 않았고 개발자 보조 키 관문만 켰다. 공격·포획·희생·승리는 수행하지 않았다.

## 최종 실행

- 호스트 HJOW-Athlon, 고정25ms·영어·4:3·별도 `NETSTORM_USER_DATA`.
- 자료: `extracted/e2294-build-replay-complete-i/`(Git 제외). `report.json`에 메뉴·실제 배치 판정·시간순 미완성/완성 상태·패킷·OS 종료를, `legal-preview.png`·`completed.png`에 실제 화면을, `after.session.tsv`에 전체 Session을 보존했다.
- 기록 SHA-256: `6180509603d3a3a8aa24c27eb6ca1bd923ad6421dfbfe1fb3a88b71fef1e91e8`.

```text
dais (89, 123) canon=3 rotation=0 delta=0
RLbuilding (0, 0) canon=-1 rotation=-1 delta=1
```

| 실제 관측 | 시작/미완성 | 완성 |
| --- | --- | --- |
| 프레임 | 입력 전67 / 미완성71 | 731 |
| 신규 SID·TYPE·위치 | 15186·165·89,123 | 같은 값 |
| HP·extra | 0·133(건설 bit1 켬) | 1500·132(건설 bit1 끔) |
| 해당 시점 최대HP 조회 | 1500 | 0(비활성 제단 받침은 HP 보유 아님) |
| Player의 제단 네 SID 칸 | 0,0,15186,15186 | 15186,15186,15186,15186 |
| 재생·선택 | playing1 | playing0·선택15186 |

요청은 대상9의 25바이트 건설 패킷 한 건이었다. 최종 클래스는 실제 제단 받침 VT `0x00507950`이며, 미완성 때 관측한 최대HP1500에 도달하고 건설 표식이 해제된 뒤 등록이 완료됐다. 실제 Electron 자식 **종료0·signal null**, 페이지 오류0·외부 HTTP 요청0이다. 최종 Session SHA-256은 `94d50135e55402ea4bb33d28c83bfb2cdc0add4639933095e825019e64eb5661`이다.

**비용은 아직 같은 동작으로 판정하지 않는다.** UI 단가는500이지만 기록 재생에서 실제 SP는3000→3000이었다. 이 값과 라벨 선택·완성·Session을 같은 `.rec`의 C++ 실행과 비교하는 일은 `c3c`에 남긴다. 원본과의 동일성 확인 없이 게임 비용 규칙을 바꾸지 않았다.

## 준비 중 실패와 판정 수정

`extracted/e2294-build-replay-complete`와 접미사 `-b`~`-h`의 시도도 보존했다.

- 첫 시도는 비활성 Rain 워크샾 메뉴를 골랐고, 이후 썬 워크샾은 조사한 위치에서 배치 허용이 없었다. 미리보기 허용을 강제로 켜지 않고 실제 허용되는 제단으로 바꿨다.
- 일반 건물의 `hp === maxHitPoints`를 제단 완공에 적용한 시도는 잘못된 검사였다. `squid-reward.js::hasHitPoints/maxHitPoints`는 Dais의 extra bit1이 꺼지면 최대HP0을 반환한다. 그래서 **미완성 HP0/최대1500 → HP1500/건설 표식 해제/최대0**라는 실제 전이를 확인하도록 고쳤다.
- 사제의 Regular 사건만 건설 완료로 가정한 추가 검사도 실패했다. 최종 검사는 제단 자체의 실제 건설 표식 전이·Player 등록·클래스와 HP 진행을 요구한다. 이들을 단순 객체 존재나 playing0으로 대신하지 않는다.

`build-replay-completion.mjs`와 독립 검사에서 이전 SID·반납/삭제·미완성·낙하·다른 클래스/TYPE·등록 누락을 거부한다.

## 검사와 남은 범위

- Node26·Node22 관련 각각 **19/19**, 실패·취소·skip·todo0.
- 새 도구/관문/검사 lint 통과, Electron 전체 lint·대응표228행·공유 경계도 확인했다.
- 제품·웹 소스·번들 변경 없음. 실제 창용 검사 도구와 관문 검사만 추가했다.
- 다음은 차례가 된 웹 Node26 정기(E2295), 이어 C++ 동일 기록 대조 c3c다. 원격 수입 c2a/c2b는 E2291의 C++ 이동 선행을 계속 추적한다.
