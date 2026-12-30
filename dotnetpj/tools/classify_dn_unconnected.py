# -*- coding: utf-8 -*-
"""DN-AUDIT-3-02: `미연결(Rn)` 표시 247줄을 파일별 제품 도달 성격과 기존 ID에 연결해 분류한다.

실행: python dotnetpj/tools/classify_dn_unconnected.py
입력: docs/dotnet-audit-2358-inventory.json
출력: docs/dotnet-audit-2364-unconnected.json
"""

from __future__ import annotations

import collections
import json
import os
from datetime import date

# 저장소 루트 디렉터리이다.
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
# 분류 대상이 되는 전체 조사 결과 JSON 경로이다.
INVENTORY = os.path.join(ROOT, "docs", "dotnet-audit-2358-inventory.json")
# 분류 결과를 저장할 JSON 파일 경로이다.
OUTPUT = os.path.join(ROOT, "docs", "dotnet-audit-2364-unconnected.json")

# 파일별 분류: (분류, 연결 ID, 사유)
FILE_RULES = {
    "Netstorm.Client/Host/HostSession.cs": (
        "DEVICE_HOOK_FALLBACK",
        "R6",
        "Fort/Dais/Dude 하위 장치 훅 중 아직 구현·주입되지 않은 동작의 기본 폴백이다. 정상 세션 생성 경로는 데이스·두드·성채 장치를 주입하며, 이 줄들은 누락·미구현 하위 경로에서만 도달한다."),
    "Netstorm.Client/ClientPacketDispatch.cs": (
        "META_BATTLE_HOOK_FALLBACK",
        "R6/R7",
        "메타맵 전투 현장·참가자 장치의 선택 훅 폴백이다. 메타맵 장면에서 실제 장치가 연결되면 도달하지 않고, 미구현 메타 전투 정리·재접속 정리 경로는 R6/R7 후속으로 남긴다."),
    "Netstorm.Client/Host/HostSession.Cursor.cs": (
        "HOOK_FALLBACK_GUARD",
        "R6",
        "커서 배치·그림·Gump 조회 훅의 누락 방어다. 실제 클라이언트 세션은 배치 장치를 먼저 만들며, 선택된 장치가 없을 때만 도달하는 명시적 거부다."),
    "Netstorm.Client/Host/HostSession.Camera.cs": (
        "HOOK_FALLBACK_GUARD",
        "R5/R6",
        "카메라 그리기·스크롤·배경·팬 훅 기본값이다. 정상 결선은 실제 카메라 장치를 넘기며, 누락된 선택 기능만 명시적으로 거부한다."),
    "Netstorm.Client/Host/HostSession.MissionFortDevastation.cs": (
        "FORTRESS_HOOK_GUARD",
        "R6",
        "미션 성채·환경 효과 장치의 외부 훅 필수값 검사다. 호스트가 실제 장치를 채우는 정상 미션에서 도달하지 않는 배선 검증이다."),
    "Netstorm.Client/Host/HostSession.MissionFortBuilding.cs": (
        "FORTRESS_HOOK_GUARD",
        "R6",
        "미션 건설·소실·경고 장치의 외부 훅 필수값 검사다. 정상 미션은 실제 훅을 공급하며 누락된 장치 조합에서만 도달한다."),
    "Netstorm.Client/Host/HostSession.MissionFortLogin.cs": (
        "LOGIN_PROGRESS_GUARD",
        "R6/R11/SL-9-01",
        "로컬 미션 로그인 진행·상태 13 연결부의 미구현/미연결 거부다. 현재 검증된 미션 흐름에서는 로컬 로그인 전송 장치가 없을 때만 도달하며, 상태 13 장치 스텁은 R6/R11/SL-9-01 후속이다."),
    "Netstorm.Client/Host/HostSession.AiBrains.cs": (
        "HOOK_FALLBACK_GUARD",
        "R6",
        "AI 브레인 초기화·전략 종속 알림 훅의 방어다. 실제 AI 장치 생성 경로는 훅을 공급하며, 미구현 초기화 연결만 이 폴백에 도달한다."),
    "Netstorm.Client/Host/HostSession.MissionFortProduction.cs": (
        "FORTRESS_HOOK_GUARD",
        "R6",
        "미션 생산 Gump·명령·로그 훅의 필수값 검사다. 호스트가 실제 생산 장치를 넘기는 정상 경로에서는 도달하지 않는다."),
    "Netstorm.Game/ClientHostGame.WorldObjectMenu.cs": (
        "WORLD_MENU_PARTIAL",
        "R6-G5c2/R6-02",
        "월드 객체 우클릭 메뉴의 일부 변형·드롭 지점 명령만 구현된 상태다. 기본 객체 메뉴는 동작하지만 미구현 변형·경로 명령은 R6-G5c2/R6-02로 남긴다."),
    "Netstorm.Client/Host/HostSession.MissionFortCarrierDrop.cs": (
        "FORTRESS_HOOK_GUARD",
        "R6",
        "미션 운반체 드롭 장치의 필수 훅 검사다. 정상 세션의 실제 장치 공급 시 도달하지 않는다."),
    "Netstorm.Client/Host/HostSession.MissionFortBuilder.cs": (
        "FORTRESS_HOOK_GUARD",
        "R6",
        "미션 건설 빌더 장치의 필수 훅 검사다. 정상 미션 결선에서는 실제 장치가 주입된다."),
    "Netstorm.Client/Host/HostSession.WorldDrawing.cs": (
        "HOOK_FALLBACK_GUARD",
        "R5",
        "월드 UI·건설 효과·미리보기 그리기 훅 기본값이다. 정상 결선은 실제 그리기 장치를 주입하며 누락된 선택 연결만 거부한다."),
    "Netstorm.Game/ClientHostGame.ChatReceive.cs": (
        "PACKET_TRANSPORT_GUARD",
        "R11",
        "채팅 수신 패킷 종료·닫기·반납 훅의 R11 연결부 방어다. 현재 로컬 멀티플레이 검증 범위 밖의 미연결 동작이다."),
    "Netstorm.Client/ClientCampaignTransport.cs": (
        "PACKET_TRANSPORT_GUARD",
        "R11",
        "전송 소유권을 확인한 뒤 백엔드로 넘기는 경로의 미연결 backend 방어다. R11 로컬 멀티플레이 잔여와 연결한다."),
    "Netstorm.Client/Host/HostSession.AiMovement.cs": (
        "HOOK_FALLBACK_GUARD",
        "R6/R11",
        "AI 이동 요청·제작 음악 훅의 누락 방어다. 실제 세션은 전송·음악 장치를 주입하며 미연결 장치에서만 도달한다."),
    "Netstorm.Client/Host/HostSession.ConstructionProgress.cs": (
        "HOOK_FALLBACK_GUARD",
        "R6",
        "건설 진행 실패·브로드캐스트 훅 기본값이다. 정상 건설 장치가 연결되면 도달하지 않는다."),
    "Netstorm.Game/HostMissionBurning.cs": (
        "VIEW_BINDING_GUARD",
        "R5",
        "소실 장치가 카메라/뷰포트에 바인드되기 전에 그리기·캡처를 요청하면 거부하는 순서 방어다. 정상 프레임은 먼저 Bind한다."),
    "Netstorm.Game/HostMissionConstruction.cs": (
        "VIEW_BINDING_GUARD",
        "R5",
        "건설 장치가 카메라/뷰포트에 바인드되기 전에 그리기를 막는 순서 방어다."),
    "Netstorm.Game/HostMissionDissolve.cs": (
        "VIEW_BINDING_GUARD",
        "R5",
        "분해 장치가 카메라/뷰포트에 바인드되기 전에 캡처·그리기를 막는 순서 방어다."),
    "Netstorm.Game/HostMissionShrapnel.cs": (
        "VIEW_BINDING_GUARD",
        "R5",
        "파편 장치가 카메라/뷰포트에 바인드되기 전에 캡처·그리기를 막는 순서 방어다."),
    "Netstorm.Client/Display/RawTileSprites.cs": (
        "RENDERING_PARTIAL",
        "R5-3c2",
        "타일 스프라이트 그리기에서 미구현 프레임 조합을 만났을 때의 명시적 거부다. 현재 화면 경로에서 관측된 재현은 없다."),
    "Netstorm.Client/Host/HostMenuInput.cs": (
        "UI_COMMAND_STUB",
        "R3",
        "R3 주제 터미널 명령의 미연결 거부다. 메뉴 입력의 일반 경로와 분리된 미구현 명령이다."),
    "Netstorm.Client/Host/HostSession.AiCollectors.cs": (
        "HOOK_FALLBACK_GUARD",
        "R6",
        "AI 채집 유닛 낙하음 훅의 누락 방어다. 정상 AI 장치는 사운드 장치를 주입한다."),
    "Netstorm.Client/Host/HostSession.AiDrops.cs": (
        "HOOK_FALLBACK_GUARD",
        "R11",
        "AI 배치 전송 요청 훅의 누락 방어다. 전송 장치가 있는 세션에서는 도달하지 않는다."),
    "Netstorm.Client/Host/HostSession.Motion.cs": (
        "HOOK_FALLBACK_HELPER",
        "R6",
        "모션 장치 훅 누락 시 예외를 만드는 공통 방어 생성자다."),
    "Netstorm.Client/Host/HostSession.PriestWorld.cs": (
        "HOOK_FALLBACK_HELPER",
        "R6",
        "사제 월드 효과 미연결 시 예외를 만드는 공통 방어 생성자다."),
    "Netstorm.Client/Host/HostSession.Production.cs": (
        "HOOK_FALLBACK_GUARD",
        "R5",
        "생산 도움말·구조물 UI 훅의 누락 방어다. 정상 UI는 도움말 장치를 주입한다."),
    "Netstorm.Client/Input/RawWorldRightClick.cs": (
        "HOOK_FALLBACK_GUARD",
        "R6-G5c1",
        "월드 우클릭 입력 핸들러의 필수 훅 누락 방어다. 정상 입력 경로는 실제 핸들러를 주입한다."),
    "Netstorm.Game/ClientHostGame.Camera.cs": (
        "HOOK_FALLBACK_GUARD",
        "R5",
        "DIB가 아닌 배경 스크롤 훅의 누락 방어다. 현재 제품 경로는 DIB 배경 경로를 쓴다."),
    "Netstorm.Game/ClientHostGame.MainMenuState.cs": (
        "HOOK_FALLBACK_GUARD",
        "R6",
        "전투 종료 결과 안내 훅의 누락 방어다. 결과 안내 장치가 연결되지 않은 상태에서만 도달한다."),
    "Netstorm.Game/ClientHostGame.UserSelection.cs": (
        "HOOK_FALLBACK_GUARD",
        "R6",
        "선택 제단 조회 훅의 누락 방어다. 정상 선택 장치가 주입되면 도달하지 않는다."),
    "Netstorm.Game/HostMissionLightning.cs": (
        "VIEW_BINDING_GUARD",
        "R5",
        "번개 장치가 카메라/뷰포트에 바인드되기 전에 그리기를 막는 순서 방어다."),
}


