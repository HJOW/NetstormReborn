# cpppj 전체 회귀 검사 — 2026-12-18

HJOW-Athlon에서 CP1480 제품을 대상으로 검사했다. 제품·테스트·검증 도구는 수정하지 않았다. 실패 원인 수정은 요청 범위에 포함하지 않았다.

- Release 전체 빌드 종료 0. Netstorm.exe SHA-256은 `772907fac5b8c6305863f253a2c2f00c50cb17ff4837217ad638e2f8d5cb1a2a`이다.
- CTest 주 실행 파일은 등록 5,465건이며 165.55초 뒤 `0xc0000409`로 종료했다. 전체 실행 완료 수와 정확한 종료 원인은 확인하지 못했다. 별도 `GumpInput_` 필터 9/9는 통과했다.
- CMake에 정의된 집중 실행 파일 131개 중 124개 통과, 7개 실패다. 실행 사례 합계 6,136건에는 대상 간 중복이 포함된다. 주 CTest와 합산하지 않는다.
- 실제 창 검사 13개 중 12개 통과했다. MCP·녹화/오디오·미션 중단·Guide·영어/한국어 멀티플레이어 취소·영어/한국어×세 화면비 최종 엔딩을 확인했다. 편집 검사에서 TEST01 제어를 찾지 못했다. 검사 프로세스는 종료 0, 자료 불변이었다.
- 모드 실제 창 검사 14/14, 구름 장치 검사 2/2, 도움말과 QuickJS 자체 검사 6/6 통과. 녹화는 오디오 비영 샘플을 확인했다.
- 배포 ZIP 생성 성공, 별도 검증은 실패했다. 2,137항목 중 원천 대조 1,614, 미대응 516, 바이트 불일치 0, 필수 누락·금지 항목 0이었다. 생성 항목과 런타임은 별도 집계다. 미대응은 모드 라이선스 등 `modding/v0` 508, 예제 4, 문서 2, LAN 1, 게임 이미지 1이다. 압축 해제본 MCP 실행은 종료 0으로 통과했다.

## 집중 검사 실패

| 실행 파일 | 사례 / 실패 체크 | 관측 |
| --- | --- | --- |
| netstorm_issue_commands_tests | 69 / 1 | ChatWindowClient_EnterActualPacketQueueRelayAndSharedLog에서 Client node의 실제 Source 경로 예외 |
| netstorm_world_generation_tests | 331 / 157 | AI 운반체·건설·초기 배치·전투·공유 수명 등 27사례 실패 |
| netstorm_guide_release_tests | 317 / 157 | 월드 생성 대상과 동일한 27사례 실패 |
| netstorm_pop_context_tests | 1,180 / 39 | Pop·사제·건설 데이터 등 19사례 실패 |
| netstorm_selection_key_input_tests | 75 / 2 | MessageGump_MissingSelectedBranchesStayExplicit의 unsupported·Text 조건 |
| netstorm_construction_owner_tests | 641 / 2 | ClientBalloon_NonFrameEventRequiresActualCarrierRuntime, rawRunePostPop_real_pop_construction_complete_and_304 |
| netstorm_mod_package_tests | 13 / 2 | ModPackage_TrustedSourcesMatchWebReference의 두 파일 바이트 비교. CRLF를 LF로 정규화한 비교는 동일했다. |

실패 체크 수와 실패 사례 수는 다르다. 대상별 전체 사례명과 수치는 [결과 JSON](cpp-regression-20261218-results.json), 원시 실패 로그·빌드·CTest·GUI·ZIP 검증은 [증거 압축파일](cpp-regression-20261218-evidence.zip)에 보존했다. 전체 실행 원시는 작업 폴더의 `extracted/cpp-regression-20261218`에도 있다.

## 실행 범위

`cmake --build cpppj/build --config Release --parallel 4 -- /p:UseMultiToolTask=true /p:MultiProcMaxCount=4 /p:EnforceProcessCountAcrossBuilds=true` 뒤 `ctest --test-dir cpppj/build -C Release --output-on-failure --timeout 900`을 실행했다. 집중 대상은 CMake의 FocusedTestMain 실행 파일을 순서대로 실행했다. GUI는 기존 MCP·편집·미션·엔딩·취소 도구를 사용했다. 사용자 데이터는 extracted 아래로 격리했다. 호스트 실행 예외를 적용했다.

자연 완주, 원본과의 수동 시청 비교, 별도 PC 간 물리 LAN, 사용자 직접 확인 항목은 수행하지 않았다. 엔딩은 기존 검사 도구의 격리된 동맹 입력으로 확인했다. 이전 빌드의 주 실행 파일에서 발생한 접근 위반은 최신 CTest 결과에 합산하지 않았다.
