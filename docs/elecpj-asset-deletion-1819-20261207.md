# E1819 장기 자산 삭제·수명·통지

2026-12-07. 중단된 미커밋 변경을 이어 `EL-9e1c3b3b2b1b3c2c2d1d4b` 기본 전체 자산 fallback과 `…d2` 자산 효과를 마감했다. 같은 장기 Pool·Graph·장부·현재 권한/TYPE와 실제 Client 장치를 사용하며, 83개 자산 VT의 전/후처리와 부모 통지, 실제 선택 해제·부분 실패를 C++ 공개 저장소 관측 118행과 대조했다. `ProcessFormDispatch` 전체/Host 최초 writer·Form 부모·Regular·현재 World·Client3장치와 Native 제품 활성화는 후속이다.

## 구현

`RawSurfaceStorage`가 Damageable 해방/전처리/후처리, Carrier·Bomb·Flyer·Balloon·Geyser·Fence·Ice·Dais/Altar·Priest·Player·Residence·Dude·섬/다리/noIsland의 고유 삭제 본문을 장기 보관한다. `bindDamageableDevices`·`bindRegionLifecycle`·`bindCarrierReplenishment`·`bindFenceAlliances`·`bindDaisFinish`·`bindPlayerRecords`는 실제 최초 장치를 결합하며, 현재 TYPE·권한·게임 모드·동맹·Player 기록은 소비 위치에서 다시 읽는다. 표면 파생 효과는 `bindSurfaceLifetimeRuntime`의 약한 대여에서 실제 전체 owner를 pin하고 정상/예외 모두 반납한다.

Native PATCH 진단 모드에서 현재 삭제 Runtime이 없으면 `destroyAsset`이 실제 자산 VT만 `virtualDestroy`와 장기 가상 효과로 전달한다. 자산 외 Form은 명시 오류로 남기며 다음 E1820의 실제 `ProcessFormDispatch`로 확장한다. 기존 typed 경로와 현재 삭제 Runtime이 살아 있는 경로는 원래 `resourceDevices.destroy`를 유지한다. 표면 수명은 `commonDeletion.hooks()`를 사용해 파생의 공통 부모 호출이 다시 파생 분배로 재진입하지 않게 연결했다.

벌룬 그림자와 펜스 후처리를 E1818의 `DefaultResourcePostPop`에 연결했다. 부모 통지는 현재 VT를 읽어 ret8 무효과, 즉시 가상 삭제, 선/레인/윈드 아비어리의 실제 부착 Process와 Host 갱신을 선택한다. 선 아비어리 NULL은 원문대로 Unpop·프레임27·Repop 뒤 실패하며, 윈드 Form은 실제 raw +60 WORD에서 읽는다. 비서버는 Host/난수/프로세스 필드 접근 전에 반환한다.

공유 `GameAuxState`에 현재 벌프·레인 워커·사제 보호막 TYPE, 피해 Regular 사건6699, Dude 경로 Process24의 DWORD5칸을 추가했다. 기존 PE 전수 검사에서 scalar99칸·TYPE59칸의 초기값과 일반 reset 보존을 확인했다. `RawCarrierPreDestroy.enableNativeBody`, `RawGeyserLifetime.enableNativeBody`, `RawDudeBehavior.postDestroyNative`, `RawPlayerWorld.preDestroyNative`, `RawWindAviaryProcess.flyerDiedIn`은 기존 typed 경로를 보존하며 장기 Native 본문만 공유한다. 간헐천의 기본 프레임은 최초 자산 사본 대신 현재 `types`를 읽고, Native 목록 제거는 signed count와 물리 슬롯을 사용한다.

## C++ 관측과 도구

게임 창을 열지 않는 독립 C++ probe를 기존 `netstorm.lib`에 연결했다. 라이브러리 SHA-256은 E1818과 같은 `044c3cbcecfc51ffc2df78d7d94dac28bc6092a7e8cb6338ebc041af9cfa9347`이며, 출처 소스·도구·실행 파일·Smacker DLL의 해시를 새 TSV 옆 JSON에 기록했다. 현재 cpppj의 추가 CP1450~1456 입력/메타 수정은 이 단위에 섞지 않았다.

새 fixture `elecpj/tests/fixtures/asset-deletion-cpp-20261207.tsv`의 118행은 실제83VT 삭제, 복합7행(종속 해방·피해/드롭·보충 예외·벌룬·펜스·다이스 완료 누락·연쇄 수명), 홈 통지5행, 누락/중복20행, 현재 선택/선택 해제 예외/간헐천 프레임과 음수 count3행이다. 반환값·예외 유무·효과 문자열 전체·슬롯 상태/삭제 깊이·목록·Player DWORD·Host 상태를 비교한다. 플랫폼별 예외 문구가 다른 경우 메시지 동일성으로 합산하지 않으며, 의도한 `clear boom`은 원문 문자열까지 비교한다. 하위 모듈의 원본 x86 fixture 회귀는 별도로 유지한다.

