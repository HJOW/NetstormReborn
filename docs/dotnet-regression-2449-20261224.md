# DN 2.449 — dotnetpj Release 빌드와 전체 회귀(2026-12-24)

사용자 요청으로 2.448 제품을 HJOW-X3D에서 컴파일하고 전체 시험을 실행했다. **빌드는 성공했지만 전체 회귀는 4건 실패했다.** 실패 네 건은 분리 재실행에서도 재현됐다. 이번 작업에서는 제품 코드와 시험 코드를 수정하지 않았다.

## 환경·빌드

- 호스트: `HJOW-X3D`, Windows x64, .NET SDK 11.0.101, 대상 `net10.0`
- 시작 커밋: `46116efce8fd07b36465ec8b8cbaf08f5c77cf64`
- 명령: `dotnet build dotnetpj/Netstorm.sln -c Release`
- 결과: 종료0, 오류0, 경고139. 로그는 `extracted/dotnet-2449-build.log`다.

## 전체 회귀

인계에 적힌 Git Bash 백그라운드 명령으로 실행했다:

```text
dotnet test dotnetpj/Netstorm.sln -c Release --artifacts-path extracted/dotnet-2449-full-artifacts -m:1 -p:UseSharedCompilation=false --logger "trx;LogFilePrefix=dotnet-2449-full"
```

프로젝트별 TRX 결과는 다음과 같다.

| 프로젝트 | 전체 | 실행 | 통과 | 실패 | 미실행 |
| --- | ---: | ---: | ---: | ---: | ---: |
| Assets | 400 | 400 | 400 | 0 | 0 |
| Upscale | 13 | 13 | 13 | 0 | 0 |
| Core | 4,921 | 4,921 | 4,918 | 3 | 0 |
| Client | 6,088 | 6,086 | 6,085 | 1 | 2 |
| **합계** | **11,422** | **11,420** | **11,416** | **4** | **2** |

미실행 두 건은 `HostMissionAudioHardwareTests.RealMutedMusicOwnerReopensWithDisabledEffectsAndReleasesAllNativeResources`와 `WindowsSoundHardwareTests.MutedNativeDeviceLoadsDuplicatesAndRestoresAfterReinitialize`다.

실패한 사례는 모두 `Assert.True()`가 false를 반환했다.

- `LocalUdpLanTransportTests.BroadcastReachesWildcardListenerOnEphemeralPort` — `LocalUdpLanTransportTests.cs:34`
- `LocalUdpLanTransportTests.WildcardReceivesFromHostAddressAndLoopback` — `LocalUdpLanTransportTests.cs:21`
- `LocalUdpRegistryTests.BroadcastUsesMutatedPacketFromSharedObserver` — `LocalUdpRegistryTests.cs:177`
- `ClientNativeMetaTransportGameTests.GameOwnsAndPublishesSameActualMetaTransport` — `ClientNativeMetaTransportGameTests.cs:129`

## 분리 재실행

- Core UDP 세 사례를 단독 필터로 실행: 3/3 실패, 프로세스 종료1.
- Client 메타 전송 사례를 단독 필터로 실행: 1/1 실패, 프로세스 종료1.

따라서 이번 실행에서 네 실패를 일시적인 한 번의 회귀로 보지 않았다. 소켓/전송 계열 사례에서 발생했지만, 이 결과만으로 원인을 네트워크 어댑터·제품 코드 등 특정 영역으로 단정하지 않는다.

전체 백그라운드 래퍼는 dotnet 프로세스의 최종 종료 코드를 전달하지 않았다. 실패 판정은 프로젝트별 TRX의 실제 검사 결과와 위 분리 실행의 종료1에 근거한다. 전체 TRX와 재실행 TRX는 `extracted/dotnet-2449-full-artifacts/evidence/trx/`에, TRX 집계 요약은 `extracted/dotnet-2449-full.log`에 보존했다. `NETSTORM_USER_DATA`는 설정되지 않았으며 테스트 격리는 DN-ISO-1의 시험 하네스 규칙에 따른다. 실제 게임 창이나 플레이는 실행하지 않았다.

마지막으로 확정된 전체 통과는 2.447의 11,418건·실패0이다. 이번 2.449 결과는 실패4로 기록하며 전체 통과 기준으로 취급하지 않는다.
