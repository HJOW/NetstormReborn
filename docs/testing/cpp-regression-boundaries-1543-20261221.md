# CP1543 — Form/경로/커서/Core 검사 경계 교정

제품1529/11.01 유지. HJOW-Athlon에서 창 없는 검사만 실행했으며 원문 변경·재디컴파일는 없다(마지막 호스트 동일).

| 사례 | 실패 원인과 교정 | 유지한 검증 |
| --- | --- | --- |
| FortMetaLoad | 합성 TYPE에 실제 내용물 Form 생성자 메타데이터가 없어 거부됐다. 기존 MakeFormTypeInputs로 준비한다. | 내용9/65534, 부모/링크, stream6/7, 깊이3, 반납/UI, 무송신, RNG12345, foreign pool/잘린 입력 거부 |
| PathAnimation | 실제 최초 Pop의 송신 장치가 없었다. 관측기를 연결한다. | Unpop/Repop 순서, frame1/hash2/좌표/free수, 반복 Stop 링크. 최초 PATCH1송신, pf40 재등록 두 번/CD 무송신도 확인 |
| CampaignCursorClientEffects | 현재 구현된 record callback을 없다고 기대했다. 실제 recorder0 거부 진단을 검사한다. | 기존 poll 교체·원문 café·외부 효과·누락 장치 거부 |
| SessionPlayerCoreRefresh | 옛 가상80 오류 문구를 기대했다. 독립 Session의 실제 VT 거부 문구를 정확히 검사한다. | 기술0x11 선행 저장, Core+5=0, 소멸 전 실제 VT 복구 |

첫 빌드는 새 줄 주석이 닫는 괄호를 가려 실패했다. 복구 뒤 빌드0이며, 중간 Core 검사에서도 Native Client와 독립 Session의 진단 경로를 혼동해1체크가 실패했다. 실제 독립 분기(`RawCampaignSession::Impl::VirtualCount`)로 교정한 최종 결과는 모두 통과했다. 중간 실패 로그/소스도 로컬 근거에 보존한다.

- CP-REG-7 최초31 이름 전체 재실행: **28마감·UI3실패 유지**. substring filter 중 DissolvedAlliance는2사례를 실행하므로 실제32실행을 결과 JSON에 구별했다.
- 인접 FortMetaLoad5/5·path_animation5/5·커서1/1·Core3/3: **14/14**.
- 미수정 UI3의 실패 체크와 기존24통과는1542와 동일하다. 기본 CTest 전체 재집계는 아직 하지 않았다.
- 보호2,817파일·실제 사용자 폴더·이전 근거 ZIP/보존한 대용량6ZIP·제품 두 EXE 불변. 제품 소스/포맷 변경 없음.

[전후 결과·해시·실패 목록](cpp-regression-boundaries-1543-20261221-results.json). 원시 로그/사본은 `extracted/evidence/cpppj/cpp-regression-boundaries-1543-20261221-evidence.zip`에 보존하고 Git에는 텍스트만 기록한다. 다음1544는 그림 보충 자료/메타 목록/Present 계약3건이며 기존 보류·사용자 직접 확인 범위는 유지한다.
