# E2685 메타 존 장면 Client 결선

CPP와 대조한 존 장면을 현재 Client·Session·World·실제 Pool·글자 Gump·카메라와 연결한다. 같은 현재 World와 Session을 확인하고 실제 표시 대여를 설정한 뒤 기존 존 마커 정리·재구축 및 카메라 예약을 수행한다. 실제 공통 UI와 현재 Sprite 슬롯을 사용한 두 차례 구축을 확인했다.

Node 26.13.0·22.23.5 관련 각 5/5, Electron lint·빌드·대응표·경계 통과. 장면 소유자와 자연 메타 진입은 EL-9-20에 남는다.
