# E1684 — 실제 원격 printf와 고정 세션 생성

E1683의 선택 서식 장치를 `remote-command-format.js`의 실제 `formatRootRemotePrintf`로 구현하고 `createRootRemoteCommandSession`에서 한 번 고정한다. E1685의 네 실제 세션도 이 생성 함수를 사용한다. `RemoteCommandSession.cpp` 기준은 `2817e527d60046a4da92fff536c4040d6e636c42`다. C++ 가변 인자/원시 포인터 대신 JS의 좁은 raw BYTE·명시 정수/BigInt·double 인자를 쓰는 플랫폼 적응이다.

CString/UTF-8는 raw BYTE로 보관하고 정수 hh/h/long32/long long·uintptr64·기수·정밀도/가변 폭·부호/접두·좌우/0 채움을 적용한다. float는 IEEE64를 BigInt 유리수로 바꿔 정확한 동률 짝수 반올림 한 번으로 f/e/g/a를 만든다. signed0/NaN/Inf·지수 캐리/표현 선택·hex leading2/subnormal·최소 십진 두 자리 지수도 보존한다. 포인터는 MSVC의16자리 대문자/0플래그 무시다. 1024BYTE 지역/NUL과 Print의 첫NUL 절삭을 구분한다.

```powershell
cmake -S elecpj/tools/native-root-remote-printf-oracle -B elecpj/out/e1684-native-remote-printf -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1684-native-remote-printf --config Release
node elecpj/tools/root-remote-printf-oracle.mjs
node --test elecpj/tests/root-remote-printf.test.mjs
```

실제 CPP Printf/CRT24복합서식과 IEEE 경계20값×13서식260개의 전체 실제 출력/길이/실패가 일치했다. 출력 기대값은 JS 계산 결과가 아닌 CPP stdout이다. 소스/도구/EXE/라이브러리/출력 SHA-256과 출처는 `elecpj/tests/fixtures/root-remote-printf-cpp-20261204.{tsv,json}`다. 집중2/2(2.779초), 도구 무경고/오류0이다. lint의 미사용 초기 대입 한 곳을 제거했고 최종 lint를 통과했다. E1681~1685 고정본 Electron 전체682/682(611.6676009초)·정기 웹 E1684 Node26 7,143/7,143(898.1468308초), 각 실패·취소·미실행0을 통과했다. E1686 이후 본문/검사는 이 전체에 미포함이다.

현재 Root 제품에는 Printf를 호출하는 handler가 없으며 기본 관리 서버도 비활성이다. API 적응 범위는 좁은 문자열/정수/실수/명시 uintptr와 C locale ASCII wide 변환이다. C 원시 포인터 쓰기 `%n`·미정의 인자/서식은 JS에서 명시 오류로 처리한다. 임의 formatter/빈 성공으로 연결을 대신하지 않는다. 게임/GUI/외부 서버·웹 소스/번들은 변경하지 않았다. Git 제외 근거는 `elecpj/out/e1684-cpp-{configure,build,collect}.log`·`e1684-focused.log`다.
