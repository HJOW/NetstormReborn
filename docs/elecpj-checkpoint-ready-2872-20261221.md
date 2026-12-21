# 실제 시작 완료 전 Native 복구 저장 유예(E2872)

CPP1526의 `reconnectCheckpointReady` 관문을 공유 Session과 Electron 일반 Login에 반영했다. EL-CP1526-2의 제품/부품 검사는 완료했다. 실제 두 끝의 Fort1/2 부분 적재·호스트 상실/정상 시작·현재/체크포인트/재읽기 대조는 EL-CP1526-1과1528 방송 결선 뒤 계속 필요하다. HJOW-Athlon, 2026-12-21. [CPP 계약](testing/cpp-native-fort-stats-1526-20261221.md)과 RawCampaignSession.cpp의 필드/WriteReconnect·RawCampaignSessionLogin.inc의 타이머 저장 위치를 대조했다.

수정 전 실제 Native Client/전체 GeneralBattle Session과 메인의 실제 SavedStateFile을 연결한 새 검사3개가 모두 실패했다. 시작 전 직접/주기 저장이 부재 파일을 생성하거나 기존 파일을 덮었다. 현재 이름 고리도2칸 소비했다. 최초 로그는 `extracted/checkpoint-ready-2872-before.log`다. fake FILE 성공값이나 다른 프로세스의 CPP 성공으로 대체하지 않았다.

공유 Session owner는 게시 허용을 false로 시작한다. 공유 Login Front에 타이머 전용 저장 장치 선택점을 추가하되 기본 미션은 기존 저장 장치를 그대로 사용한다. Electron 일반 Front만 실제 타이머의 일반 시작/사제 갱신·Begin 소비 후 저장 위치에서 현재 살아 있는 owner의 허용을 true로 바꾼다. 주기 저장은 이 표식을 켜지 않는다. Native writer는 현재 battle이 아니거나 아직 완료되지 않았으면 FILE·SP 진단·현재 복구 전역을 건드리기 전에 로그 후 반환한다. Begin/phase14를 완료 근거로 쓰지 않는다. 독립 typed writer와 원문 RawMissionLoginTimer/RawSavedStateWrite·기존 PE/CPP fixture는 바꾸지 않았다.

새10검사는 실제 Native 세션/사용자 FILE로 부재/기존 파일과 비영 Core11·7·1/복구/SP 진단 보존, phase7/14 × Begin0/1의 유예, 실제 savedGame 로그인 타이머 완료·Begin0 이후 주기976BYTE 저장, 선행 사제 갱신 예외/정상 타이머 재시작, 완료 뒤 비battle 유예, 반납된 콜백의 원래 오류와 표식 불변을 확인했다. 완료 표식 true를 검사 입력으로 주입하거나 타이머 저장 hook을 직접 호출해 정상 완료로 세지 않았다. savedGame 타이머 완료 경로의 부품 검사이며 정상 새 LAN 두 참가자의 시작 완료라고 주장하지 않는다.

추가 예외 검사 첫 실행은 Begin 송신이 end를0으로 소비한 뒤에도 run(false)만으로 자동 재시도된다고 잘못 기대했다. 원문 timer.begin의 end0 효과를 확인하고, 공개 run(true)로 실제 타이머를 다시 시작한 뒤 정상 완료를 검증하도록 새 검사만 바로잡았다. 실패 접두의 저장 유예/표식 false 단언은 유지했다. `checkpoint-ready-2872-focused-r1.log`와 교정 로그를 보존한다.

관련 Electron59/59(원문 실제 Session writer32사례·파일 관찰/guard 포함), Node22 관련46/46, 웹 Node26/22 로그인·타이머 각각51/51, 공유 관문15/15·양쪽 lint/build와 host/map5/5·대응표/경계를 확인했다. 웹 추적 번들은6,174,059바이트다. 마지막 입력 보강으로 SP 진단/비영 Core 보존을 추가한 뒤 같은 관련 검사를 최종 재실행했다. [JSON](elecpj-checkpoint-ready-2872-20261221.json)에 최종 집계와 소스/로그 해시를 기록한다.

최종 경계 검사 첫 실행은 생성 목록이 이전 소스 해시/행 위치라 실패했다. 타이머 선택점 추가에 따른 Login Front 해시1개와 throw5개의 행 위치+2만 바뀐 것을 대조해 목록을 재생성했다.56모듈·28throw/15모듈과 각 식은 그대로다. 경계 자체2/2·최종 check도 통과했다.

실제 창/새 배포 폴더는 이번에 실행하지 않았다. E2870의 이전 새 실행폴더는 이 제품 변경을 포함하지 않으며 최종 새 배포/양끝 검증이 필요하다. CPP·보호 원본/CD·기존 fixture는 변경하지 않았다. 비회귀1단위로 Electron2/3·Node26 2/4·Node22 1/8이다. 다음은 CPP1528 현재 Player/Registry/Source의 Ready·Begin·64h 방송 결선이다. 사제 포획/희생·특정 적 공격·승리·편집기 배치는 실행하지 않았다.
