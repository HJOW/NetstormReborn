# -*- coding: utf-8 -*-
"""여섯 언어의 인트로 자막을 실제 창에서 확인하는 도구다.

사용: python -X utf8 dotnetpj/tools/exp_intro_subtitles.py <결과폴더> [언어,언어...] [가로x세로,...] [full]
첫 실행(intro=0)과 메인 메뉴의 Intro 단추로 두 번 재생하며, 한 줄·두 줄·대사 없는 구간의 화면을 PNG로 남기고
자막 줄 수·흰 글자의 범위·영상 표시 시각과 소리 시각의 차이를 찍는다. full을 주면 첫 재생을 자연 종료까지 기다린다.
실제 시계로 돌고 소리는 제출 사본에서만 0으로 바꾼다(--mute-audio). 2026-12-29 DN 2.494(DN-SUB-03)에서 추가했다.
"""
import base64, io, json, sys, time
from pathlib import Path
from PIL import Image
from exp_mcp import Game

# 영상 자막이 있는 언어 집합이다.
SUBTITLED = {'korean', 'japanese', 'french', 'spanish'}
FRAME = 0.06666  # 영상 한 프레임의 길이(초)다.
# (이름, 이 프레임부터, 이 프레임 앞까지, 기대 줄 수)다. 언어마다 줄 수가 다른 구간은 None으로 두고 1~2줄인지만 본다.
POINTS = [('before', 0, 12, 0), ('one', 14, 47, 1), ('two', 95, 134, 2), ('gap', 137, 142, 0)]


# 게임 상태에서 재생 중인 영상 정보를 돌려주는 함수이다.
def movie(game): return json.loads(game.call('netstorm_status')).get('movie')


def margin(game):
    """현재 화면의 영상 아래 여백에서 글자 픽셀 범위와 수를 잰다."""
    image = Image.open(io.BytesIO(base64.b64decode(game.image))).convert('RGB'); width, height = image.size
    below = (height - 320) // 2 + 320; mask = image.crop((0, below, width, height)).convert('L').point(lambda v: 255 if v > 40 else 0); box = mask.getbbox()
    return width, height, below, box, sum(1 for v in mask.tobytes() if v)


def play(game, name, language, failures):
    """재생 한 번에서 네 지점을 확인하고 표본의 소리 차이를 모은다."""
    drift = []
    for point, first, last, expected in POINTS:
        # 원하는 구간에 들어올 때까지 실제 시계로 기다린다.
        while (state := movie(game)) and (state['frame'] is None or state['frame'] < first): game.wait(1)
        if not state: failures.append(f'{name}/{point}: 영상이 먼저 끝남'); return drift
        answer = json.loads(game.call('netstorm_screenshot')); state = answer['movie']; (game.out / f'{name}-{point}.png').write_bytes(base64.b64decode(game.image))
        width, height, below, box, ink = margin(game); want = expected if language in SUBTITLED else 0
        if state['audio_seconds'] is not None: drift.append(state['audio_seconds'] - state['frame'] * FRAME)
        ok = first <= state['frame'] < last and (state['subtitle_lines'] == want or (want == 2 and language in SUBTITLED and state['subtitle_lines'] >= 1)) and (ink > 0) == (want > 0)
        # 글자는 여백 안에 있고 좌우 여유가 비슷해야 한다.
        if box: ok = ok and box[1] > 0 and box[3] < height - below and abs(box[0] - (width - box[2])) <= 6 and box[0] >= 8
        print(f'{name}/{point}: 프레임 {state["frame"]} 줄 {state["subtitle_lines"]} 여백 {box} 글자픽셀 {ink} 소리차 {drift[-1] * 1000 if drift else float("nan"):.0f}ms {"통과" if ok else "실패"}')
        if not ok: failures.append(f'{name}/{point}')
    return drift


def main():
    """언어와 해상도 조합마다 새 사용자 폴더로 게임을 열어 두 번 재생한다."""
    out = Path(sys.argv[1]); languages = (sys.argv[2] if len(sys.argv) > 2 else 'korean,japanese,french,spanish,english,german').split(',')
    sizes = [tuple(map(int, item.split('x'))) for item in (sys.argv[3] if len(sys.argv) > 3 else '640x480,1280x720').split(',')]; full = 'full' in sys.argv; failures, drifts = [], []
    # 화면 크기마다 인트로 자막을 시험한다.
    for size in sizes:
        # 지정한 언어를 하나씩 실행해 영상 자막을 확인한다.
        for language in languages:
            name = f'{language}-{size[0]}'
            with Game('dn', out / name, lang=language, size=size, extra=('--set', 'intro=0')) as game:
                # 시작 그림과 로딩이 끝나 첫 실행 영상이 열릴 때까지 기다린다.
                deadline = time.time() + 60
                # 첫 영상이 열리거나 60초가 지날 때까지 기다린다.
                while not movie(game) and time.time() < deadline: game.wait(2)
                drifts += play(game, 'first', language, failures)
                if full:
                    # 남은 대사를 지나 스스로 끝나는지 본다.
                    lines = set()
                    # 영상이 끝날 때까지 프레임과 자막 줄 수를 모은다.
                    while state := movie(game): lines.add((state['frame'], state['subtitle_lines'])); game.wait(3)
                    print(f'{name}: 자연 종료, 마지막 {max(lines)}, 자막 프레임 표본 {sum(1 for _, count in lines if count)}'); (game.out / 'lines.json').write_text(json.dumps(sorted(lines)))
                else: game.act(('esc', ''), wait=20)
                if movie(game): failures.append(name + ': 끝나지 않음')
                game.wait(40); game.shot('menu'); game.act(('click-if', 'Intro'), wait=2)
                drifts += play(game, 'again', language, failures)
                game.act(('right', f'screen:{size[0] // 2},{size[1] // 2}'), wait=30)
                if movie(game): failures.append(name + ': 다시 재생이 끝나지 않음')
                game.shot('menu2')
            print(name, '종료 코드', game.exit)
            if game.exit: failures.append(name + f': 종료 {game.exit}')
    print('소리 차이 최대(ms)', max(map(abs, drifts), default=0) * 1000, '표본', len(drifts)); print('실패', failures); return bool(failures)


if __name__ == '__main__': sys.exit(main())