def main() -> None:
    """인벤토리의 미연결 표시 줄을 분류해 JSON으로 저장한다."""
    with open(INVENTORY, encoding="utf-8") as stream:
        inventory = json.load(stream)
    entries = []
    category_counts = collections.Counter()
    kind_counts = collections.Counter()
    file_counts = collections.Counter()
    # 미연결 표시를 파일별 규칙으로 분류하며 규칙 없는 파일은 거부한다.
    for item in inventory["r_tagged_unconnected"]:
        file = item["file"]
        if file not in FILE_RULES:
            raise SystemExit("분류 규칙이 없는 파일: " + file)
        category, related, reason = FILE_RULES[file]
        text = item["text"]
        # 줄이 폴백 식(??)인지 직접 던지는 스텁인지 구분한다.
        kind = "FALLBACK_EXPRESSION" if "??" in text else "DIRECT_THROW_OR_GUARD"
        entries.append({
            "file": file,
            "line": item["line"],
            "text": text,
            "category": category,
            "kind": kind,
            "related_ids": related,
            "reason": reason,
        })
        category_counts[category] += 1
        kind_counts[kind] += 1
        file_counts[file] += 1
    result = {
        "generated": date.today().isoformat(),
        "summary": {
            "total_lines": len(entries),
            "files": len(file_counts),
            "categories": dict(sorted(category_counts.items())),
            "kinds": dict(sorted(kind_counts.items())),
        },
        "lines": entries,
    }
    with open(OUTPUT, "w", encoding="utf-8", newline="\n") as stream:
        json.dump(result, stream, ensure_ascii=False, separators=(",", ":"))
        stream.write("\n")
    print(json.dumps(result["summary"], ensure_ascii=True))


if __name__ == "__main__":
    main()
