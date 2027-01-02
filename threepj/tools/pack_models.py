"""Meshy에서 받은 GLB의 그림만 줄여 게임용 GLB로 다시 묶는다.

사용법: python threepj/tools/pack_models.py
입력은 threepj/assets/models-source/*.glb (Git 제외), 출력은 threepj/assets/models/*.glb다.
메시·뼈대·동작의 바이트는 그대로 두고, 내장 그림만 1024픽셀 JPEG로 바꾼다.
2027-01-02 threepj 샘플에서 추가했다.
"""
import io
import json
import struct
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

# 게임용 그림의 한 변 최대 픽셀 수
MAX_SIZE = 1024
# JPEG 품질
QUALITY = 90
# 나무로 볼 최소 거리와 높이(모델 좌표, 한 변이 1인 상자), 그리고 칠할 색
TREE_RADIUS = 0.27
TREE_BOTTOM = -0.20
TREE_COLOR = (52, 82, 40)
# 바닥판을 잘라 낼 모델과, 잘라 낼 높이(모델 좌표). 이 높이보다 낮은 삼각형을 뺀다
BASE_CUTS = {"thunderFactory": -0.295}
# 면이 빠진 벽을 메울 모델과, 구멍 가운데의 대략의 위치(모델 좌표)
WALL_HOLES = {"sunFactory": [(0.373, 0.041, 0.030), (0.374, 0.041, -0.123)]}
# 그림을 어둡게 할 비율. 흰 다리는 밝은 조명에서 무늬가 날아가고, 포신은 원본보다 밝게 나왔다
SHADES = {"bridge-hard": 0.84, "sunCannon-barrel": 0.5}
# 강화된 다리 끝을 만들 때 원본으로 쓸 모델과 새 이름
HARD_SOURCE, HARD_NAME = "bridge-end", "bridge-end-hard"
# GLB 청크 종류: JSON과 이진 자료
CHUNK_JSON = 0x4E4F534A
CHUNK_BIN = 0x004E4942


def read_glb(path: Path) -> tuple[dict, bytes]:
    """GLB 하나에서 JSON 머리와 이진 자료를 꺼낸다."""
    data = path.read_bytes()
    size = struct.unpack_from("<I", data, 12)[0]
    head = json.loads(data[20 : 20 + size])
    start = 20 + size
    length = struct.unpack_from("<I", data, start)[0]
    return head, data[start + 8 : start + 8 + length]


def accessor(head: dict, binary: bytes, index: int) -> np.ndarray:
    """접근자 하나를 (개수, 성분) 배열로 읽는다. 이 도구가 다루는 파일처럼 빈틈없이 쌓인 자료만 지원한다."""
    item = head["accessors"][index]
    view = head["bufferViews"][item["bufferView"]]
    kind = {5126: np.float32, 5125: np.uint32, 5123: np.uint16}[item["componentType"]]
    width = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}[item["type"]]
    offset = view.get("byteOffset", 0) + item.get("byteOffset", 0)
    return np.frombuffer(binary, kind, item["count"] * width, offset).reshape(-1, width)


def paint_trees(head: dict, binary: bytes, image: bytes) -> bytes:
    """레인 워크샾 둘레의 색이 빠진 나무를 초록으로 칠한다.

    참고 그림의 배경 제거 과정에서 뒤쪽 나무가 반투명해져 Meshy가 회색으로 만들었다.
    가운데에서 멀고 지면보다 높으며 밝은 무채색인 삼각형만 고르므로 바위와 잔디는 그대로다.
    """
    part = head["meshes"][0]["primitives"][0]
    places = accessor(head, binary, part["attributes"]["POSITION"])
    textures = accessor(head, binary, part["attributes"]["TEXCOORD_0"])
    triangles = accessor(head, binary, part["indices"]).reshape(-1, 3)
    picture = Image.open(io.BytesIO(image)).convert("RGB")
    pixels = np.asarray(picture)
    size = np.array([picture.width, picture.height])
    draw = ImageDraw.Draw(picture)
    count = 0
    # 삼각형마다 위치와 가운데 색을 보고 칠할지 정한다
    for corners in triangles:
        center = places[corners].mean(axis=0)
        if np.hypot(center[0], center[2]) < TREE_RADIUS or center[1] < TREE_BOTTOM:
            continue
        points = textures[corners] * size
        x, y = np.clip(points.mean(axis=0).astype(int), 0, size - 1)
        color = pixels[y, x].astype(int)
        if color.max() - color.min() > 30 or color.mean() < 90:
            continue
        shade = 0.75 + 0.35 * ((center[1] * 37) % 1) + 0.25 * center[1]
        green = tuple(int(value * shade) for value in TREE_COLOR)
        draw.polygon([tuple(point) for point in points], fill=green, outline=green)
        count += 1
    print(f"  나무 삼각형 {count}개를 칠함")
    output = io.BytesIO()
    picture.save(output, "PNG")
    return output.getvalue()


