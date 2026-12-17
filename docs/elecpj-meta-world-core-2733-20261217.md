# E2733 메타 Session Core 대여 준비

cpppj `NativeMetaState.cpp`의 State19는 메타 모드를 켠 뒤 Core를 선택한다. 이때 공통 `ClientCoreDataGlobals`는 Player1이 아닌 같은 Client의 캐시 10BYTE를 가리킨다. 기존 준비 World 검사는 Player1만 허용해 이 메타 선택을 거부했다.

명시 World 설치가 기대하는 Core 물리를 제공할 수 있게 하고, 기본 웹과 일반 Fort의 Player1 검사 및 잘못된 길이·다른 물리 거부는 유지했다. Electron의 별도 메타 설치 장치가 State19·모드·권한·Player와 같은 캐시를 검사한다. 실제 Client 저장소와 Session 생성자에서 캐시·Template 보존과 반납, 다른 owner·반복 준비 및 잘못된 설정을 검사했다.

Node 26.13.0·22.23.5의 Electron 관련 각 **33/33**, 웹 관련 각 **23/23** 통과. 양쪽 lint·빌드, Electron 대응표·경계, 웹 대응표·분리·번들 일치 검사를 통과했다. 웹 번들은 6,157,545바이트다.

이 장치는 아직 실제 State19 분배기에 연결되지 않았다. 메타 World의 자연 진입·설치 전 표시/선택·HUD와 반납 이후 장치 수명 검증은 EL-9-17·20에 남는다. 실제 게임 창이나 다른 PC의 LAN은 이 단위에서 검증하지 않았다.
