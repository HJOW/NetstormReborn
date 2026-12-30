"""실제 원격 참가자가 작업장을 짓고 같은 TYPE의 유닛을 두 번 생산하는 입력을 추가한다(EL-9-77, 조합 E·F).

capture-cpp-lan-scene.py의 선택 시나리오이며 게임 상태나 패킷을 주입하지 않는다.
포획·희생·공격 명령은 사용하지 않는다. 신전·골렘 입력(`cpp_remote_income`) 뒤에 이어서 실행한다.
"""
from cpp_lan_opponent import fields, owned_objects, select_legal_site
from cpp_remote_income import cancel_active_preview, own_point


def menu_rows(peer):
    """현재 보고의 사제/객체 메뉴 행(활성 여부 포함)을 돌려준다."""
    return [row for row in fields(peer.report(), "raw_menu_item")]


def workshop_production(peers):
    """두 번째 참가자가 Sun Workshop을 짓고 완공을 기다린다(생산 단계는 관측으로 이름을 확인한 뒤 이어서 추가한다)."""
    peer = peers[1]
    before = peer.observe("workshop-before")
    owner = int(fields(before, "raw_session")[0][0])
    peer.action("right", own_point(peer, "priest"), 10)
    peer.action("click", "Construct", 10)
    peer.action("click", "Workshop", 10)
    choices = [row for row in menu_rows(peer) if row[5] == "1" and "Sun Workshop" in row[6]]
    if len(choices) != 1:
        raise AssertionError(f"실제 Sun Workshop 선택 항목이 유일하지 않습니다: {[row[6] for row in menu_rows(peer)]}")
    command, parameter = int(choices[0][3]), int(choices[0][4])
    peer.action("click", f"menu-command:{command:x},{parameter:x}", 10)
    kind = parameter >> 16  # 신전(TYPE123)과 같은 메뉴 인자 구조의 상위 바이트가 건물 TYPE이다.
    site = select_legal_site(peer, kind, "workshop-preview")
    peer.action("click", f"screen:{site[0]},{site[1]}", 120)
    # 건설이 끝날 때까지(체력이 더 늘지 않을 때까지) 실제 진행만 기다린다.
    last, stable = -1, 0
    # 최대 80번 진행하며 체력이 3번 연속 그대로면 건설 완료로 볼 수 있게 센다.
    for _ in range(80):
        peer.call("netstorm_wait_frames", frames=60)
        current = max([item["hp"] for item in owned_objects(peer.report(), "sunFactory", owner)] or [0])
        stable = stable + 1 if current == last and current > 0 else 0
        last = current
        if stable >= 3:
            break
    if stable < 3:
        raise AssertionError(f"작업장 완공을 확인하지 못했습니다: hp={last}")
    peer.observe("workshop-complete")
    # 건물은 기준점 주변 여러 칸에 걸치므로 기준점 가까운 클릭점을 순서대로 시험해 처음 열리는 실제 메뉴를 쓴다.
    tried = []
    # 기준점 주변의 클릭 좌표를 차례로 시험해 작업장 메뉴가 처음 열리는 곳을 찾는다.
    for dx, dy in [(0, 0), (8, 0), (0, 8), (-8, -8), (16, 0), (0, 16), (-16, 0), (0, -16), (16, 16), (-16, -16), (24, 8), (8, 24)]:
        report = peer.report()
        camera = list(map(int, fields(report, "camera")[0]))
        item = owned_objects(report, "sunFactory", owner)[0]
        x, y = round(item["x"] * 16) - camera[0] + dx, round(item["y"] * 11) - camera[1] + dy
        peer.action("right", f"screen:{x},{y}", 10)
        menu = peer.observe("workshop-menu")
        rows = [row for row in fields(menu, "raw_menu_item") if row[5] == "1" and row[6]]
        tried.append([dx, dy, [row[6] for row in rows]])
        if rows:
            break
    # 작업장 메뉴의 "Put Knowledge into Production" 하위 목록에서 같은 항목을 두 번 생산 대기에 넣는다(조합 E·F).
    submenu = []
    # 생산 하위 메뉴를 두 번 열어 같은 유닛 항목을 생산 대기에 넣는다.
    for round_ in range(2):
        peer.action("click", "Put Knowledge into Production", 10)
        rows = [row for row in fields(peer.report(), "raw_menu_item") if row[5] == "1" and row[6] and not row[6].startswith(("Upgrade", "Salvage", "View", "Put ")) and row[6] not in ("About", "Player")]  # 업그레이드·해체 항목은 선택하지 않는다.
        submenu.append([row[6] for row in rows])
        if not rows:
            raise AssertionError(f"작업장 지식 목록이 비었습니다: {tried}")
        choice = rows[0]
        peer.action("click", f"menu-command:{int(choice[3]):x},{int(choice[4]):x}", 30)
        report = peer.observe(f"workshop-queued-{round_ + 1}")
        if round_ == 0:  # 두 번째 생산을 위해 같은 작업장 메뉴를 다시 연다.
            item = owned_objects(report, "sunFactory", owner)[0]
            camera = list(map(int, fields(report, "camera")[0]))
            peer.action("right", f"screen:{round(item['x'] * 16) - camera[0] + tried[-1][0]},{round(item['y'] * 11) - camera[1] + tried[-1][1]}", 10)
    return {"owner": owner, "kind": kind, "hp": last, "tried": tried, "submenu": submenu}
