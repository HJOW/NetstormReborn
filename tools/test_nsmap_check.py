#!/usr/bin/env python3
"""nsmap 검사 도구의 시험이다. 실행: python tools/test_nsmap_check.py (2026-12-31 CM-NSMAP-1 추가)"""
import contextlib
import io
import json
import re
import tempfile
import unittest
from pathlib import Path

import nsmap_check as tool


def quiet(call, *arguments):
    """화면 출력을 모아 (종료 코드, 출력)을 준다. (2026-12-31 CM-NSMAP-1)"""
    output = io.StringIO()
    with contextlib.redirect_stdout(output), contextlib.redirect_stderr(output):
        code = call(*arguments)
    return code, output.getvalue()


class NsmapTests(unittest.TestCase):
    """표본, 원본 맵, 공식 번역으로 규칙을 확인한다. (2026-12-31 CM-NSMAP-1)"""

    def test_samples(self):
        """공통 표본의 기대 결과가 지금 규칙과 같다."""
        code, output = quiet(tool.main, ["samples"])
        self.assertEqual(code, 0, output)

    def test_every_error_code_has_a_sample(self):
        """크기 초과를 뺀 모든 거부 코드와 모든 검사 코드에 표본이 있다."""
        source = Path(tool.__file__).read_text(encoding="utf-8")
        rejected = set(re.findall(r'NsmapError\("(\w+)"', source)) - {"tooLarge", "badScript", "exists"}
        cases = json.loads((tool.SAMPLES / "invalid" / "cases.json").read_text(encoding="utf-8"))
        self.assertEqual(rejected, set(cases.values()))
        found = {issue[1] for path in (tool.SAMPLES / "valid").glob("*.expected.json")
                 for issue in json.loads(path.read_text(encoding="utf-8"))["issues"]}
        self.assertEqual(found, set(re.findall(r'\("(?:error|warning)", "(\w+)"', source)))

    def test_too_large(self):
        """4MB를 넘으면 내용을 읽지 않고 거부한다."""
        with self.assertRaises(tool.NsmapError) as caught:
            tool.parse(b" " * (tool.MAX_BYTES + 1))
        self.assertEqual(caught.exception.code, "tooLarge")

    def test_originals(self):
        """원본 맵 433개의 지도와 기준 언어 대본이 변환 뒤에도 같다."""
        code, output = quiet(tool.main, ["originals"])
        self.assertEqual(code, 0, output)
        self.assertIn("맵 433개, 대본이 있는 맵 428개, 두 언어 이상 64개(그대로 합침 54, 일부만 10), 실패 0", output)

    def test_official_translations(self):
        """공식 미션 32개의 다섯 언어가 모두 합쳐지고 풀면 원래 대본과 같다."""
        fort = (tool.ORIGINALS / "atinit.fort").read_bytes()
        folders = {name: tool.read_folder(tool.REPO_ROOT / "assets" / "lang" / name / "d") for name in tool.LANGUAGES[1:]}
        missions = [name for name in folders["korean"] if not re.match(r"offical|tell|help|config", name)]
        self.assertEqual(len(missions), 32)
        # 미션마다 다섯 언어를 합쳤다가 다시 푼다.
        for mission in missions:
            scripts = {name: tool.decode_script(files[mission][name].read_bytes()) for name, files in folders.items()}
            document, issues = tool.convert(fort, scripts, "korean")
            self.assertEqual(issues, [], mission)
            self.assertEqual(document.default, "korean")
            for name, script in scripts.items():
                self.assertEqual(tool.loose(tool.expand(document, name)), tool.loose(script), f"{mission}.{name}")

    def test_convert_command_does_not_overwrite(self):
        """변환 명령은 기존 파일과 이미 있는 출력을 바꾸지 않는다."""
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            source = tool.SAMPLES / "convert" / "two-languages"
            # 읽을 파일 세 개만 복사한다.
            for name in ("map.fort", "map.english", "map.korean"):
                (root / name).write_bytes((source / name).read_bytes())
            arguments = ["convert", str(root / "map.fort"), str(root / "map.nsmap")]
            self.assertEqual(quiet(tool.main, arguments)[0], 0)
            self.assertEqual((root / "map.nsmap").read_bytes(), (source / "expected.nsmap").read_bytes())
            self.assertEqual(quiet(tool.main, arguments)[0], 1)
            self.assertEqual(sorted(path.name for path in root.iterdir()), ["map.english", "map.fort", "map.korean", "map.nsmap"])


if __name__ == "__main__":
    unittest.main()
