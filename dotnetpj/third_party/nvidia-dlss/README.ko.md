# NVIDIA DLSS SDK 310.9.16

dotnetpj가 Windows x64에서 DLSS로 화면을 확대할 때 쓰는 NVIDIA SDK를 두는 폴더다. **이 폴더에서 저장소에 올리는 것은 이 문서뿐이다.** SDK는 오픈소스가 아니고 단독 재배포가 금지돼 있어 `.gitignore`로 뺐다.

파일이 없어도 빌드와 실행이 된다. 그때는 옵션에 DLSS가 나오지 않고 FSR 3.1과 FSR 1.0만 쓴다.

## 받는 방법

[NVIDIA/DLSS v310.9.16](https://github.com/NVIDIA/DLSS/tree/v310.9.16)에서 아래 파일을 받아 이 폴더에 둔다. 받으면 [라이선스](https://github.com/NVIDIA/DLSS/blob/v310.9.16/LICENSE.txt)에 동의하는 것이 된다. 다음 빌드부터 `build-dlss.ps1`이 자동으로 연결 DLL을 만든다.

| 여기에 둘 이름 | 저장소의 위치 | SHA-256 |
| --- | --- | --- |
| `LICENSE.txt` | `LICENSE.txt` | `d4216e39ebef5f9b50a6712ebb37beeb5379862a67733a9999c651f21592aaf0` |
| `nvsdk_ngx_s.lib` | `lib/Windows_x86_64/x64/nvsdk_ngx_s.lib` | `7b9a5239c1145af5f645ab472aa066f9ea79db36ac819562312aae69d65f3765` |
| `nvngx_dlss.dll` | `lib/Windows_x86_64/rel/nvngx_dlss.dll` | `d00b5b0ab29c3ca101b70c3a5ecb3a01b7ef33766a3383a28a18623083e6123e` |
| `include/` | `include/`의 `nvsdk_ngx.h`, `nvsdk_ngx_vk.h`, `nvsdk_ngx_defs.h`, `nvsdk_ngx_defs_vk.h`, `nvsdk_ngx_params.h`, `nvsdk_ngx_helpers.h`, `nvsdk_ngx_helpers_d3d.h`, `nvsdk_ngx_helpers_vk.h` | |

`nvngx_dlss.dll`은 꼭 `rel` 폴더의 것을 쓴다. `dev` 폴더의 것은 화면에 개발용 표시가 나오고 배포가 금지돼 있다.

## 배포할 때

- DLL은 NVIDIA의 서명을 그대로 둔다. 배포본에는 게임과 함께만 넣고 SDK나 DLL만 따로 배포하지 않는다.
- 배포 스크립트는 DLL의 해시가 위와 같은지 확인하고 `licenses/NVIDIA-DLSS-LICENSE.txt`와 `licenses/NVIDIA-DLSS-THIRD-PARTY-NOTICES.txt`를 함께 넣는다. 제3자 고지의 원문은 `native/dlss/THIRD-PARTY-NOTICES.txt`에 있다.
- 이 SDK가 들어간 빌드는 시작 로딩 화면과 11.01 패치 크레딧에 NVIDIA 표기를 보인다.
- 상업용으로 낼 때는 먼저 NVIDIA에 알려야 한다(라이선스 부속 4).
- SDK에는 모델을 내려받는 기능이 있지만 게임은 부르지 않는다.
