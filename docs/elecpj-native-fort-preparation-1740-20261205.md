# E1740 — 현재 Client의 FortDescend 준비

EL-9c3b3을 구현했다. `NativeFortPreparation.cpp`(`93d891ac8`)의 PrepareNativeFortDescend와 읽기/쓰기·섬/Chunk 갱신 본문을 옮기고 자연 Client의 `prepareFortDescend(territory, snapshot)`에 연결했다. 이 CPP API와 같이 마지막 동기 snapshot은 caller가 제공한다. 별도 `NativeFortSnapshot.cpp`의 전체 저장 어댑터와 메뉴/메타의 실제 Descend 소비자는 해당 후속 단위에 남는다.

## 현재 값과 부분 효과

현재 Template9의 read-only DWORD가 비영이면29번 경고를 기록하고 계속한다. 현재 Fort 모드·invalidTerritory 진단도 복귀형이다. 이후 같은 BattleTerritory DWORD에 인자를 쓴 뒤 현재 templateOwner의 Territory를120BYTE 읽는다. manager 진단 뒤 고정 슬롯의 현재 manager/선택 stream을 읽고, 실제120BYTE가 부족하면 cursor/지도 쓰기 전에 실패한다. 읽기가 끝난 뒤 pos/end signed 진단을 호출한다.

지역0~19의 둘째 BYTE에 bit4를 세우고 값 인자6BYTE를 고정한다. 현재 섬 표의 signed count와 중립/현재 소유자·signed 지역을 사용해 첫 일치를 찾는다. 없는 섬127도 별도 성공값으로 바꾸지 않는다. 존재 진단 후 첫 Chunk selector를 높이 조건보다 먼저 호출한다. mode/좌표 진단의 정상 복귀 뒤 기존 clamp selector를 사용하고 행 우선으로 현재 폭/높이를 다시 읽으며 같은 섬의 기록6BYTE만 바꾼다.

이후 실제 Gump Input Route에 `0x02000003, 0, 0, includeHidden=true`를 보내 생산 갱신을 요청한다. 그 호출이 현재 owner를 바꿀 수 있으므로 다시 조회한 owner에 공유 Create/현재 stream/일반 Write120을 실행한다. 마지막에만 현재 owner와 snapshot callback을 요구한다. 누락·실패를 앞에서 검사하거나 앞선 지도/쓰기 효과를 되돌리지 않는다. 새 World/Session·loaded/Meta 자격·이름 검증·next19·네트워크 요청을 추가하지 않았다.

Client facade는 CPP의 `islands.records` 형태로 JS 장기 섬 BYTE 표를 직접 빌린다. 실제 앱 연결 검사에서 원시 Uint8Array와 C++ 래퍼의 차이를 발견해 이 경계를 수정했고, 같은 배열 정체성도 검사한다. 지도/섬·Player·LocalState·Template는 새 사본을 만들지 않는다.

## 실제 CPP 관측

제품 NativeFortPreparation.cpp를 직접 컴파일하고 기존 CPP 라이브러리의 실제 Client·CampaignTemplateStorage·RawSurfaceStorage·RawButtonControls를 사용했다. Client는 생성/반납만 하며 Run·창·화면·게임·음향을 실행하지 않는다. 초기 surface가 없는 비const Client의 공개 순수 조회가 빌린 shared_ptr 필드에 검사 입력 저장소만 설치했다. private 오프셋이나 제품 소스를 바꾸지 않는다. 선택 본문은 TYPE를 읽지 않으므로 TYPE/프레임/shape가 빈 실제 저장소와 실제 Template/3×2 지도를 입력한다.

CPP의 실제 RawButtonControls는 빈 등록표의 Route를 그대로 실행한다. 준비된 Gump의 실제 사건 전달은 별도 자연 앱 검사에서 확인한다. snapshot callback은 최종 호출·현재 owner·실패 위치만 관측한다. 전체 NativeFortSnapshot을 실행한 것으로 세지 않는다.

23사례/322행의 전체180BYTE 헤더·3204BYTE 섬 기록·여섯 Chunk의 섬/record6BYTE·두 Territory의 존재/cursor/end/전체 bytes·현재 전역·반환6BYTE·경고와 파일/줄을 포함한 진단 trace를 대조한다. 정상/마지막 지역·read-only·Fort 모드0·지역-1/20/127·owner9·manager0·짧은 Territory·end 진단/owner 교체·진단 실패·없는 섬·음수/과대 count·mode0/진단 복구·쓰기 manager0·snapshot 누락/실패/owner 변경을 포함한다. 진단 당시 실제 로그 버퍼도 trace에 기록하므로 경고의 선행 여부가 남는다.

