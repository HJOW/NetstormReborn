# 1533 — 원본 대상색 변환과 생산 설정의 검사 기대 교정

2026-12-21 HJOW-Athlon, 마지막 디컴파일 PC도 HJOW-Athlon이다. **CP-REG-2의 기존 실패10사례를 옛 픽셀 기대/설정 장치 누락으로 판정·교정했다.** 제품1529/11.01과 패킷·저장 형식은 유지한다. [전후 결과와 남은 이름](cpp-draw-expectations-1533-20261221-results.json)

## 근거와 변경

[678의 원본 관측과 정정](../exe/cpp-translated-shadow-20261101.md)에서 `004dab90→0040351d`는 SHP를 마스크로 삼아 그 아래 **현재 대상색**을 변환한다고 확정했다. 소유자 표의 소스색 치환과는 다르다. 제품은 이미 이 동작인데, 남은 표시 검사들은 Shadow·Dead·Abstract에서 소스색을 변환하는 옛 기대를 사용했다. 워크샾의57차이도19종×(소유자1의 Dead/Abstract와 소유자8의 Dead)로 이 분기와 일치했다.

단위 배율의 기대 계산은 제품 `DrawTranslatedVfxImage`를 호출하지 않고 불투명·비255 마스크와 clip을 직접 순회해 배경색을 변환한다. 원본의 한 행 생략도 보존한다. 이 기대 계산 자체를 기존 동결 fixture의 단위 배율104표면과 직접 대조하는 새1사례를 추가했고 모두 일치했다. fixture는 재생성하지 않았으며 SHA-256 `b5f6c7ca482be3d6ccd44f862aa7f4000fcd70a293d2086aab7e55d66564b49b` 그대로다.

본체·그림자·마나/에너지·추가 그림의 **전체 버퍼 비교**, clip·padding·프레임·소유자·상태 검증은 유지한다. 소유자 색 변환은 기존 소스 치환을 사용한다. 그림자 양성은 배경199와 실제 변경 픽셀 검증을 사용해 빈 출력으로 통과하지 않게 했다. NaturalWorkshopPlacement의 Session/UI는 같은 현재 `productTimers`를 읽고 `getTeleportTechFree`는0을 반환한다. 예상하지 않은 설정 키는 예외로 남긴다. 기존 생산/예산·실제 프레임·에너지·자연 소진 단언도 유지한다.

## 검증과 사용법

직전1532 커밋의 동일 작업 트리에서 완료한13실패/142체크를 수정 전 기준으로 사용했다(이번 단위에서 수정 전 검사를 반복 실행한 값이 아니다). 수정 후 같은13사례는10통과·3실패/3체크다. 새 기대 계산1사례도 통과했다. 원본296표면·일반 배율·Sprite/색표·정렬·수집 등을 포함한 `netstorm_translated_pixels_tests`는 현재46사례/실패0으로 완료했다.

| 공식 집중 대상 | 현재 전체 결과 | 종료 코드 |
| --- | --- | --- |
| `netstorm_guide_release_tests` | 319사례: 316통과·3실패·3실패체크 | 1 |
| `netstorm_world_generation_tests` | 333사례: 330통과·3실패·3실패체크 | 1 |

새1사례로 등록 수가 각각1늘었다. 두 전체의 실패 이름은 같은 전진 배치·다이스 저장 입력·윈드 타워 mutable Chat3개다. 최초 CP-REG-2의27사례 중24마감·3남음이며, 집중 전체는 계속 실패다. 1514 기본 CTest 전체5,484사례·77실패/237체크는 이번에 재집계하지 않았다.

```powershell
cmake --build cpppj/build --config Release --target netstorm_world_generation_tests netstorm_guide_release_tests netstorm_translated_pixels_tests --parallel 4
cpppj/build/bin/Release/netstorm_world_generation_tests.exe --filter CampaignTranslatedMask
cpppj/build/bin/Release/netstorm_translated_pixels_tests.exe
cpppj/build/bin/Release/netstorm_world_generation_tests.exe
cpppj/build/bin/Release/netstorm_guide_release_tests.exe
```

기존 배포 제외 콘솔 대상의 `--list`는 등록 목록, `--filter <부분 이름>`은 선택 실행이다. 창 없는 부품 검사와 격리 NETSTORM_USER_DATA를 사용했다. 실제 GUI·TCP 상대·자연 플레이 공격/포획/희생/승리나 다른 판본 검증을 추가하지 않았다. AI 비용/생산 보류도 유지한다.

최초 빌드는 기대 helper의 `span.at` 사용 오류로 실패해 명시 범위 검사와 `[]`로 교정했다. 첫 수집기는 옛1531의15이름을 읽어 실행 전 개수 단언에서 중단됐고1532의13이름으로 교정했다. 전체 두 대상 완료 전 실행한 후처리도 중단됐다. 이 도구 오류들을 원시에 보존했으며 최종 두 대상 완료 후 검증·장부 생성을 수행했다.

보호2,817파일·실제 사용자 저장 폴더·이관 ZIP6개·직전1532 근거·제품 해시가 불변이다. 원시33항목은 Git 제외 `extracted/evidence/cpppj/cpp-draw-expectations-1533-20261221-evidence.zip`(70,476바이트, SHA-256 `f106433b9037cca7ccc6da5952d9ac7dbefcacf3f2a469b519f319020ec7426f`)에 보존한다. Git에는 검사 소스와 텍스트만 반영한다.

다음은 나머지3사례다. CP-REG-3/7·공통 번역·최종 ZIP과 기존 보류·사용자 확인도 남는다.
