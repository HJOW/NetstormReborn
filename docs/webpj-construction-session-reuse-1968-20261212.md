# 장기 건설 본체의 후속 Session 재대여 — E1968

제품 Native Client의 첫 Fort World를 실제 State 정리로 반납한 뒤 같은 물리·Client의 후속 `CampaignGameWorld`를 구성했다. 두 Session이 같은 장기 건설 본체를 쓰고 첫 반납 후 효과가 닫히며, 후속 Session의 실제 Runtime pin과 설치 전 패킷 관문을 선택하고 다시 반납하는지 확인했다. 후속 World는 설치·로그인 전이며 전체 재접속이나 게임 플레이를 검증한 것은 아니다. 실제 창을 열지 않았다.

최종 Node26·Node22 집중 각 3/3, 제품 관련 Node26 18/18·Node22 12/12와 Electron lint가 통과했다. 제품 코드는 바꾸지 않았다. 첫 시도는 Fort 경로에 캠페인 Guide 요청이 없어 실패했고, 직접 폐기 뒤 Gump 정리가 누락된 시도와 준비되지 않은 지연 설치 시도도 실패했다. 실제 State 정리를 거쳐 정상 로그인 장치로 World를 구성한 뒤 설치 전 관문을 명시 검증해 통과했다. 제품 선행 guard는 후속이다.
