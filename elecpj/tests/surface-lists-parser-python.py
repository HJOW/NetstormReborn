"""합성 표본으로 표면 목록 판독기의 폭·손상·선언을 검사한다."""
import sys
import unittest
from pathlib import Path

# 같은 저장소의 실제 판독기만 읽는다.
sys.path.insert(0,str(Path(__file__).resolve().parents[1] / "tools"))
from cpp_surface_lists_observation import LISTS, parse_surface_lists, split_surface_lists_sidecar


class SurfaceListsParserTests(unittest.TestCase):
    """정적 순서와 모든 값의 입력 검증을 확인한다."""
    def setUp(self):
        """독립 합성 표본을 만들며 실제 LAN 수집으로 취급하지 않는다."""
        rows=[["netstorm_surface_lists","1"],["registry","20"]+["0"]*20]
        for name,capacity in LISTS:  # 고정 목록마다 전체 저장소를 포함한다.
            rows.append(["list",name,"0",str(capacity)]+["0"]*capacity)
        rows.append(["islands","3204","00"*3204])
        self.text="\n".join("\t".join(row) for row in rows)+"\n"

    def test_roundtrip_and_invalid(self):
        """유효한 원문을 보존하고 줄·폭·값 손상을 거부한다."""
        self.assertEqual(parse_surface_lists(self.text),self.text)
        maximum=self.text.replace("list\tfactories\t0\t500","list\tfactories\t4294967295\t500",1)
        self.assertEqual(parse_surface_lists(maximum),maximum)  # 비활성·손상 count도 원문으로 남긴다.
        with self.assertRaises(ValueError):
            parse_surface_lists(maximum.replace("4294967295","4294967296",1))
        # 잘리거나 개수·값이 어긋난 표면 목록 원문은 모두 ValueError인지 확인한다.
        for bad in (self.text[:-1],self.text.replace("registry\t20","registry\t19",1),self.text.replace("list\tfactories\t0\t500","list\tfactories\t0\t499",1),self.text.replace("islands\t3204\t00","islands\t3204\tgg",1)):
            with self.assertRaises(ValueError):
                parse_surface_lists(bad)

    def test_sidecar_declarations(self):
        """같은 요청의 마지막 꼬리만 분리하고 선언 누락·중복을 거부한다."""
        self.assertEqual(split_surface_lists_sidecar("before\n"+self.text,True),("before\n",self.text))
        self.assertEqual(split_surface_lists_sidecar("before\n",False),("before\n",None))
        # 선언과 실제 부록 유무가 다르거나 부록이 중복되면 거부하는지 확인한다.
        for bad,enabled in ((self.text,False),("before\n",True),(self.text+self.text,True)):
            with self.assertRaises(ValueError):
                split_surface_lists_sidecar(bad,enabled)


if __name__=="__main__":
    unittest.main()
