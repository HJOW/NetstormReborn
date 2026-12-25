// R의 최초/재해석 설정 부모를 같은 전용 Config/파일명 고리·현재 연결/네트워크 전역에 접합한다. 근거: cpppj/src/root/Configuration.cpp/.h.
import { asciiLower, configParseLong } from '../../../webpj/www/assets/config.js';
import { interpretRootMode } from './connection-state.js';

// 원문 setup.cfg 탐색의 여섯 상대 경로이며 성공 후 남은 후보는 조회하지 않는다.
const SEARCH_PATHS = Object.freeze(['.\\', '.\\d\\', '..\\d\\', '..\\..\\d\\', '..\\', '..\\..\\']);

// 최초 PE 초기값과 BSS0/NULL을 구별한다. 같은 객체를 재해석/서버 리셋에도 유지한다.
export function createRootOptions() {
    return { useIPAsLanProtocol: 0, traceLevel: 29, throwOnAssert: 1, flushAfterTrace: 0, killLowVersions: 0, traceToStdErr: 0,
        basePort: 0, telnetPort: 6801, broadcastPort: 0, autoBanCheaters: 1, spamTime: 2, spamCount: 3, fakeBattles: 0, fakePlayers: 0, battleDeadTime: 0,
        badMajorVersion: 6, badMinorVersion: 0, legacyLimitPirates: 1, challengeStatesPerProcess: 0, multiLineLimit: 6, diagnosticTimeout: 90, useIPReplace: 0,
        keepAliveTimeout: 0, keepAliveFrequency: 15, groupByLevel: 0, maxPlayers: 0, mod: null, ipReplace: null, ipFind: null, adminContact: null,
        badVersionMessage: null, badVersionNoBattle: null, clientAdmin: '', password: '', recordFile: '', rootServersChecksum: 0 };
}

// 실제 원문 선택 장치가 없으면 앞선 옵션 쓰기를 보존하고 중단한다.
function need(device) { if (typeof device !== 'function') throw new Error('R 설정의 선택된 실제 장치 미연결'); return device; }
// C문자열과 현대 CPP UTF-8 std::string의 바이트 폭을 구별해 검사한다.
function cstring(value) { return String(value).split('\0', 1)[0]; }
// 현재 UTF-8 소유 문자열의 바이트 수이며 경계 실패를 문자 수로 통과시키지 않는다.
function byteLength(value) { return new TextEncoder().encode(value).length; }

