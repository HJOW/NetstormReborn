// 큰 해상도의 명시 허용과 native 세 설정의 한 번 저장을 검사한다.
import test from 'node:test';
import assert from 'node:assert/strict';
import * as codec from '../src/host/options-codec.js';
import { UPSCALE_RESOLUTIONS, logicalResolution } from '../src/platform/screen-resolutions.js';
import { Config, ConfigRegistry } from '../../webpj/www/assets/config.js';
import { decodeOriginalText } from '../../webpj/www/assets/text-encoding.js';

test('업스케일 12개는 명시 허용 시에만 세 키를 함께 저장하고 기본 읽기는 작은 크기로 복구한다', () => {
    const original = codec.encodeOptionsText('mQdsT\r\n// keep\r\nfsr1="0"\r\nUnknown="yes"\r\n');
    // CPP 목록의 모든 큰 출력과 대응 논리 크기를 독립적으로 검사한다.
    for (const { width, height } of UPSCALE_RESOLUTIONS) {
        assert.throws(() => codec.writeDisplayOptions(original, width, height), /해상도/u);
        const encoded = codec.writeDisplayOptions(original, width, height, true), config = new Config(new ConfigRegistry()); config.loadBytes(encoded, decodeOriginalText);
        assert.deepEqual(codec.readDisplayOptions(encoded, true), { width, height }); assert.deepEqual(codec.readDisplayOptions(encoded), logicalResolution({ width, height }));
        assert.equal(config.getRaw('SCREENW'), String(width)); assert.equal(config.getRaw('SCREENH'), String(height)); assert.equal(config.getRaw('fsr1'), '1'); assert.equal(config.getRaw('Unknown'), 'yes'); assert.match(config.text, /\/\/ keep/u); config.dispose();
    }
    assert.equal(codec.readUpscaleOption(original), false);
});

test('잘못된 허용 값과 목록 밖 크기를 거부하고 일반 크기는 수동 확대 선택을 보존한다', () => {
    const selected = codec.writeUpscaleOption(null, true);
    assert.throws(() => codec.readDisplayOptions(selected, 1), TypeError); assert.throws(() => codec.writeDisplayOptions(selected, 1920, 1080, 'true'), TypeError);
    assert.throws(() => codec.writeDisplayOptions(selected, 1900, 1080, true), /해상도/u); assert.equal(codec.readUpscaleOption(codec.writeDisplayOptions(selected, 1280, 720, true)), true);
    assert.deepEqual(codec.readDisplayOptions(codec.writeDisplayOptions(selected, 1280, 720, true), true), { width: 1280, height: 720 });
});
