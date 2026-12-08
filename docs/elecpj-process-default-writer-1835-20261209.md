# E1835 private WriteDefaultForm·Storage.Processes 최초 결선

2026-12-09, HJOW-Athlon. `EL-9e1c3b3b2b1b3c2d`를 닫았다. C++ 제품1456(`d00b85970`)의 `RawSurfaceStorage::Processes()` 458~464행과 `WriteDefaultForm` 326행을 웹에 이식했다: Native 저장소의 `processes` 최초 생성 때 기본 전송(writer)·공장·수명 장치를 함께 묶고, private 기본 writer를 공개 `writeDefaultForm`으로 두어 public Host 경로로 검증한다. 직전 단위는 [E1834 수명 검사](elecpj-world-native-lifetime-1834-20261209.md)이다.

## 구현과 범위

- `RawSurfaceStorage.processes` getter의 Native 분기에 전송 기본값 결선을 더했다(CPP 459~462행과 같은 순서): `writeData`→`writeDefaultForm(process, changed, 0)`, `writeFullData`→`writeDefaultForm(process, false, force)`, `packet`→공유 2048BYTE의 범위 검사 뒤 앞부분, `transmit`→`broadcastProcessForm`, 진단은 `assertDisplay`. 공장·수명 결선은 그대로다.
- 새 공개 메서드 `writeDefaultForm(process, changed, force)` — 공유 `gameAux.squidTransmission.buffer`에 실제 공통 분배(`serializeProcessForm`, E1799 14파생)로 쓴다(CPP 326행 대응). 미지 파생은 빈 writer로 가장하지 않고 같은 문구로 거부한다.
- typed 판본은 기존대로 아무 기본값도 묶지 않는다(CPP 458행 `if (transmissionDevices_.broadcast)` 대응).

## 검증

- 새 집중 검사 `elecpj/tests/process-default-writer.test.mjs` 4/4.
  - `writeDefaultForm`이 공유 2048BYTE 버퍼에 실제 공통 분배로 쓰고 양수를 돌려준다(DaisProcess, 버퍼 사전/사후 비교).
  - 미지 파생은 `선택된ProcessForm의실제파생writer미연결`로 거부한다(부분 실패).
  - Native 최초 결선은 저장소가 소유하므로 수동 재결선을 `장기Host기본직렬화의최초장치계약`으로 거부한다(대여).
  - typed 판본은 기본 writer를 설치하지 않아 수동 결선이 열린다(typed 경로 불변).
- 기존 13개 오라클 장면의 수동 `bindFormTransmissionDefaults`를 걷어냈다(저장소 소유 기본값과 같은 함수·같은 버퍼·같은 진단 문구라 관측이 동일함). 걷어낸 뒤 전체를 재실행해 관측 일치를 확인했다: 의식·신전·거주·Factory·Player·다리·방어 Regular와 Form 분배·자산·운반·주문·자원·시각·공통 Regular, Host 전송 기본값 계약 1,117건(아래 연관 합산).
- 웹 lint와 양쪽 빌드(웹 번들 재생성·Electron 번들), 대응표(Electron 226행 원천 일치)·경계를 통과했다. 기존 fixture·원본/CD·cpppj 제품은 수정하지 않았다. 정기 전체 회귀는 다음 차수(Electron E1834·웹 Node26 E1836·Node22 E1840)다. 게임 창 실행은 없다.
- 연관 63건(신규 4 + World Native 7 + 표면 월드/저장소 + Native 파생 writer)을 통과했다.

## 다음 단위

`EL-9e1c3b3b2b1c1~c3` Client 장기3장치(방송·대상 판정·대상 mutable 송신) → Native Session 결선 → 제품 활성화.