// 실제 현재 전역만 빌린다. 생성은 옵션 최초값만 만들고 파일/환경/설정 callback을 실행하지 않는다.
export class RootConfiguration {
    // 장기 ConfigInterface/고리·연결/네트워크와 외부 파일/관리/기록/진단 장치다.
    #config; #names; #connections; #network; #hooks; #values = createRootOptions(); #dataPrefix = ''; #installed = false;
    // 같은 전용 ConfigStore를 모든 실제 서버 부모와 공유한다.
    constructor(config, names, connections, network, hooks = {}) { this.#config = config; this.#names = names; this.#connections = connections; this.#network = network; this.#hooks = hooks; }
    // 현재 옵션과 탐색 완료 경로만 빌린다. 사본이나 별도 설정을 만들지 않는다.
    values() { return this.#values; }
    // 성공한 Load 마지막에서만 확정되는 실제 dataPrefix다.
    dataPrefix() { return this.#dataPrefix; }
    // Root 응답 장치도 재해석 뒤의 같은 세 DWORD를 읽는다.
    directory() { const values = this.#values; return { get groupByLevel() { return values.groupByLevel; }, get maxPlayers() { return values.maxPlayers; }, get rootServersChecksum() { return values.rootServersChecksum; } }; }
    // 선택된 원문 ConfigInterface 진단이며 복귀하면 현재 값을 다시 읽는다.
    #assert(expression, line) { need(this.#hooks.assertion)(expression, 'c:\\ns\\o\\configinterface.cpp', line); }
    // 조회 직전 유효성/치환과512BYTE 지역 경계를 사용한다.
    #read(key, line) {
        if (!this.#config.configuration.isValid()) this.#assert('theConfiguration.isValid()', line);
        const found = this.#config.configuration.get(key); if (found === null || found === undefined) return null;
        const text = cstring(found); if (byteLength(text) >= 512) throw new RangeError('R 설정의 실제512BYTE 지역 문자열 범위'); return text;
    }
    // 키가 없으면 현재 값을 유지하고 있으면 원문 atol32를 사용한다.
    #readInt(key, current) { const text = this.#read(key, 462); return text === null ? current : configParseLong(text); }
    // 대소문자를 구분하는 현재 문자열 읽기다.
    #readString(key, current) { const text = this.#read(key, 473); return text === null ? current : text; }
    // 빈 옵션과 ASCII 대소문자만 다른 값은 기존 NULL/할당 문자열을 유지한다.
    #readAllocated(key, current) { const text = this.#readString(key, ''); return !text || (current !== null && byteLength(current) === byteLength(text) && asciiLower(current) === asciiLower(text)) ? current : text; }
    // 연속 원문 정수 읽기를 현재 대상에 같은 순서로 적용한다.
    #ints(target, pairs) { for (const [key, field] of pairs) target[field] = this.#readInt(key, target[field]); } // 각 키의 실패 앞선 쓰기는 그대로 남는다.
    // 연속 선택 문자열도 각 실제 조회 직후 같은 현재 옵션에 반영한다.
    #allocated(pairs) { for (const [key, field] of pairs) this.#values[field] = this.#readAllocated(key, this.#values[field]); }
    // 같은 고리를 사용해 각 지역 경로를 재사용 전에 즉시 소유 복사한다.
    #name(prefix, file) { return String(this.#names.format([{ kind: -2, text: prefix }, { kind: -3, text: file }])); }
    // setup 탐색→환경 이름→원문 아홉 Load 인자와 변경 callback을 구성한다.
    #load(root) {
        let prefix = 'd\\', found = false;
        // 정규화한 후보만 probe에 보내고 성공 후에는 원래 고리 뷰의 현재 내용을 FileSpec에 사용한다.
        for (const path of SEARCH_PATHS) {
            const formatted = this.#names.format([{ kind: -2, text: root }, { kind: -2, text: path }, { kind: -3, text: 'setup.cfg' }]), candidate = String(formatted).replaceAll('/', '\\');
            if (!need(this.#hooks.probe)(candidate)) continue;
            const spec = this.#config.query(formatted);
            try { const directory = this.#names.directory(spec.text), device = this.#names.device(spec.text); prefix = String(this.#names.format([{ kind: -1, text: device }, { kind: -2, text: directory }])); } finally { spec.close(); }
            found = true; break;
        }
        if (!found) this.#assert('i<COUNTOF(searchPaths)', 195);
        let identity = need(this.#hooks.environment)('IDENTITY'); if (identity === null || identity === undefined || !cstring(identity)) identity = need(this.#hooks.environment)('USER');
        let identityName = ''; if (identity !== null && identity !== undefined && cstring(identity)) identityName = String(this.#names.format([{ kind: -2, text: prefix }, { kind: -3, text: identity }, { kind: -4, text: '.cfg' }]));
        const options = this.#name(prefix, 'options.cfg'), user = this.#name(prefix, 'user.cfg'), dev = this.#name(prefix, 'dev.cfg'), setup = this.#name(prefix, 'setup.cfg');
        this.#name(prefix, 'demo.cfg'); const guild = this.#name(prefix, 'guild.cfg'); // demo도 고리 한 칸을 쓰지만 실제 Load에 넣지 않는다.
        this.#config.onChanged = () => this.interpret(); this.#installed = true;
        this.#config.load(['', 'MAJOR_VERSION=10;MINOR_VERSION=71;version="v10.71";', '@', identityName, user, options, dev, guild, setup]); this.#dataPrefix = prefix;
    }
    // blacklist/ipban/chatlist/guild/guildreq/filter를 실제 관리자가 읽은 뒤 현재 재해석 대상만 바꾼다.
    interpret() {
        const values = this.#values; need(this.#hooks.reloadModeration)();
        this.#ints(values, [['multlinelimit','multiLineLimit'],['rootServerTraceLevel','traceLevel'],['rootServerThrowExceptionOnAssert','throwOnAssert'],['rootServerFlushAfterTrace','flushAfterTrace'],['rootServerTraceToStdErr','traceToStdErr']]);
        this.#ints(this.#network, [['rootServerRootTransceiverTimeout','mainTimeout'],['rootServerPendingTransceiverTimeout','pendingTimeout'],['rootServerChalTransceiverTimeout','challengeTimeout']]);
        this.#ints(values, [['rootDiagTimeout','diagnosticTimeout'],['useipreplace','useIPReplace']]); this.#allocated([['chalipreplace','ipReplace'],['chalipfind','ipFind']]);
        const admin = this.#readAllocated('clientadmin', null); if (admin === null) throw new RangeError('R clientadmin 원문 NULL strcpy의 물리 읽기 거부'); values.clientAdmin = admin;
        this.#ints(values, [['chalServerBattleDeadTime','battleDeadTime']]); this.#allocated([['chalServerMOD','mod'],['chalServerAdminContact','adminContact'],['chalServerBadVersionMessage','badVersionMessage'],['chalServerBadVerNoBattle','badVersionNoBattle']]);
        this.#ints(values, [['chalServerBadMajorVersion','badMajorVersion'],['chalServerBadMinorVersion','badMinorVersion']]); values.password = this.#readString('chalServerPassword', values.password);
        this.#ints(values, [['chalServerLimitPirates','legacyLimitPirates'],['chalServerGroupByLevel','groupByLevel'],['chalKeepAliveTimeout','keepAliveTimeout'],['chalKeepAliveFreq','keepAliveFrequency'],['maxChalPlayersPerZone','maxPlayers']]); values.maxPlayers = Math.max(0, Math.min(39, values.maxPlayers));
    }
    // 최초 전용 포트/모드를 읽고 재해석과 원문 로그/기록 열기 순서를 이어 간다.
    startup(root) {
        this.#load(root); this.interpret(); const values = this.#values;
        this.#ints(values, [['useIPAsLanProtocol','useIPAsLanProtocol'],['rootServerTraceLevel','traceLevel']]); need(this.#hooks.log)(0, 'TraceLevel=' + values.traceLevel + '\n');
        this.#ints(values, [['rootServerThrowExceptionOnAssert','throwOnAssert'],['rootServerFlushAfterTrace','flushAfterTrace'],['chalServerKillLowVersions','killLowVersions']]); need(this.#hooks.log)(0, 'chalServerKillLowVersions=' + values.killLowVersions + '\n'); need(this.#hooks.log)(0, 'FlushAfterTrace=' + values.flushAfterTrace + '\n');
        this.#ints(values, [['rootServerTraceToStdErr','traceToStdErr'],['rootServerBasePort','basePort'],['rootTelnetPort','telnetPort'],['rootServerBroadcastPort','broadcastPort']]); this.#ints(this.#network, [['rootServerShutdownTime','emptyExitTimeout']]); this.#ints(values, [['autobancheaters','autoBanCheaters']]);
        this.#ints(this.#network, [['rootServerRootTransceiverTimeout','mainTimeout'],['rootServerPendingTransceiverTimeout','pendingTimeout'],['rootServerChalTransceiverTimeout','challengeTimeout']]); values.recordFile = this.#readString('rootServerZacketRecordFile', values.recordFile);
        if (byteLength(values.recordFile) >= 80) throw new RangeError('R 기록 파일 이름의 실제80BYTE 전역 범위'); if (values.recordFile) need(this.#hooks.openRecord)(values.recordFile);
        this.#ints(values, [['ChalSpamTime','spamTime'],['ChalSpamNum','spamCount'],['chalServerMakeFakeBattles','fakeBattles'],['chalServerMakeFakePlayers','fakePlayers'],['chalServerBattleDeadTime','battleDeadTime']]);
        this.#allocated([['chalServerMOD','mod'],['chalServerAdminContact','adminContact'],['chalServerBadVersionMessage','badVersionMessage'],['chalServerBadVerNoBattle','badVersionNoBattle']]);
        this.#ints(values, [['chalServerBadMajorVersion','badMajorVersion'],['chalServerBadMinorVersion','badMinorVersion']]); values.password = this.#readString('chalServerPassword', values.password); this.#ints(values, [['chalServerLimitPirates','legacyLimitPirates']]);
        this.#connections.challengeStateCount = this.#readInt('rootServerNumChalStatesWIN32', this.#connections.challengeStateCount); need(this.#hooks.log)(0, 'rootServerNumChalStates = ' + this.#connections.challengeStateCount + '\n'); this.#ints(values, [['rootServerNumChalStatesPerProcess','challengeStatesPerProcess']]);
        interpretRootMode(this.#connections, (key, current) => this.#readInt(key, current));
        // 다른 네트워크 참가자를 받을지 읽는다. 값이 없으면 받고 0이면 LAN 한정이다. cpppj R.exe는 같은 키를 쓰지만 기본이 0이다(2026-12-26 사용자 결정, EL-RMT-03).
        this.#connections.allowRemoteConnections = this.#readInt('rootAllowRemoteConnections', 1) !== 0; need(this.#hooks.log)(0, 'RemoteConnections=' + (this.#connections.allowRemoteConnections ? 1 : 0) + '\n');
    }
    // 자신이 등록한 변경 통지만 원문 위치에서 반납한다. ConfigStore 자체의 수명은 최종 owner가 관리한다.
    dispose() { if (this.#installed) this.#config.onChanged = null; this.#installed = false; }
}