probe의 최초 복합 장면에서 월드 좌표를 받는 C++ `hash.Bucket`에 버킷 인덱스를 잘못 전달한 부분과 보충 대상 없는 장면을 교정했다. 최종 장면은 C++/JS 모두 같은 월드 좌표와 Allocate flags2를 사용하고, 실제 피해 예약·동맹 조회·다이스 완료 누락·Carrier 보충 예외에 도달한다. 이 작업에서 새로 만든 fixture만 갱신했으며 기존 fixture와 원본/CD 파일은 수정하지 않았다.

```powershell
cmake -S elecpj/tools/asset-deletion-oracle -B extracted/elecpj/asset-deletion-e1819 -A x64
cmake --build extracted/elecpj/asset-deletion-e1819 --config Release
node elecpj/tools/asset-deletion-oracle.mjs extracted/elecpj/asset-deletion-e1819/Release/asset-deletion-oracle.exe 새관측.tsv
node --test elecpj/tests/asset-deletion.test.mjs
```

오라클 도구는 `EXE 새TSV` 두 인수를 받고 기존 출력/메타데이터가 있으면 거부한다. `originals`는 읽기 전용 자산 경로이며, 실행 파일은 배포용 게임이 아닌 창 없는 검사 도구다. 빌드 산출물과 중간 로그는 Git 제외 `extracted/elecpj/asset-deletion-e1819/`에 둔다.

## 검증과 남은 경계

최초 정기 Electron 전체는 1,720개 중1,719개 통과·1개 실패(649.1990075초)였다. 실패는 E1818의 보조 검사가 새로 연결한 벌룬/펜스를 여전히 ‘본문 미연결’로 기대한 것이었다. 벌룬은 실제 Damageable 장치 누락을, 추가 Client 효과를 선택하지 않는 펜스 장면은 정상 완료를 기대하도록 검사만 갱신했다. 기존 CPP fixture는 바꾸지 않았고 관련4파일 104/104(3.4446561초)를 재확인한 뒤 전체를 다시 실행했다. 실패 실행은 정기 통과로 합산하지 않는다.

최종 결과:

- 집중 Node26 v26.13.0: 96/96, 1.4477411초. Node22 v22.23.5: 96/96, 1.8937138초.
- 웹 관련18파일: 106/106, 10.1423438초. 세션/공유 경계 추가7파일: 59/59, 72.1220548초.
- 정기 Electron 전체: 1,720/1,720, 622.1043654초. 실패·취소·미실행·todo0. 다음 Electron 정기는 E1822, 웹 Node26/Node22 정기는 기존 E1820/E1824다.
- 양쪽 lint와 빌드 통과. 웹 번들 6,003,845바이트, Electron 렌더러 6,932,810바이트 및 세 host 번들 생성 성공.
- 웹 대응표1,160행 오류0·대상 partial/todo0, Electron226행 원천 일치. CPP 입력/메타 후속9행은 기존 별도 작업에 남겼다. 경계57파일·직접 throw29곳/15파일, 번들 신선도·모듈 경계 검사와 `git diff --check` 통과.
- 새 TSV SHA-256 `f16f55d118d4f1cc6353327ce3af3e519910ac3cf0d0d38e4cdd15d8055faaca`, 118행. 최종 출처 54개와 EXE/DLL 해시는 동봉 JSON에 있다.

TSV의 빈 마지막 열은 `-`로 명시해 후행 탭을 없앴다. 표기 변환 전후118행의 필드 의미가 같음을 확인하고 최종 관측으로 집중 Node26/Node22 각96개를 재확인했다. 게임 소스와 기존 fixture의 내용은 이 표기 정리로 바뀌지 않았다.

최종 표면 낙하 연결은 C++과 같은 `scheduleBridgeFallChecked`로 현재 TYPE/checking 진단을 보존했고, 최종 소스에서 집중 Node26/Node22를 재확인했다. 공유 소스/기존 fixture 검사는 위 웹 관련 검사와 Electron 전체 범위를 구분한다.

이 단위는 실제 게임 창이나 두 앱 LAN 전투를 실행하지 않았다. 실제 제품 최초 설치/두 Ready·Start·메타/복구는 기존 후속 체크를 유지한다. 다음 단위는 E1820 공유 `ProcessFormDispatch`와 정기 웹 Node26 전체 검사이며, 이번 요청 범위에서는 착수하지 않는다.
