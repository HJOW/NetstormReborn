# E2632 메타 전투섬 표시

기준 `2b71dc8bc`의 cpppj `NativeMetaDisplay::UpdateMetaBattle`을 이식하고 같은 Client의 CS·Pool·Renderer·화면에 연결했다. 비활성 전투와 숨긴 객체는 조기 반환하고, 배치된 객체의 분리·종류 쓰기·투영·재배치를 원문 순서로 수행한다. 기존의 일반 Pool 수명과 별도로 객체를 합성하지 않으며, Client 반납이나 표면 저장소 교체 뒤 이전 물리 호출을 거부한다.

독립 cpppj 제품 라이브러리 관측 여섯 사례(비활성·억제·배치·미배치·클리핑·종류 변경 중 좌표 재진입)에서 전투 기록 292바이트·객체 50바이트 전체와 호출 순서·좌표 비트가 일치한다. 관측 원문 `elecpj/tests/fixtures/meta-battle-display-cpp-20261217.tsv`의 SHA-256은 `3717235e4865ca9743fe4a2433b873a62b0eaaa40ac5c2dc0f9a660c1f766f2f`이고 재현 소스는 `elecpj/tools/meta-battle-display-probe/`에 있다. 일반 Fort 제품 Client에서 실제 CS·Pool의 갱신과 반납 뒤 거부도 검사했다.

Node 26.13.0·22.23.5 관련 각 7/7, Electron lint·빌드·대응표·경계가 통과했다. 대상 입력과 Fort Client 집중 검사이며 실제 메타 장면 생성·전투 수신기는 아직 이 장치를 호출하지 않는다. 전체 메타 장면과 LAN 종단은 EL-9-17·20·22·26에 남는다.
