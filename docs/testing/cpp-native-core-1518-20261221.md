# 메타 전투 시작의 Core 대여 교정과 NB12 판정 (1518)

HJOW-Athlon에서1517의 실제 State7 시작 실패를 교정했다. 마지막 디컴파일 PC도 HJOW-Athlon이며 원문 변경·재디컴파일은 없다. **양쪽 네이티브 메타 전투 로그인14·미전송 입력 정리·정상 종료를 확인했고, NB12는 이 로컬 TCP 조건에서 현행 미재현이다.**

## 원인과 수정

제품1517에서 채팅 없이 시작해도 양쪽이 같은 `준비된 Editor/LAN/메타의 실제 cleanup/prefix Core 선택 불일치`로 종료1이었다. 채팅에 의한 이탈과 구별되는 선행 복원 결함이다.

원본 `004b2df0`은 Core0을 선택하고 Player를 재구성한 뒤, 마지막 확정 상태 `005c8758`이29/33이면 Core1 선택을 생략한다(`extracted/refined/originals/Netstorm.c:142259`). 실제 메타에서 새 전투로 넘어가는 State7의 `current`는7이지만 `phase`는33이다. 직접 JoinTestBattle은 phase29를 쓴다. 복원된 cleanup은 이 순서를 이미 지켰지만 `RawCampaignSession`의 준비 대여 검사가 모든 GeneralBattle에서 Player1의10바이트 Core를 요구했다.

검사를 실제 경로별로 고쳤다. 메타 이탈 GeneralBattle(직전 phase29/33)은 NULL·길이0·Active0·PlayerKnown0·battleOwner0·templateOwner1을 모두 요구한다. 그 외 일반 Fort 출처는 종전 Player1+0x6c의10바이트를, MetaMap은 별도 Cached10바이트를 계속 요구한다. 같은 Player 배열 정체성 검사도 유지한다. 생성자가 Core·known·owner를 미리 설정하지 않으며, 이후 실제 로그인 응답의 Core 복원을 기다린다.

새 `CampaignGeneralBattle_PreparedMetaCoreWaitsForLogin`은 phase29/33/6의 정상·잘못된 Core 선택6조합에서 실제 Session 생성과 거부를 검사한다. 정상 대여 뒤 NULL/Player1 상태 보존과 잘못 남긴/지운 Core의 오류를 확인한다. 검사 입력 준비는 Native cleanup 전체를 실행한 증거가 아니며, 그 경로는 아래 실제 메타 실행으로 별도 확인했다.

## 검증

| 실행 | 결과 |
| --- | --- |
| 제품1517·채팅 없음 | 실제 State7 뒤 Core 오류, Client 양쪽 종료1·도구1 |
| 수정 후·채팅 없음 | 양쪽 최종 phase14/known·page battle, Client 양쪽 종료0·도구0 |
| 수정 후·입력 있음 첫 실행 | 준비 입력·전투14·입력 정리는 확인, 최종 봇 관측에서 유한 호스트 종료에 따른 재접속16을 읽어 도구1 |
| 수정 후·입력 있음·종료 여유 확보 | 최종 관측1480 뒤 생존을1700프레임까지 유지. 실제 `BATTLE :nativepending`·양쪽 최종 전투14·Console 숨김/입력 비움·양쪽 종료0·도구0 |
| Release 빌드 | NetstormCpp·NetstormRoot·netstorm_editor_default_name_tests 종료0 |
| 집중 검사 | 새 Core1사례(6조합)·기존 CampaignExistingEditorCheckpoint44사례, 총45/45·실패체크0·종료0 |

첫 입력 실행의 불완전한 최종 결과를 지우지 않았다. 그때 봇은 이미1350에서 전투14였고, 호스트의1500프레임 종료가 상대 최종1480 관측보다 빨라 재접속으로 넘어갔다. 두 실행의 시작 시차를 고려해 최종 관측 뒤 생존 여유만 늘렸으며 전투 조건을 완화하지 않았다. 마지막 실행은 양쪽 실제 최종 phase14를 요구한다. NB12의 즉시 이탈은 이 조건에서 미재현이며, 장시간·실물 두 PC 전체 검증으로 확대하지 않는다.

`tools/cpp_lan_typing_probe.py --without-input`으로 대조 실행을 선택할 수 있다. 기본은 기존처럼 입력을 남긴다. 실제 최종 보고가 있어야 `inputCleared`를 인정하고 입력 기대·전투14·정상 종료를 모두 성공 조건으로 사용한다. 예:

```powershell
python -X utf8 tools/cpp_lan_typing_probe.py --output extracted/native-typing-new --port 22580
```

모든 게임·서버는 별도 `extracted/cpp-native-core-1518/` 하위로 사용자 데이터를 격리했다. 보호2,817파일과 실제 사용자 폴더(파일0·빈 폴더2)는1514 장부와 동일하다. 소유 서버 PID만 정리했다. 사제 포획/희생·특정 적 공격·승리는 수행하지 않았다. 로그에는 기존 버전10.78/10.71 안내·`handleBattleOptions: battle 0 is not valid` 등이 있으므로 로그 전체가 경고 없이 깨끗하다고 주장하지 않는다. 전체 CTest는 반복하지 않았다.

제품 Netstorm.exe SHA-256 `a05e81b2099439df4ba9b506628b7369828a30d2d58300cf0dd97b41c87a1d63`, R.exe `beb4158c1dc6134d8c8e45cd7e3360829407b1c02053f44cbe27130e615f030c`다. [결과 JSON](cpp-native-core-1518-20261221-results.json)·로컬 원시59항목: `extracted/evidence/cpppj/cpp-native-core-1518-20261221-evidence.zip`(SHA-256 `3e91845f339beae0735f9e2353597cfa25aec026fa5cbfeb218c0c0b0be68925`)에 실패·교정·실제 화면/보고·집중 검사를 보존했다.

## 다른 판본과 다음 작업

저장·진행·fort/english·패킷 형식 변경은 없다. 웹은 GeneralBattle을 설치하지 않아①이다. Electron은 `src/network/general-battle-world-install.js:31`이 같은 Player1만 요구하므로② 재반영 필요이며 `EL-CP1518-1`로 등록했다. NB12 자체 판정 선행은 해소하되 Electron의 이 검사를 고치고 자기 실제 실행으로 검증하기 전 완료 처리하지 않는다. DN은 `HostSession.PlayerRecords.cs`의 `AdoptCurrent`가 Core를 바꾸지 않고 `HostSession.GeneralBattle.cs`에도 Player1 고정 검사가 없어 이 결함의 수정 대상은 없다. DN 실제 재검증 완료로 세지 않고 기존 DN-MP 작업을 유지한다. 세 PORT_MAP의 다른 미대조 변경과 기준선은 그대로다.

CP-MPBUG-2~5와 메타 정보창 두 창 확인은 계속 남는다. 이번 수정은 NB12와 별개인 시작 선행 결함이며, NB15/16/17/30/34의 재현 판정으로 확대하지 않는다.

**1523 보관 위치 변경(2026-12-21 사용자 요청).** 비교 원시 압축파일은 위 `extracted/evidence/cpppj/`로 바이트 변경 없이 이동했으며 Git 추적에서 제외했다. 본 설명과 결과 JSON만 커밋한다. 압축 안의 기존 이미지·로그는 로컬에 그대로 보존하고, 새 체크아웃에는 포함되지 않는다. SHA-256·크기·로컬 경로는 결과 JSON의 `evidence`에 있다.
