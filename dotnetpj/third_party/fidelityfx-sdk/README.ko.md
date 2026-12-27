# FidelityFX SDK v1.1.4 실행 파일

dotnetpj가 Windows x64에서 FSR 3.1로 화면을 확대할 때 쓰는 AMD의 서명된 DLL이다. 게임 소스나 빌드 도구가 아니며 고치지 않았다.

| 파일 | 쓰는 곳 | 크기 | SHA-256 |
| --- | --- | --- | --- |
| `amd_fidelityfx_vk.dll` | Vulkan 출력 | 9,332,432 | `a1624cc4238fef046f30c4d80ce3f47be63fc5f5373f49e3ee9edb9960f54c78` |
| `amd_fidelityfx_dx12.dll` | DirectX 12 출력 | 6,675,664 | `12a5081257ec95b0b53ad51b4a87fb3c03f97fe0bbb59f9496968f8d50ef93a6` |
| `LICENSE.txt` | 라이선스(MIT) | 1,115 | `82cf74fc23885107c7f69249ac3f1dac55898ff68320eb2c753984cae6b2d78a` |

- 출처: <https://github.com/GPUOpen-LibrariesAndSDKs/FidelityFX-SDK/tree/v1.1.4/PrebuiltSignedDLL> (2026-12-28 받음, 두 파일 모두 `Advanced Micro Devices`의 유효한 디지털 서명)
- 배포 ZIP에는 실행 파일 옆에 DLL 두 개, `licenses/FidelityFX-SDK-LICENSE.txt`에 라이선스를 넣는다.
- 소스 배포본에는 DLL을 넣지 않는다. DLL이 없어도 빌드와 실행이 되고, 확대는 FSR 1.0으로 한다. 직접 빌드하는 사람은 위 주소에서 받아 이 폴더에 두면 된다.