def cut_base(head: dict, binary: bytes, level: float) -> dict[int, bytes]:
    """세 꼭짓점이 모두 정한 높이보다 낮은 삼각형을 빼고, 남은 정점만 다시 묶는다.

    발자국보다 넓은 바닥판이 섬 밖으로 나가는 것을 막는다. 바뀐 버퍼 뷰의 번호와 새 바이트를 돌려준다.
    """
    part = head["meshes"][0]["primitives"][0]
    places = accessor(head, binary, part["attributes"]["POSITION"])
    triangles = accessor(head, binary, part["indices"]).reshape(-1, 3)
    kept = triangles[(places[triangles, 1] > level).any(axis=1)]
    used, numbers = np.unique(kept, return_inverse=True)
    print(f"  바닥판 삼각형 {len(triangles) - len(kept)}개를 잘라 냄")
    item = head["accessors"][part["indices"]]
    item.update(count=int(kept.size), max=[len(used) - 1])
    changed = {item["bufferView"]: numbers.astype(np.uint32).tobytes()}
    # 정점 자료마다 남은 정점만 옮긴다
    for index in part["attributes"].values():
        values = accessor(head, binary, index)[used]
        item = head["accessors"][index]
        item.update(count=len(used), min=values.min(axis=0).tolist(), max=values.max(axis=0).tolist())
        changed[item["bufferView"]] = values.tobytes()
    return changed


def fill_walls(head: dict, binary: bytes, spots: list[tuple[float, float, float]]) -> dict[int, bytes]:
    """Meshy가 빠뜨린 벽면을 메운다. 정한 위치에 가장 가까운 열린 변의 고리를 찾아 가운데 점과 이어 채운다.

    색은 고리에 닿은 가장 큰 삼각형의 가운데 색 하나를 쓴다. 바뀐 버퍼 뷰의 번호와 새 바이트를 돌려준다.
    """
    part = head["meshes"][0]["primitives"][0]
    names = part["attributes"]
    data = {name: accessor(head, binary, index).copy() for name, index in names.items()}
    triangles = accessor(head, binary, part["indices"]).reshape(-1, 3).astype(int)
    points, welded = np.unique(data["POSITION"].round(5), axis=0, return_inverse=True)
    corners = welded.ravel()[triangles]
    # 방향이 있는 변마다 그 변을 가진 삼각형을 적는다
    owners = {(int(row[k]), int(row[(k + 1) % 3])): at for at, row in enumerate(corners) for k in range(3)}
    # 반대 방향의 짝이 없는 변이 구멍의 둘레다. 메울 면은 그 반대로 돈다
    after = {b: (a, at) for (a, b), at in owners.items() if (b, a) not in owners and a != b}
    loops, seen = [], set()
    # 둘레를 따라가며 닫힌 고리만 모은다
    for start in after:
        loop, current = [], start
        while current in after and current not in seen:
            seen.add(current)
            loop.append(current)
            current = after[current][0]
        if loop and current == start:
            loops.append(loop)
    added = []
    # 위치마다 가장 가까운 고리를 부채꼴로 채운다
    for spot in spots:
        loop = min(loops, key=lambda item: np.linalg.norm(points[item].mean(axis=0) - spot))
        ring = points[loop]
        center = ring.mean(axis=0)
        normal = np.cross(ring - center, np.roll(ring, -1, axis=0) - center).sum(axis=0)
        normal /= np.linalg.norm(normal)
        near = [triangles[after[item][1]] for item in loop]
        areas = [np.linalg.norm(np.cross(*(data["POSITION"][row[1:]] - data["POSITION"][row[0]]))) for row in near]
        texture = data["TEXCOORD_0"][near[int(np.argmax(areas))]].mean(axis=0)
        first = len(data["POSITION"])
        count = len(loop) + 1
        data["POSITION"] = np.vstack([data["POSITION"], ring, center]).astype(np.float32)
        data["NORMAL"] = np.vstack([data["NORMAL"], np.tile(normal, (count, 1))]).astype(np.float32)
        data["TEXCOORD_0"] = np.vstack([data["TEXCOORD_0"], np.tile(texture, (count, 1))]).astype(np.float32)
        added += [(first + k, first + (k + 1) % len(loop), first + len(loop)) for k in range(len(loop))]
        print(f"  벽 구멍을 삼각형 {len(loop)}개로 메움, 거리 {np.linalg.norm(center - spot):.3f}")
    result = np.vstack([triangles, added]).astype(np.uint32)
    item = head["accessors"][part["indices"]]
    item.update(count=int(result.size), max=[int(result.max())])
    changed = {item["bufferView"]: result.tobytes()}
    # 정점이 늘어난 자료의 개수를 다시 적는다
    for name, index in names.items():
        item = head["accessors"][index]
        item.update(count=len(data[name]), min=data[name].min(axis=0).tolist(), max=data[name].max(axis=0).tolist())
        changed[item["bufferView"]] = data[name].tobytes()
    return changed


