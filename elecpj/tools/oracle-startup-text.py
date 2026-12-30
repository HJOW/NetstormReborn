"""Windows CRT의 고정소수점/폭/부호 출력을 수집한다. 원본 게임 실행/분석은 하지 않는다."""
import ctypes
import hashlib
import json
import pathlib
import platform
import struct
import sys

# 현재 Windows의 기존 msvcrt _snprintf를 사용한다. 게임 DLL/EXE를 로드하지 않는다.
crt = ctypes.CDLL('msvcrt')
snprintf = crt._snprintf
snprintf.restype = ctypes.c_int
# 실제 시작 검사가 제공하는 float32 승격 값과 문자열 두 인자만 사용한다.
values = [0.0, -0.0, 0.001, 0.005, 0.05, 0.15, 0.25, 1.25, 1.75, 2.25, 2.35, 3.05, 9.95, 10.0, 44.95, -0.01, -1.25]
patterns = ['%2.1f %s', '%08.1f %s', '%+8.1f %s', '%#3.0f %s', '%-8.2f %s', '%.6f %s']
rows = ['# Windows msvcrt _snprintf 참조; 원본 게임/PE 오라클이 아님', '# float32bits\tpattern\tUTF-8 output hex']
for value in values:  # 동일한 float32 비트를 저장하고 double로 승격해 varargs에 전달한다.
    # float 값을 리틀 엔디언 32비트 바이트로 만든다.
    packed = struct.pack('<f', value)
    # 32비트로 반올림한 값을 다시 읽어 C 함수에 넘길 double 값으로 쓴다.
    promoted = struct.unpack('<f', packed)[0]
    for pattern in patterns:  # 허용된 f/s 두 인자 종류만 C 함수에 전달한다.
        # _snprintf 결과를 받을 512바이트 버퍼다.
        output = ctypes.create_string_buffer(512)
        # CRT의 _snprintf를 호출해 쓴 글자 수를 받는다.
        count = snprintf(output, ctypes.c_size_t(len(output)), pattern.encode('ascii'), ctypes.c_double(promoted), ctypes.c_char_p(b'Buttons'))
        if count < 0 or count >= len(output):
            raise RuntimeError('CRT 참조 출력 길이 오류')
        rows.append(packed.hex() + '\t' + pattern + '\t' + output.value.hex())
# 출력 위치를 명시해 같은 참조 자료를 재수집할 수 있다.
destination = pathlib.Path(sys.argv[1])
destination.parent.mkdir(parents=True, exist_ok=True)
destination.write_text('\n'.join(rows) + '\n', encoding='utf-8', newline='\n')
# 현재 DLL/수집기·LF 정규화 자료의 해시를 함께 기록해 참조와 메타데이터가 어긋나지 않게 한다.
get_module = ctypes.windll.kernel32.GetModuleFileNameW
get_module.argtypes = [ctypes.c_void_p, ctypes.c_wchar_p, ctypes.c_uint]
module_path = ctypes.create_unicode_buffer(32768)
get_module(crt._handle, module_path, len(module_path))
# 로드된 CRT DLL의 파일 경로다.
runtime = pathlib.Path(module_path.value)
# 참조 자료의 수집 환경, CRT 해시, 행 수를 담는 메타데이터다.
metadata = {'kind': 'Windows CRT reference, not original game oracle', 'host': platform.node(), 'platform': platform.platform(), 'runtime': str(runtime), 'runtimeSha256': hashlib.sha256(runtime.read_bytes()).hexdigest(), 'function': '_snprintf', 'input': 'float32 little-endian promoted to double; fixed f/s patterns', 'rows': len(rows) - 2, 'newline': 'LF', 'sha256': hashlib.sha256(destination.read_bytes()).hexdigest(), 'collector': 'elecpj/tools/oracle-startup-text.py'}
destination.with_suffix(destination.suffix + '.json').write_text(json.dumps(metadata, ensure_ascii=False, indent=2) + '\n', encoding='utf-8', newline='\n')
print(str(destination), len(rows) - 2)
