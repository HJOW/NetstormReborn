# CP1448 Surrounded 영역 읽기 관문

Electron E1774의 실제 CPP 대조에서 `Login::SurroundedCentral`이 고정 `\D\SURROUNDED.FORT`를 읽은 뒤 배치 전에 실패함을 확인했다. `BuildSurroundedCentral`은 Territory 읽기/진단만 연결해 `RawFortWorldLoad`를 생성했지만, 생성자는 전체 Fort의 Objects·Money·Badges·Technology·Graph 등의 child까지 요구해 `std::invalid_argument`를 냈다. 수집한16사례 중 일반 성공 조건도 같은 관문에서 끝났다. 교정 전 전체 관측은 `elecpj/out/e1774-before-cpp-fix.jsonl.gz`와 출처 JSON에 보존한다.

영역 읽기 몸체를 `ReadFortWorldTerritory`로 분리했다. 이 함수는 해당 판본의 실제 Template/stream/진단과 CD loadingDepth 장치만 요구한다. 기존 전체 Fort 생성자의 필수 child 검사는 유지하며, 기존 `RawFortWorldLoad::ReadTerritory`와 Surrounded가 같은 읽기 함수를 사용한다. 새 코드가 전체 Fort 후처리나 성공값을 보충하지 않는다.

120BYTE 복사·현재 position/end·보고 뒤 계속하는 두 진단·CD 깊이 증감 순서는 그대로다. 짧은 물리는 출력/position을 바꾸기 전에 거부한다. 새 검사는 실제 비영 위치·미설치 Template 진단·끝 초과 진단·두 판본의 깊이와 부분 실패를 대조한다. 기존534개 원본 입력과 전체 child 누락/다른 Pool·짧은 Territory 검사는 계속 적용한다.

Release 제품/집중 검사 빌드가 성공했다. `netstorm_file_tests --filter FortWorldLoad`3/3(원본534입력·기존 오류 관문·새 독립 reader), `--filter CanonConsumers_FortLoader`1/1이 실패 검사0으로 통과했다. 수정된 실제 Login의 layout2 전체16사례를 다시 수집했고 Electron의 전체 BYTE/난수/부분 실패 대조와 등록72h 집중20/20(20.5821792초)이 일치했다. 새 원문130,053,664BYTE·gzip4,029,441BYTE의 해시/출처는 E1774 fixture JSON에 있다. 단위 마감의 Electron 전체·제품 Start는 WB 단계에서 이어 검증한다.

제품 `Netstorm.exe` SHA-256은 `e273c18f6d7af1277f79d0a8fbdf38b81fbe19b39e6b7bfdb1b4d2cd10774132`, 같이 재링크한 `R.exe`는 `23f1c91b8a5514cb7172e28b1e37ba5d9b963e483ef70fbe1bef9b4cff5c578b`다. LAN/UDP 코드는 바꾸지 않았으며 실제 서버/GUI 근거는 CP1447을 유지한다. 이번 실행은 창 없는 집중 검사/관측기뿐이다. 로그는 `elecpj/out/e1774-cpp-{product-build,territory-tests,canon-tests,game-build,rebuild,collect-final}.log`다.

작업/마지막 디컴파일 PC는 **HJOW-Athlon**이며 `extracted/refined/` 존재를 확인했다. 원문 수정·재디컴파일, 원본/CD 쓰기, 게임 GUI/실제 플레이는 없다. 기존 ZIP1431은 갱신하지 않는다.
