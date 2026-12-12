"""PNG 화면을 RGBA로 읽거나 C++ RGBA와 PNG의 픽셀 오차를 계산한다.

사용: python compare-fsr-image.py decode <입력 PNG> <새 RGBA>
      python compare-fsr-image.py compare <기준 RGBA> <출력 PNG>
Pillow와 NumPy가 필요하며 원본 이미지는 변경하지 않는다.
"""
import json
import sys
from pathlib import Path

import numpy as np
from PIL import Image


# RGBA 원시 바이트를 새 파일에 저장하거나 C++ 결과와 색상 오차를 집계한다.
def main():
    if len(sys.argv) != 4 or sys.argv[1] not in ("decode", "compare"):
        raise SystemExit("decode <PNG> <새 RGBA> 또는 compare <RGBA> <PNG>가 필요합니다")
    mode, first, second = sys.argv[1:]
    png = Path(first if mode == "decode" else second)
    with Image.open(png) as source:
        image = np.array(source.convert("RGBA"), dtype=np.uint8)
    height, width, _channels = image.shape
    if mode == "decode":
        with Path(second).open("xb") as output:
            output.write(image.tobytes())
        print(json.dumps({"width": width, "height": height, "alpha_min": int(image[:, :, 3].min())}))
        return
    raw = Path(first).read_bytes()
    if len(raw) != width * height * 4:
        raise ValueError("기준 바이트 수가 PNG 크기와 다릅니다")
    reference = np.frombuffer(raw, dtype=np.uint8).reshape(height, width, 4)
    difference = np.abs(image[:, :, :3].astype(np.int16) - reference[:, :, :3].astype(np.int16))
    histogram = np.bincount(difference.ravel(), minlength=256)
    y, x, channel = np.unravel_index(np.argmax(difference), difference.shape)
    large_pixels = np.any(difference > 16, axis=2)
    # 가장자리 100픽셀을 제외한 큰 차이도 따로 세어 위치 편향을 살핀다.
    interior_large = int(np.count_nonzero(large_pixels[100:-100, 100:-100])) if width > 200 and height > 200 else 0
    print(json.dumps({
        "width": width, "height": height,
        "rgb_mean_absolute_error": float(difference.mean()),
        "rgb_max_absolute_error": int(difference.max()),
        "rgb_values_over_7": int(histogram[8:].sum()),
        "rgb_values_over_16": int(histogram[17:].sum()),
        "rgb_values": int(difference.size),
        "pixels_any_difference": int(np.count_nonzero(np.any(difference != 0, axis=2))),
        "max_location_xy_channel": [int(x), int(y), int(channel)],
        "max_values_png_cpp": [int(image[y, x, channel]), int(reference[y, x, channel])],
        "pixels_over_16_interior": interior_large,
        "pixels_over_16_edge_100": int(np.count_nonzero(large_pixels)) - interior_large,
        "alpha_mismatches": int(np.count_nonzero(image[:, :, 3] != reference[:, :, 3])),
        "histogram_nonzero": {str(i): int(count) for i, count in enumerate(histogram) if count},
    }, ensure_ascii=False))


if __name__ == "__main__":
    main()
