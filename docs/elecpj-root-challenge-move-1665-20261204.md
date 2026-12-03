# E1665 — CCh 참가자 이동·전투 입장

EL-9a4d2b2의 `ChallengeMove.cpp`(`dcce0d0a174c8af97998dd0f26c8b3d5a860685c`)를 `elecpj/src/root/challenge-move.js`로 옮겼다. 오류25h·현재 pirate 수/master 조회·이동 부모를 같은 runtime·CCh·공유22h·현재 옵션·실제 송신에 연결한다. 폐기 외부 클라이언트 검증은 실행하지 않고 버전 안내의 기본값은 현재11.01 로컬 빌드 문구다.

목적 전투/자리·현재 valid·역순16개 금지 subscriber·빈칸/현재 자리·버전 관문을 통과하기 전에는 기존 소속을 지우지 않는다. 오류 응답은 실제 host allocator 입력을 받은25h의 미작성4/5BYTE를 보존하며 상태WORD만 쓴다. source가 사용하지 않는 pirate 집계 반환값으로 입장을 거부하지 않는다.

기존 명단 제거→현재 버전/master→자기 소속/flags→좌표 복사→현재 공유22h 방송 순서를 보존했다. 제거 뒤 각 하위 callback이 바꾼 현재 소속을 다시 읽는다. 목적지0은 좌표8BYTE를 raw로 복사한다. 정리 중 요청이 비영으로 바뀌어 원문 목적 포인터가 없는 경우는 앞선 정리를 남기고 명시 오류로 끝낸다. 새 입장 뒤에는 현재8명의 변경·현재 보관BYTE 길이의 옵션만 새 참가자에게 차례로 보낸다. 옵션 조회68h의 고정160BYTE와 구별한다.

```powershell
cmake -S elecpj/tools/native-root-move-oracle -B elecpj/out/e1665-native-move-final -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1665-native-move-final --config Release
node elecpj/tools/root-challenge-move-oracle.mjs
node --test elecpj/tests/root-challenge-move.test.mjs
```

실제 CPP receiver18사례의 전체 CCh·5000BYTE scratch·입력·로그가 무정규화로 일치했다. 새/기존/같은 전투·거부 분기·빈 전투 버전 예외·BADDIAG·공유 입력 별칭을 포함한다. fixture/메타데이터는 `elecpj/tests/fixtures/root-challenge-move-cpp-20261204.*`이며 소스·도구·EXE·라이브러리·fixture SHA-256을 기록했다. 게임·GUI·소켓을 열지 않은 CPP 관측이며 원본 x86 실행 동일성으로 세지 않는다.

집중6/6(1.190초)·lint를 통과했다. 추가로 실제25h/22h 순서와 소속 보존·선택 allocator 실패·현재 인자/await 순서·NULL 목적지 실패 접두·방송 뒤 현재 명단/옵션·외부 검증 없이 pirate 집계/master 진단 복귀를 검사했다. E1666 변경 뒤 통합35/35에서도 CPP18사례를 다시 통과했다. 최종 E1665~1668 고정본 Electron **614/614**(436.416초), 실패·취소·미실행0을 통과했다. 동일 전체 실행을 단위별 횟수로 합산하지 않는다.

Git 제외 근거는 `elecpj/out/e1665-cpp-configure.log`·`e1665-cpp-build.log`·`e1665-focused.log`·`e1665-lint.log`·`e1666-integration.log`다. 웹 소스/번들은 변경하지 않았다. 최종 서버 owner/LAN 전투 완료로 세지 않는다.
