# CP1411 LAN 구성 형식과 원본 입장 경계

작업/마지막 디컴파일 PC는 **HJOW-Athlon**이다. 저장된 정밀 디컴파일을 재사용했으며 원본·디컴파일 소스를 바꾸지 않았다. REA 스킬의 단계별 조사와 독립 읽기 전용 조사2개로 원본 전송/복구와 현재 봇/접속 경계를 대조했다. 새 게임/원본 실행은 없었다.

**CP-MOD-5b1 구성/설계 기반 완료.** [공통 LAN 확장](../netstorm-common-mod-lan-v1-20261130.md)·[기계 계약](../../shared/modding/lan-v1/contract.json)·[독립 벡터](../../shared/modding/lan-v1/conformance/config-vectors.json)를 추가했다. 실제 접속·MOD 실행·복구는 아직 연결하지 않았다. CP-MOD-5b 전체는 미완료다.

활성 ID/정확 버전/정규화 UTF-8 전체 SHA-256·실제 신뢰 API/수학 원문 SHA-256을 전투별 값 사본으로 고정하는 `ModLanConfig`를 만들었다. 원문을 Native map으로 재직렬화하지 않는다. 최대8개·정렬/중복·4096B·필드 길이·프로필·본문 해시·후행 바이트를 검증한다. 빈 목록은 신뢰 실행 자산을 사용하지 않는다. CNG 해시는 게임 RNG와 연결되지 않는다.

Release와 `netstorm_mod_lan_config_tests` **11/11**을 통과했다. Python hashlib/struct의 정상4벡터·재해시한 잘못된 선언17개·정상 wire의 모든 잘린 접두어1,147개·해시/길이/버전 손상·네 불일치 분류·원문/입력 순서 불변을 검사했다. 원시 로그는 `extracted/cpp-mod-lan-1411/`, 제품 해시/접두어 개수는 `cpppj/mod-lan-config-1411.json`에 기록한다.

`netstorm_mod_lan_config_tests.exe`는 개발용 창 없는 집중 검사다. 인자 없이11건을 실행하고 `--list`/`--filter ModLanConfig_`를 지원한다. `python -X utf8 tools/build_mod_lan_vectors.py`는 저장소의 WB 정규화/신뢰 자료를 읽어 공통 벡터 하나를 재생성하며 게임을 실행하지 않는다.

원본 조사에서 복구는 로비를 우회한다는 점과 게임 표의0x87이 이미 사용 중임을 확인했다. 로비 객체는 State7 정리/Player 재할당 때 닫히므로 그대로 유지할 수도 없다. Native 연결 type1 이전·최초 Native 프레임 이전의 별도 transport 입장 장벽이 필요하다. 일반 observer/record에서 닫는 것으로 receiver 실행이 차단되는 것은 아니다. 원본 주소·저장/입력 의미와 후속 설계는 공통 확장6절을 따른다.

다음은 **5b2 입장/고정 원문·seed/실행/복구 결선**, 이어 **5b3 실제 TCP 봇의 일치/불일치/기존 ID 복구·결정론 검증**이다. 5c 배포 뒤 CP-POST-MOD-1(DN 계획 동기화)→CP-POST-MOD-2(한/영 제작 문서)를 진행한다. DN 구현 중지 상태는 유지한다.
