# elecpj 맥 배포 스크립트와 Linux 샌드박스 안내 — WB04-E2270

EL-11의 남은 항목 가운데 Windows x64 PC(HJOW-Athlon)에서 만들 수 있는 부분을 구현했다. **맥과 이름공간 제한 Linux에서는 아직 실행하지 않았다.** EL-11d1·EL-11c3a는 완료로 표시하지 않는다.

## 맥 배포 (EL-11d1의 코드)

`elecpj/package-mac-arm64.sh [저장 ZIP 파일]`을 macOS에서 실행한다. 본체는 `elecpj/tools/package-mac.sh`다.

순서는 macOS 확인 → 저장 위치 입력(빈 값·공백은 취소) → 기존 파일 거부 → `node`·`npm`·`codesign`·`ditto` 확인 → 웹·Electron 운영 번들 → `package.mjs --platform darwin --arch arm64` → `codesign --force --deep --sign -` → `codesign --verify --deep --strict` → `ditto` ZIP → 새 이름 게시다. 공증은 하지 않는다. 글꼴과 자료를 번들에 넣은 뒤에 서명한다. ZIP은 Windows·Linux처럼 배포 폴더의 내용물(`Netstorm.app`, `licenses/`, 허가문)을 담는다. 확장 속성의 AppleDouble 파일이 번들에 섞이지 않도록 `--norsrc --noextattr`를 쓴다.

`package.mjs`도 두 가지를 고쳤다.

- 맥은 `appVersion`이 그대로 `Info.plist`의 표시 버전이 된다. 기존 값이면 `11.1.0`으로 보였으므로 맥에만 `11.01`을 넣는다.
- `verifyPackage`가 맥 번들의 `Info.plist` 버전 11.01, `CFBundleIconFile`이 가리키는 아이콘과 `app/icon.icns`의 바이트, 실행 파일의 arm64 Mach-O 머리를 확인한다.

인터넷에서 받은 ad-hoc 서명 앱은 Gatekeeper가 막는다. 받은 사람은 압축 해제 뒤 `xattr -dr com.apple.quarantine Netstorm.app`을 실행하거나, 한 번 실행을 시도한 다음 시스템 설정의 개인정보 보호 및 보안에서 열기를 허용해야 한다.

## Linux 실행 도우미 (EL-11c3a의 코드)

Linux ZIP에 `run-netstorm.sh`를 넣는다(0755, 원본은 `elecpj/tools/linux/run-netstorm.sh`). 게임을 인수 그대로 실행하고 종료코드를 보존한다. 종료가 실패이고, `chrome-sandbox`가 root 소유 setuid가 아니며, `unshare --user --map-root-user`도 실패할 때만 다음 두 명령을 한국어·영어 안내와 함께 출력한다.

```bash
sudo chown root:root '<압축 해제 폴더>/chrome-sandbox'
sudo chmod 4755 '<압축 해제 폴더>/chrome-sandbox'
```

샌드박스를 끄지 않고 `sudo`를 대신 실행하지 않는다. 게임이 정상이면 아무것도 출력하지 않는다. `./Netstorm` 직접 실행은 그대로다.

`unshare` 확인은 추정 수단이다. 실제 제한 환경에서 게임이 어떤 종료코드와 오류를 내는지, 두 명령 뒤 실행되는지는 아직 확인하지 않았다.

## 검증

- HJOW-Athlon, Windows x64, Git Bash. `tests/test_package_mac_script.py` 5/5(대역 `uname`·`npm`·`node`·`codesign`·`ditto`), `tests/test_linux_launcher.py` 3/3(대역 게임·`unshare`).
- `tests/package-mac-bundle.test.mjs` 1/1(합성 번들의 버전·아이콘·아키텍처 거부)과 기존 FSR 고지 검사 1/1. lint·`port-map --check`·`boundaries` 통과.
- `tests/test_package_linux_zip.py`는 4건 중 3건 통과, 심볼릭 링크 1건은 이 Windows 계정에 링크 생성 권한이 없어(WinError 1314) 실행되지 않았다. Linux에서 다시 실행해야 한다. E2185의 Linux 4/4는 이번 변경 전 결과다.
- WSL `Ubuntu-26.04`는 `HCS/ERROR_NO_SYSTEM_RESOURCES`로 시작하지 않았다(여유 물리 메모리 0.9~1.7GB, 원인은 추정). 이번 변경 뒤 Linux ZIP 생성·실행은 하지 않았다.

## 남은 확인

| 단위 | 필요한 것 |
| --- | --- |
| EL-11d1 | macOS에서 스크립트 실행, 서명 검사·ZIP·글꼴·아이콘 경로 확인 |
| EL-11d2 | Apple Silicon에서 압축 해제 실행(메뉴·미션·저장·종료·앱 아이콘) |
| EL-11c3a | 비특권 user namespace를 막은 Linux에서 새 ZIP의 실패·안내·두 명령 뒤 실행 확인 |
| EL-11c3b | Linux 데스크톱(WSLg 포함) 실제 창 아이콘 확인 |
| EL-11b3·c2 | Windows·Linux ARM64 장치의 실제 실행 |
