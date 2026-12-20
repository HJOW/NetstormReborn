# 메타 전투 방의 실제 채팅 입력 확보 (1516)

HJOW-Athlon에서 CP-MPBUG-1/NB12의 재현 준비를 진행했다. 마지막 디컴파일 PC도 HJOW-Athlon이며 원문 변경·재디컴파일·제품 소스 변경은 없다. **NB12는 아직 재현/미재현 미판정이다.**

## 확인한 준비 경계

1498의 TCP 대기실에서 `Tell,Blank`로 표시만 닫고 F3/Enter/문자를 입력해 보았다. `UberLan.inc`의 `PollLanLobby`는 매 프레임 `ShowLanLobby`를 호출하고, 사라진 serial을 발견하면 모달을 다시 만든다. 새 실행에서도 입력은 비어 있었고 Console은 비활성이었다. 전투는 시작하지 않았고 두 Client 모두 종료0이었다(`cpp-lan-typing-1516`). 이 대기실 표시를 반복해서 닫는 방식으로는 활성 입력 조건을 만들 수 없다.

기존 CLI 전용 `test-local-server-search local` 경로로 격리 R.exe에 실제 UDP 검색·TCP 로그인을 수행했다. 메타 안내창을 실제 OK로 닫은 뒤 F3/Enter/문자로 **모달0·활성 Console·입력 `nativepending`**을 확인했다(`cpp-native-chat-1516-r2`). 이어 실제 링 클릭 뒤 `Players in Battle (Zone 1)`에서도 같은 입력이 유지됨을 확인했다(`r3`). 두 실행 모두 Client 종료0이다.

두 Client의 메타 카메라 위치가 달라 첫 링의 클릭 좌표를 각각350,110과260,140으로 사용했다. 실제 준비 UI와 Start Battle을 클릭하는 봇을 `tools/cpp_lan_typing_probe.py`로 정리했다. 후속 실행에서 같은 방의 두 참가자 이름과 입력 활성 상태를 관측했다. 전투 방은 채팅 접두어 `BATTLE :`를 자동으로 붙이므로 최종 입력은 **`BATTLE :nativepending`**, 실제 바이트는 `424154544c45203a6e617469766570656e64696e67`이었다.

## 현재 결과와 다음 단계

최신 실행 `extracted/cpp-native-two-1516-r3`에서 두 Client 모두 정상 종료0, `preparedInput=true`다. **전투 로그인14/PlayerKnown까지 도달하지 못해 `battleReady`는 양쪽 false이고 도구는 종료1로 반환했다.** 준비 완료를 NB12 성공으로 세지 않는다. 호스트의 Start Battle 노출 조건과 원격 참가자의 준비 토글/승인 상태가 다음 조사 대상이다. `NativePlayerInfoInput.cpp`의 준비 요청과 `HudNsInfoMeta.cpp`의 bit2/bit0x2000 관문, R의 `ChallengeReady.cpp` 경로를 실제 통지와 대조해야 한다. 관문을 임의로 끄거나 상태를 주입하지 않았다.

이전 탐색에서는 상대 좌표/준비 버튼 위치와 채팅 접두어를 잘못 가정한 실행도 있었다. 최초 결과를 포함해 원시를 보존했다. 임시 CLI 실행기의 로그 인자에 경로를 넘겨 `fileno` 오류가 난 첫 준비는 Client 실행 전 실패였으며, 파일 핸들을 전달하도록 교정한 뒤 실제 실행을 진행했다.

다음 명령은 Windows·영어1024×768·새 격리 사용자/포트를 사용한다. 이미 존재하는 출력 디렉토리는 거부한다. 현재 남은 시작 조건을 해결하기 전에는 종료1이 예상된다.

```powershell
python -X utf8 tools/cpp_lan_typing_probe.py --output extracted/native-typing-new --port 20780
```

게임 입력·월드/ACK·승리 결과를 합성하지 않는다. 원문 로컬 검색 요청만 예약하고 이후 프로토콜은 실제 제품에 맡긴다. 시작 스플래시는 기존 `native_menu_start.run_menu`로 자기 PID 창에만 클릭하며, 서버는 각 실행이 시작한 PID만 종료한다. 모든 프로세스는 `NETSTORM_USER_DATA`를 `extracted/` 아래 새 폴더로 지정했다. 사제 포획/희생·특정 적 공격·승리 시험은 수행하지 않았다.

Python 컴파일 검사를 통과했고 원본·기존 fixture 등 보호2,817파일의 SHA-256은1514 불변 장부와 동일하다. [결과 JSON](cpp-native-typing-1516-20261221-results.json)과 [원시49항목](cpp-native-typing-1516-20261221-evidence.zip)(SHA-256 `607d6c95639a8a6a78000dec6089bb7653614fa898c165c485bfe040749ad698`)에 준비/실패/종료를 구별해 기록했다. 제품 변경과 원본 버그 판정이 없으므로 DN/EL의 NB12 착수 선행도 유지한다.
