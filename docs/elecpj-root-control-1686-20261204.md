# E1686 — Root 인사와 LAN 공지

`RootControl.cpp`의 인사·검색·공지와 패킷 등록을 `root-control.js`에 이식했다. 근거 커밋은 `27e5a762cd22f787e7860f5a05d05918da3dbebc`다. 현재 번호표와 실제 송신자를 확인하고, 인사 응답 10.71/Flush와 비Root 대기 연결 반납·일반 종료, Root 검색의 공지 전환을 보존했다. 같은 12BYTE 공지 패킷으로 현재 UDP/IPX 번호를 순서대로 읽고 목적지마다 세 번 보낸다. 실제 IPX 장치는 후속 지원 대상이며 IPv4로 바꾸어 성공시키지 않는다.

```powershell
cmake -S elecpj/tools/native-root-control-oracle -B elecpj/out/e1686-native-control -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1686-native-control --config Release
node elecpj/tools/root-control-oracle.mjs
node --test elecpj/tests/root-control.test.mjs
```

실제 CPP24사례의 전체 번호표/상태·입력·이벤트·실제 TCP2peer/EOF·UDP 세 번과 일치했다. 현재 sender 변경·종료 관문·잘린 입력·UDP 전송 후 잘못된 IPX 번호·송신 중 가변 패킷도 대조했다. 집중4/4(1.488초), 도구 무경고/오류0이다. 미선택 진단은 임의 handler로 채우지 않고 선택 시 명시 오류이며 실제 고정 표는 E1687이다.

E1686~1687 고정본의 연관17/17(2.047초)·lint·Electron 전체691/691(635.2696692초)이 통과했다. 실패·취소·미실행0이며 두 단위가 같은 전체 실행을 공유한다. 이 전체에는 E1687 진단/소켓 포트0 수정도 포함하고 Lifecycle 후속 검사는 포함하지 않는다. 최종 앱 owner는 EL-9a1e3이다.

fixture `elecpj/tests/fixtures/root-control-cpp-20261204.{tsv,json}`에 소스·probe·EXE·라이브러리·출력 SHA-256을 기록했다. 출력 SHA는 `3092af7fe464ea775511f69fa20d9eab6a5c6fb18f06457045b1f3ff8ff4a513`이다. Git 제외 근거는 `elecpj/out/e1686-cpp-{configure,build,collect}.log`, `e1686-focused.log`, `e1686-1687-{focused,lint,electron-full}.log`다. 게임/GUI·외부 서버·웹 소스/번들은 변경하지 않았다.
