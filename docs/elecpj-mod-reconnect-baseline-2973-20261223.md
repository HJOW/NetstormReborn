# E2973 MOD 켬 재접속 CPP 기준 재확인과 시험 패키지 검사 줄바꿈 수정 (EL-9-14 준비, 2026-12-23)

## 결론

EL-9-14(MOD 켬 재접속의 고정 사본 일치·불일치 진단)의 비교 기준인 CPP 실제 두 창 장치 `tools/cpp_mod_frozen_recovery.py`를 현재 Release `Netstorm.exe`로 다시 돌려 두 사례 모두 통과했다(`extracted/cpp-mod-frozen-2973b/result.json`).

- `removed`: 참가자가 전투 중 Options → Manage Mods에서 검사 MOD를 비활성·삭제해도 현재 VM은 계속 돌고(`mod_diag.active` 1), 정기 저장 뒤 종료·재기동·복구 Yes에서 최초 고정 구성(configSha256·seed·battleId)으로 복구되며 삭제한 다음 설치는 되살리지 않는다.
- `fault`: owner2만 공개 tick 30번째에 오류를 던지는 패키지에서 owner2의 `faultedIds`가 `lan.tcp-probe`, VM 0으로 멈추고 host는 계속 돈다. 다음 설정을 다시 켜도 현재 오류 VM은 되살지 않고, 복구 뒤에도 오류 목록이 유지되며 새 guest 진입(create/register/start)이 0이다.

## 수정

처음 실행은 시작 전에 `TCP 모드 fixture가 WB 정규화/생성 원문과 다릅니다`로 멈췄다. 저장소의 `shared/modding/lan-v1/examples/tcp-probe.nsmod.json`은 LF인데 이 체크아웃(`core.autocrlf=true`, 속성 없음)에서 CRLF로 풀려 바이트 비교가 어긋났다. `tools/build_mod_lan_probe.py`의 `load_probe_fixture`가 CRLF를 LF로 바꿔 비교하도록 고쳤다(내용 비교는 그대로).

## 다음

elecpj 쪽 같은 두 사례의 실제 창 장치가 없다(`smoke-lan-battle-start.mjs`는 MOD 미지원). 다음 단위에서 같은 검사 패키지를 두 elecpj 앱의 관리 설정에 설치·활성화하고 LAN 전투 → 관리 비활성·삭제 또는 로컬 오류 → 정기 저장 뒤 종료·재기동·복구 Yes를 같은 판정(고정 구성·seed·전투 ID·오류 목록·guest 진입 수)으로 돌린다. EL-9-15(복구 뒤 MOD 실행·종료·오류 중지와 반납)도 같은 장치로 관측한다.
