"""실제 원격 참가자의 신전·골렘·다리 입력으로 자원 반납을 관측한다.

capture-cpp-lan-scene.py의 선택 시나리오이며 게임 상태나 패킷을 주입하지 않는다.
포획·희생·공격 명령은 사용하지 않고 자기 섬 주변 자원만 선택한다.
"""
import math
import time

from cpp_lan_opponent import fields, owned_objects, select_legal_site


def own_point(peer, asset):
    """현재 보고의 자기 객체 위치와 카메라로 실제 그림 내부 클릭점을 구한다."""
    report = peer.report()  # 같은 현재 소유자와 카메라만 읽는다.
    owner = int(fields(report, "raw_session")[0][0])
    objects = owned_objects(report, asset, owner)
    if len(objects) != 1:
        raise AssertionError(f"자기 {asset} 객체를 하나로 구별할 수 없습니다")
    camera = list(map(int, fields(report, "camera")[0]))
    item = objects[0]  # 지면 기준점보다 위의 실제 유닛 그림 안을 클릭한다.
    return f"screen:{round(item['x'] * 16) - camera[0] - 8},{round(item['y'] * 11) - camera[1] - 12}"


def cancel_active_preview(peer):
    """실제 미리보기가 있을 때만 Escape로 취소하고, 없으면 게임 메뉴를 열지 않는다."""
    report = peer.report()
    cursor = fields(report, "raw_cursor")
    if len(cursor) != 1 or len(cursor[0]) != 11:
        raise AssertionError("실제 커서 보고 형식 오류")
    if int(cursor[0][3]) != 0:
        peer.action("esc", "", 5)
        report = peer.report()
        cursor = fields(report, "raw_cursor")
        if len(cursor) != 1 or int(cursor[0][3]) != 0:
            raise AssertionError("실제 미리보기 취소가 완료되지 않았습니다")
    return report


def select_own_object(peer, asset):
    """실제 선택을 읽고 이미 선택된 자기 유닛을 다시 눌러 이동 명령으로 오인하지 않는다."""
    report = peer.report()
    owner = int(fields(report, "raw_session")[0][0])
    objects = owned_objects(report, asset, owner)
    if len(objects) != 1:
        raise AssertionError(f"자기 {asset} 객체를 하나로 구별할 수 없습니다")
    sid = objects[0]["sid"]
    selected = int(fields(report, "selected")[0][0])
    if selected == sid:
        return sid
    if selected:
        peer.action("right", own_point(peer, asset), 5)
        if int(fields(peer.report(), "selected")[0][0]) != 0:
            raise AssertionError("이전 유닛 선택 해제가 완료되지 않았습니다")
    peer.action("click", own_point(peer, asset), 5)
    if int(fields(peer.report(), "selected")[0][0]) != sid:
        raise AssertionError("실제 자기 유닛 선택을 확인하지 못했습니다")
    return sid


def remote_collector_income(peers):
    """두 번째 참가자를 정상 UI로 조작하고 호스트가 받은 실제 SP 증가를 기다린다."""
    host, peer = peers[:2]  # 제삼 참가자는 원래 소켓·프레임으로 계속 진행한다.
    peer.wait(lambda text: bool(owned_objects(text, "geyser", None)), "자연 생성 간헐천", seconds=30)
    before = peer.observe("income-before")
    owner = int(fields(before, "raw_session")[0][0])
    if owner == int(fields(host.report(), "raw_session")[0][0]):
        raise AssertionError("원격 수입에는 서로 다른 실제 소유자가 필요합니다")
    priest = owned_objects(before, "priest", owner)[0]
    geysers = owned_objects(before, "geyser", None)
    if not geysers:
        raise AssertionError("실제 간헐천 관측이 없습니다")
    target = min(geysers, key=lambda item: (item["x"] - priest["x"]) ** 2 + (item["y"] - priest["y"]) ** 2)
    peer.action("right", own_point(peer, "priest"), 10)
    menu = peer.observe("income-priest-menu")
    if not any(row[5] == "1" and row[6] == "Construct" for row in fields(menu, "raw_menu_item")):
        raise AssertionError("원격 사제의 실제 Construct 메뉴가 없습니다")
    peer.action("click", "Construct", 10)
    peer.action("click", "Temple", 10)
    choices = [row for row in fields(peer.report(), "raw_menu_item") if row[5] == "1" and "Wind" in row[6]]
    if len(choices) != 1:
        raise AssertionError("실제 Wind 신전 선택 항목이 유일하지 않습니다")
    peer.action("click", f"menu-command:{int(choices[0][3]):x},{int(choices[0][4]):x}", 10)
    site = select_legal_site(peer, 123, "income-temple-preview")
    peer.action("click", f"screen:{site[0]},{site[1]}", 120)
    # 세 실제 월드가 완성된 원격 신전을 받기 전에는 생산하지 않는다.
    for side in peers:
        side.wait(lambda text: any(item["hp"] == 5000 for item in owned_objects(text, "windVortex", owner)), "원격 신전 완성", seconds=60)
    peer.wait(lambda text: any(row[2] == "133" for row in fields(text, "raw_production_item")), "골렘 실제 생산 아이콘")
    peer.action("click", "production:133", 10)
    site = select_legal_site(peer, 133, "income-golem-preview")
    peer.action("click", f"screen:{site[0]},{site[1]}", 120)
    peer.wait(lambda text: len(owned_objects(text, "sunWalker", owner)) == 1, "원격 골렘 생산")
    baseline = int(fields(host.report(), "raw_sp")[0][owner])
    evidence = {"owner": owner, "geyser": target, "beforeSp": baseline, "attempts": []}
    # 실제 조각이 허용되는 가까운 자리로 다리를 연장하며 골렘의 자연 왕복을 기다린다.
    for attempt in range(4):
        peer.action("click", "production:82", 10)
        peer.action("click", f"placement-reach:{math.ceil(target['x'])},{math.ceil(target['y'])}", 120)
        cancel_active_preview(peer)
        select_own_object(peer, "sunWalker")
        peer.observe(f"income-selected-{attempt + 1}")
        peer.action("click", f"cell:{math.ceil(target['x'])},{math.ceil(target['y'])}", 10)
        peer.observe(f"income-order-{attempt + 1}")
        deadline = time.monotonic() + 20  # 자연 이동·수확·반납을 실제 OS 경과 안에서 관측한다.
        last = baseline
        # 원래 입력·소켓 진행만 기다리며 수입 성공값을 직접 쓰지 않는다.
        while time.monotonic() < deadline:
            last = int(fields(host.report(), "raw_sp")[0][owner])
            if last > baseline:
                evidence.update(afterSp=last, credited=last - baseline)
                peer.observe("income-credited")
                host.observe("income-host-credited")
                return evidence
            peer.call("netstorm_wait_frames", frames=30)
        evidence["attempts"].append({"attempt": attempt + 1, "sp": last})
        peer.observe(f"income-no-credit-{attempt + 1}")
    raise AssertionError(f"실제 원격 자원 반납을 관측하지 못했습니다: {evidence}")