```powershell
cmake -S elecpj/tools/native-fort-preparation-oracle -B elecpj/out/e1740-native-fort -G "Visual Studio 18 2026" -A x64
cmake --build elecpj/out/e1740-native-fort --config Release
node elecpj/tools/native-fort-preparation-oracle.mjs elecpj/out/e1740-native-fort/Release/native-fort-preparation-oracle.exe 새TSV
```

실제 Client의 링크 의존성 때문에 기존 NetstormSmacker.dll을 관측 EXE 옆에 복사한다. 재생은 호출하지 않는다. fixture는 `elecpj/tests/fixtures/native-fort-preparation-cpp-20261205.tsv`와 `.tsv.json`, SHA-256은 `fe398d57845b1de59ae07de1508beb7926aa3739ed066ff1e2f087dffe98c011`이다. 줄바꿈을 LF로 맞춘 전체 stdout 해시·실제 콘솔 경고·직접 본문/입력/빌드·라이브러리·EXE·DLL 해시를 기록했다. CPP 프로브의 첫 auto 다중 선언 형식 오류는 별도 선언으로 고쳤고 최종 빌드는 경고/오류0이다. 원본/CD·CPP 제품 소스·기존 fixture는 수정하지 않았다.

## 자연 Client와 검사

실제 일반 Fort 공통 준비를 수행한 World 없는 앱에서 같은 Template와 지도로 API를 호출했다. 실제 Gump Route를 그대로 위임하며 사건 인자를 관측했고 snapshot은 지도/쓰기 뒤에서만 선택된다. Raw State의 old/phase/immediate/current/next 전체 배열은 보존되고 새 World도 생기지 않는다. snapshot 누락은 앞선 Route/쓰기 뒤 실패하며 최종 Client 반납 뒤 API를 거부한다.

CPP 집중2/2(0.352093초), 자연 Client를 포함한 최종 집중3/3(3.927585초), Node22 집중2/2(0.494410초), 최종 lint를 통과했다. 생산 Route가 owner를 바꿀 때 새 owner로 쓰고 그 뒤 snapshot을 선택하는 검사도 포함한다. Electron renderer/host 빌드는 각각72.554/11.889초에 성공했다. 실제 Client·메타·편집 공통 준비/CS 관련59/59(16.549887초), 정기 웹 Node26 v26.13.0 전체7,171/7,171(636.182315초)도 통과했다. 실패·취소·미실행·todo는0이며 웹 신선도/분리도 전체 검사에 포함된다. 빌드·host 번들 소비 검사·무거운 전체 검사를 순차로 수행했다. 다음 웹 전체는 E1744 Node26→Node22다.

대응표211행은 port96/adapt25/partial5/todo72/skip12/-1, 경계57파일/직접 throw29곳·15파일이다. 공유 웹 소스/번들은 바꾸지 않았다. 이번 단위는 실제 게임 창·공격/포획/희생/승리 시험을 실행하지 않는다. 다음 Electron 전체는 E1741, 웹 Node26→Node22는 E1744다. 메뉴/로비·메타19/28~33·투영/표시·전체 Native 저장·두 창 재송신/만료는 미완료다.

수집 CPP 프로브는 UTF-8/CRLF였으므로 해당 파일의 checkout 규칙을 `eol=crlf`로 맞췄다. 수집/현재 소스 SHA-256은 `1c1fa57c5d9ddf4f1a27028e5663c5765eaa62bda76cf462e75c45f025292db9`, Git 내부 LF 소스는 `5c4d9affdd9b98d9c91b69253886ee77e81df53743915b6e2000e6cd87d65b43`이며 CRLF 복원 후 수집 해시와 정확히 일치한다. 기존 `eol=lf`는 다음 checkout에서 수집 출처 해시를 재현하지 못하므로 후속 커밋에서 보정했다. 이 검사는 줄바꿈 정책과 해시를 확인하며 게임 실행 결과를 다시 세지 않는다.

Git 제외 로그는 `elecpj/out/e1740-{cpp-configure,cpp-build,cpp-raw,focused,natural-client,node22,lint,build,related}.log`와 `webpj/extracted/e1740-node26-full.log`다.
