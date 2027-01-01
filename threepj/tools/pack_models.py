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


def shrink(image: bytes) -> bytes:
    """그림을 최대 크기 안으로 줄여 JPEG 바이트로 돌려준다."""
    picture = Image.open(io.BytesIO(image)).convert("RGB")
    picture.thumbnail((MAX_SIZE, MAX_SIZE), Image.Resampling.LANCZOS)
    output = io.BytesIO()
    picture.save(output, "JPEG", quality=QUALITY, subsampling=0)
    return output.getvalue()


def pack(source: Path, target: Path) -> None:
    """버퍼 뷰를 차례로 옮기며 그림 뷰만 줄인 그림으로 바꿔 쓴다."""
    head, binary = read_glb(source)
    images = {item["bufferView"]: item for item in head.get("images", [])}
    body = bytearray()
    # 버퍼 뷰의 번호는 그대로 두고 위치와 길이만 새로 적는다
    for index, view in enumerate(head["bufferViews"]):
        offset = view.get("byteOffset", 0)
        part = binary[offset : offset + view["byteLength"]]
        if index in images:
            if source.stem == "rainFactory":
                part = paint_trees(head, binary, part)
            part = shrink(part)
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
    print(f"{source.name}: {source.stat().st_size:,} -> {total:,}")


def main() -> None:
    """원본 폴더의 모든 GLB를 게임용 폴더로 묶는다."""
    root = Path(__file__).resolve().parent.parent / "assets"
    (root / "models").mkdir(exist_ok=True)
    # 이름순으로 처리해 출력 순서를 고정한다
    for source in sorted((root / "models-source").glob("*.glb")):
        pack(source, root / "models" / source.name)


if __name__ == "__main__":
    main()
