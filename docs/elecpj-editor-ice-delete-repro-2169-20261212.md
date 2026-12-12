# 기존 아이스 타워의 편집 삭제 재현 (NB33, E2169)

기존 `mewsie3`의 완성 아이스 TYPE147 `(139,157)`은 아래에 TYPE157 `NoIsland`가 있다(E2168). 격리 실제 Electron 편집 화면에서 방향키로 이동하고 타워를 우클릭한 뒤 실제 `Destroy`를 눌렀다. 타워는 월드에서 사라졌지만 같은 위치의 표면 SID15260·TYPE157은 그대로 남았다. 실제 `world.destroy` 호출을 원래 함수에 그대로 위임하는 관찰 래퍼에서 타워 SID15266에 전달된 flags는 0이었다. 완성 아이스의 기존 섬 정리 분기는 `0x08000000`을 요구하므로 이 조작은 그 분기에 들어가지 않는다. 이는 해당 위치의 표면 잔류와 실제 입력 플래그에 대한 관측이며 섬 전체의 모든 타일이나 저장·재열기 결과는 아직 검사하지 않았다.

성공 관측은 `extracted/e2169-mewsie-delete8/report.json`과 `before-delete.png`·`tower-menu.png`·`after-delete.png`다. 페이지/콘솔 오류·외부 HTTP 요청은 없고 원본 fort SHA-256은 실행 전후 `e2c1779ba5749caf5b762b7a8c8a9d898fd5eac93d277d2a93013bffd0d9d0f5`였다. 별도의 새 유닛이나 다리는 배치하지 않았다. 실행은 `node elecpj/tools/smoke-editor-existing-ice.mjs <새 결과 폴더> mewsie3 --delete`다. Electron lint가 통과했다.

앞선 시도에서는 시작 화면을 누른 포인터가 지도 가장자리에 남아 카메라를 대상에서 밀어 실제 선택점이 없었다(`e2169-mewsie-delete`~`delete6`). 포인터를 지도 안쪽에 옮긴 뒤 실제 방향키로 접근해 `delete7`·`delete8`에서 대상 SID의 Pick과 우클릭 메뉴를 확인했다. 첫 성공에서 감싼 장기 `iceTower.postDestroy`는 이 Session의 실제 호출이 아니어서 기록이 비었고, `delete8`은 같은 현재 World의 `destroy` 호출을 별도로 감싸 입력 flags를 관측했다. 실패와 빈 래퍼 기록을 성공 근거로 세지 않는다.

NB33은 아직 미완료다. 편집기의 완성 아이스 삭제에만 적절한 섬 정리 플래그를 전달하고, 다른 종류·일반 게임·표면 조건을 보존하며 실제 섬 조각과 저장/재열기를 검사해야 한다.
