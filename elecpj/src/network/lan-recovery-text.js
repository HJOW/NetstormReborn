// LAN 복구 읽기의 실제 분류와 제품 UI용 여섯 언어 복구 실패 안내를 옮긴다.
// 파일 거래·캡슐 검증·소켓/VM을 실행하지 않으므로 렌더러 번들에 안전하다. 원문은 ClientLanRecovery.cpp다.
// (2026-12-09 WB04-E1872: EL-9e3b2 시작 읽기·실패 안내 — client-lan-recovery.js에서 파일 I/O 없는 부분만 분리)

// 읽기의 실제 분류다. (CPP LanRecoveryReadKind)
export const LAN_RECOVERY_READ_KINDS = Object.freeze({ Absent: 0, Legacy: 1, Ordinary: 2, LanEmpty: 3, LanMods: 4, Blocked: 5 });

// 제품 UI에는 기술 상세 대신 여섯 언어 복구 실패 안내를 표시한다. (CPP LanRecoveryFailureBody 그대로)
export function lanRecoveryFailureBody(language) {
    switch (language) {
        case 7: return '저장된 전투 구성으로 복구할 수 없습니다. 로그에서 원인을 확인해 주세요.';
        case 2: return 'Impossible de reprendre cette bataille avec sa configuration enregistrée. Consultez le journal.';
        case 3: return 'Diese Schlacht kann mit der gespeicherten Konfiguration nicht fortgesetzt werden. Siehe Protokoll.';
        case 4: return 'No se puede reanudar esta batalla con la configuración guardada. Consulta el registro.';
        case 5: return '保存された構成で戦闘を再開できません。ログで原因を確認してください。';
        default: return 'This battle cannot be resumed with its saved configuration. Check the log for details.';
    }
}
