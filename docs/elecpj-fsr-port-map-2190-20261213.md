# Electron FSR 대응표 두 행 판정 (EL-6a4, E2190)

2026-12-13 webpj·elecpj 인계 문서 정리(`68b4b6409`)에서 찾은 누락을 사용자 요청으로 고쳤다. FSR 1.0이 E2123에서 Electron 제품 기본 확대 장치로 연결된 뒤에도 `elecpj/PORT_MAP.tsv`의 두 행이 갱신되지 않았다. `FsrConstants.cpp`는 todo·elec 칸 빈 칸·"구현 대기"였고, `GpuPresenter.cpp`는 E2091 메모("D3D/FSR 1.0 동등성·고해상도는 EL-6에 남는다")에 머물러 있었다. `npm --prefix elecpj run port-map`(`--check`)은 원천(웹 대응표의 제외 행·root 묶음)과 행 목록이 일치하는지만 보므로 이 낡음을 잡지 못했다.

제품 소스·번들은 바꾸지 않았고 게임·창 실행도 없다. 대조 기준은 cpppj `FsrConstants.cpp/.h`(마지막 변경 `909e2363d`), `GpuPresenter.cpp/.h`(마지막 변경 `8e24aa528`)이며 두 행의 base를 이 커밋의 40자 SHA로 적었다.

## 판정

| cpppj | Electron 대응 | 판정 |
| --- | --- | --- |
| `ComputeFsrEasuConstants` — 공식 `FsrEasuCon` CPU 경로, 뷰포트=입력 전체, 출력 크기 | `fsr-upscaler.js` 확대 셰이더가 같은 AMD 헤더의 GPU 경로 `FsrEasuCon(a,b,c,d,입력폭,입력높이,입력폭,입력높이,출력폭,출력높이)`을 호출 | 적응(같은 공식·같은 인자, 계산 위치만 셰이더) |
| `ComputeFsrRcasConstants(0.2)` — `GpuPresentOptions` 기본 선명도 0.2 | 선명화 셰이더의 `FsrRcasCon(c,0.2)` | 적응 |
| 양수 크기가 아니면 `invalid_argument` | `render`가 정수·1 이상·출력이 입력 이상인지 검사해 오류 | 적응(축소 출력은 받지 않음) |
| 서드파티 헤더 `ffx_a.h`·`ffx_fsr1.h` 포함 | `tools/generate-fsr-sources.mjs`가 원문과 저작권 고지를 담은 `fsr-headers.generated.js` 생성(E2117) | 적응 |
| `GpuPresenter::Create`/`Probe` — D3D11 장치·스왑 체인, 실패 시 GDI 유지 | `adaptive-output.js`의 `probe()`가 메뉴 요청 때만 WebGL2와 셰이더를 만들고 실패 장치는 재시도하지 않으며, 미지원·오류는 기존 Canvas 표시를 유지 | 적응 |
| `PSEasu`·`PSRcas` 두 패스와 중간 대상 | `FsrUpscaler.render`의 확대→선명화 두 패스와 중간 텍스처, E2123부터 제품 기본 장치(`upscale-controller.js`가 `createFsrUpscaler` 사용) | 적응 |
| `PSDecode` 8비트 팔레트 GPU 해독 | 웹 표시기가 이미 RGBA Canvas를 넘김 | 불필요 |
| WARP 소프트웨어 장치·`AdapterName`·`ReadBack` | 대응 없음(브라우저 GPU 경로, 제품은 어댑터 이름을 노출하지 않음) | 대응 없음 |
| `PresentBgra` 보간 출력 프레임 | Electron은 출력 프레임 "기본만(향상 잠금)" | 해당 없음 |
| `PSAntiAlias` 안티앨리어싱 | 없음(EL-6b, AGENTS elecpj 8차에서 후순위) | **남음** |

결과: `FsrConstants.cpp`는 todo → **adapt**(elec: `src/platform/fsr-upscaler.js;src/platform/fsr-headers.generated.js;tools/generate-fsr-sources.mjs`). `GpuPresenter.cpp`는 안티앨리어싱이 남아 **partial 유지**하되 elec 칸에 `fsr-upscaler.js`를 더하고 메모를 위 판정으로 바꿨다. 실제 장면에서 C++와 남는 픽셀 차이(E2148 실제 메뉴 4K 최대 104/255, E2151 EASU 단계부터)의 원인은 대응표 판정과 별개로 EL-6a1b8에 남는다.

## 검사

- `npm --prefix elecpj run port-map`: 228행, 분류 host37·mp91·edit42·legacy1·root57, 상태 port120·adapt28·partial13·todo54·skip12·-1, "원천과 일치합니다."(exit 0). host는 adapt10·partial1·skip12·todo14.
- `node --test elecpj/tests/port-map.test.mjs`: Node v26.13.0 4/4, Node v22.23.3(`C:\Program Files\nodejs22\node.exe`) 4/4 통과(실패·취소·skip·todo 0).
- 근거 단위의 픽셀 검사(E2115 `fsr-upscaler.test.mjs`·E2111 `fsr-cpp-fixtures.test.mjs`)와 생성 헤더 검사(E2117 `fsr-generated-headers.test.mjs`)는 소스가 바뀌지 않아 다시 돌리지 않았다.

이 단위는 비회귀 작업 1회로 세어 Electron·웹 Node26·Node22 정기 주기에 각각 더한다.
