# -*- coding: utf-8 -*-
"""dotnetpj 4차 로컬 MCP(--mcp) 실제 세션 점검 도구다(DN-MCP-01·03, 2026-12-24 DN 2.424 추가).

사용: python -X utf8 dotnetpj/tools/dn_mcp_smoke.py [결과폴더] [--exe 경로]
  DN Release Netstorm.exe를 --window --mcp --mute-audio로 띄우고 격리 NETSTORM_USER_DATA로
  initialize → tools/list → netstorm_status → netstorm_input(Campaign 클릭 + ESC) → netstorm_screenshot
  → netstorm_wait_frames → netstorm_report(camera_only) → netstorm_record_start/stop → netstorm_quit 를 차례로 호출하고
  응답 요약(report.json)과 화면 PNG를 결과 폴더에 남긴다. 실제 창을 띄우는 검사다(AGENTS 실행 확인 규칙).
"""
import base64
import json
import os
import subprocess
import sys
import threading
import time
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]  # 저장소 최상위다.


def main() -> int:
    """점검 순서를 실행하고 모든 단계가 통과하면 0을 돌려준다."""
    args = [a for a in sys.argv[1:] if not a.startswith('--exe')]
    exe = next((a.split('=', 1)[1] for a in sys.argv[1:] if a.startswith('--exe=')), str(ROOT / 'dotnetpj/src/Netstorm.Game/bin/Release/net10.0/Netstorm.exe'))
    output = Path(args[0] if args else ROOT / 'extracted' / f'dn-mcp-{int(time.time())}').resolve()
    output.mkdir(parents=True, exist_ok=False)
    env = dict(os.environ, NETSTORM_USER_DATA=str(output / 'user'))
    process = subprocess.Popen([exe, '--window', '--mcp', '--mute-audio', '--set', 'welcomeGiven=1;tellTips=0;autoDemo=0;intro=1'],
                               cwd=str(Path(exe).parent), env=env, stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=open(output / 'stderr.log', 'wb'))
    responses: dict = {}
    lock = threading.Condition()

    def reader() -> None:
        """stdout의 한 줄 JSON 응답을 id별로 모은다."""
        for raw in process.stdout:  # 서버가 끝날 때까지 읽는다.
            try:
                message = json.loads(raw.decode('utf-8'))
            except ValueError:
                responses.setdefault('garbage', []).append(raw.decode('utf-8', 'replace'))
                continue
            with lock:
                responses[message.get('id')] = message
                lock.notify_all()

    threading.Thread(target=reader, daemon=True).start()
    next_id = [0]

    def call(method: str, params: dict | None = None, timeout: float = 60.0) -> dict:
        """요청 하나를 보내고 같은 id의 응답을 기다린다."""
        next_id[0] += 1
        ident = next_id[0]
        process.stdin.write((json.dumps({'jsonrpc': '2.0', 'id': ident, 'method': method, 'params': params or {}}) + '\n').encode('utf-8'))
        process.stdin.flush()
        deadline = time.time() + timeout
        with lock:
            while ident not in responses:  # 응답이 올 때까지 기다린다.
                remaining = deadline - time.time()
                if remaining <= 0:
                    raise TimeoutError(f'{method} 응답 없음')
                lock.wait(remaining)
            return responses[ident]

    def tool(name: str, arguments: dict | None = None, timeout: float = 60.0) -> dict:
        """도구를 호출하고 결과 객체를 돌려준다."""
        return call('tools/call', {'name': name, 'arguments': arguments or {}}, timeout)['result']

    def text(result: dict) -> str:
        """결과의 첫 텍스트 항목이다."""
        return next(item['text'] for item in result['content'] if item['type'] == 'text')

    def save_image(result: dict, name: str) -> int:
        """결과의 PNG를 저장하고 바이트 수를 돌려준다."""
        image = next((item for item in result['content'] if item['type'] == 'image'), None)
        if image is None:
            return 0
        data = base64.b64decode(image['data'])
        (output / name).write_bytes(data)
        return len(data)

    report: dict = {'exe': exe}
    try:
        init = call('initialize', {'protocolVersion': '2025-06-18', 'capabilities': {}, 'clientInfo': {'name': 'dn-mcp-smoke', 'version': '1'}})['result']
        report['initialize'] = {'protocol': init['protocolVersion'], 'server': init['serverInfo']}
        assert init['serverInfo']['name'] == 'netstorm-dotnet'
        tools = call('tools/list')['result']['tools']
        report['tools'] = [t['name'] for t in tools]
        assert {'netstorm_status', 'netstorm_input', 'netstorm_screenshot', 'netstorm_wait_frames', 'netstorm_quit'} <= set(report['tools'])
        assert call('ping')['result'] == {}
        unknown = call('tools/call', {'name': 'nope'})
        report['unknown_tool_error'] = unknown.get('error', {}).get('code')
        wait = tool('netstorm_wait_frames', {'frames': 120, 'screenshot': True})
        report['wait'] = json.loads(text(wait))
        report['wait_png_bytes'] = save_image(wait, 'wait.png')
        status = tool('netstorm_status')
        report['status'] = json.loads(text(status))
        clicked = tool('netstorm_input', {'actions': [{'op': 'click', 'arg': 'Campaign'}], 'wait_frames': 30})
        report['click_campaign'] = {'isError': clicked['isError'], 'status': text(clicked)[:300], 'png': save_image(clicked, 'campaign.png')}
        escaped = tool('netstorm_input', {'actions': [{'op': 'esc'}], 'wait_frames': 30})
        report['esc'] = {'isError': escaped['isError'], 'png': save_image(escaped, 'after-esc.png')}
        bad = tool('netstorm_input', {'actions': [{'op': 'click', 'arg': 'NoSuchButton'}]})
        report['bad_label'] = {'isError': bad['isError'], 'text': text(bad)[:200]}
        denied = tool('netstorm_input', {'actions': [{'op': 'test-local-server-search', 'arg': 'local'}]})
        report['denied_op'] = {'isError': denied['isError'], 'text': text(denied)[:120]}
        shot = tool('netstorm_screenshot')
        report['screenshot_png_bytes'] = save_image(shot, 'screenshot.png')
        camera = tool('netstorm_report', {'camera_only': True})
        report['report_camera'] = text(camera)[:200]
        start = tool('netstorm_record_start', {'name': 'smoke', 'fps': 10})
        report['record_start'] = json.loads(text(start))
        tool('netstorm_wait_frames', {'frames': 60})
        stop = tool('netstorm_record_stop')
        report['record_stop'] = json.loads(text(stop))
        report['quit'] = text(tool('netstorm_quit'))
        report['exit_code'] = process.wait(timeout=60)
        report['garbage'] = responses.get('garbage', [])
        assert report['exit_code'] == 0 and not report['garbage']
        assert report['bad_label']['isError'] and report['denied_op']['isError'] and report['unknown_tool_error'] == -32602
        assert report['record_stop']['frames'] > 0 and report['screenshot_png_bytes'] > 0
        report['passed'] = True
    except Exception as error:  # 실패도 결과 파일에 남긴다.
        report['passed'] = False
        report['failure'] = repr(error)
        process.kill()
    (output / 'report.json').write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding='utf-8')
    print(json.dumps({k: report.get(k) for k in ('passed', 'failure', 'tools', 'exit_code')}, ensure_ascii=False))
    return 0 if report.get('passed') else 1


if __name__ == '__main__':
    sys.exit(main())