def whiten(image: bytes) -> bytes:
    """나무 그림을 강화된 다리의 흰 돌 색으로 바꾼다. 결과 그을린 끝의 명암은 남긴다."""
    gray = np.asarray(Image.open(io.BytesIO(image)).convert("L")).astype(float)
    light = np.clip(60 + gray * 1.5, 0, 195)
    output = io.BytesIO()
    Image.fromarray(np.stack([light, light, np.minimum(light + 3, 255)], -1).astype(np.uint8)).save(output, "PNG")
    return output.getvalue()


def shrink(image: bytes, shade: float) -> bytes:
    """그림을 최대 크기 안으로 줄여 JPEG 바이트로 돌려준다. shade는 색에 곱할 밝기다."""
    picture = Image.open(io.BytesIO(image)).convert("RGB")
    if shade != 1:
        picture = picture.point(lambda value: int(value * shade))
    picture.thumbnail((MAX_SIZE, MAX_SIZE), Image.Resampling.LANCZOS)
    output = io.BytesIO()
    picture.save(output, "JPEG", quality=QUALITY, subsampling=0)
    return output.getvalue()


def pack(source: Path, target: Path) -> None:
    """버퍼 뷰를 차례로 옮기며 그림 뷰만 줄인 그림으로 바꿔 쓴다."""
    head, binary = read_glb(source)
    images = {item["bufferView"]: item for item in head.get("images", [])}
    changed = {}
    if source.stem in BASE_CUTS:
        changed = cut_base(head, binary, BASE_CUTS[source.stem])
    if source.stem in WALL_HOLES:
        changed = fill_walls(head, binary, WALL_HOLES[source.stem])
    body = bytearray()
    # 버퍼 뷰의 번호는 그대로 두고 위치와 길이만 새로 적는다
    for index, view in enumerate(head["bufferViews"]):
        offset = view.get("byteOffset", 0)
        part = changed.get(index, binary[offset : offset + view["byteLength"]])
        if index in images:
            if source.stem == "rainFactory":
                part = paint_trees(head, binary, part)
            if target.stem == HARD_NAME:
                part = whiten(part)
            part = shrink(part, SHADES.get(target.stem, 1))
            images[index]["mimeType"] = "image/jpeg"
        body.extend(b"\0" * (-len(body) % 4))
        view["byteOffset"] = len(body)
        view["byteLength"] = len(part)
        body.extend(part)
    body.extend(b"\0" * (-len(body) % 4))
    head["buffers"] = [{"byteLength": len(body)}]
    text = json.dumps(head, ensure_ascii=False, separators=(",", ":")).encode("utf-8")
    text += b" " * (-len(text) % 4)
    total = 12 + 8 + len(text) + 8 + len(body)
    target.write_bytes(
        struct.pack("<4sII", b"glTF", 2, total)
        + struct.pack("<II", len(text), CHUNK_JSON) + text
        + struct.pack("<II", len(body), CHUNK_BIN) + bytes(body)
    )
    print(f"{target.name}: {source.stat().st_size:,} -> {total:,}")


def main() -> None:
    """원본 폴더의 모든 GLB를 게임용 폴더로 묶는다."""
    root = Path(__file__).resolve().parent.parent / "assets"
    (root / "models").mkdir(exist_ok=True)
    # 이름순으로 처리해 출력 순서를 고정한다
    for source in sorted((root / "models-source").glob("*.glb")):
        pack(source, root / "models" / source.name)
    # 강화된 다리의 부러진 끝은 나무 끝과 모양이 같아 색만 바꿔 만든다
    pack(root / "models-source" / f"{HARD_SOURCE}.glb", root / "models" / f"{HARD_NAME}.glb")


if __name__ == "__main__":
    main()
