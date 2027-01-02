// webpj 이식 대응표(webpj/PORT_MAP.tsv)를 만들고 검사하며, 기준선 뒤 cpppj 변경을 보고하는 도구이다.
// 대응표의 한 행은 cpppj 기준선의 소스 묶음 하나(같은 폴더·같은 이름의 .cpp/.h/.inc, 이하 "단위")이다.
//  - cpp    : 단위의 대표 파일(저장소 기준). .cpp 가 있으면 .cpp, 없으면 .h, 그것도 없으면 .inc 이다.
//  - class  : 분류. 이 도구의 RULES 가 정하며 대응표에서 손으로 바꾸지 않는다(바꿀 때는 규칙과 사유를 고친다).
//             port(이식 대상) / adapt(창·입력·소리·파일·시계처럼 웹 대체가 필요한 플랫폼 경계) /
//             exclude-mp(LAN·멀티플레이) / exclude-edit(Edit·커스텀 맵) / exclude-host(DirectDraw·D3D11/FSR·CD·Win32·개발자 파일 출력) /
//             exclude-legacy(raw 풀 이전의 옛 단독 모델로 production 소비자가 없고 raw 구현이 대체한 단위, 2026-11-10 WB04-E246)
//  - web    : 대응 웹 모듈(webpj 기준 경로, 여럿이면 `;`). 사람이 적는다.
//  - base   : 그 단위를 웹과 대조·판정한 cpppj 커밋. 사람이 적는다(판정한 단위에서 기준선 또는 그 뒤 커밋으로 올린다).
//  - status : todo(미이식) / partial(웹 모듈이 일부만 가짐) / port(이식·L1/cpppj 검사 통과) / session(앱 수명 연결) / oracle(cpppj 오라클 비교 통과) / -(제외 분류)
//  - note   : `[규칙ID] ` 접두(도구가 씀) + 사람이 쓰는 메모(남은 범위·3.6절 판정·경계).
// 사용(저장소 루트 또는 webpj 에서):
//   node webpj/tools/port-map.mjs            → 대응표 검사 + 분류/상태 개수 + 기준선(또는 행 base) 뒤 cpppj 변경 보고. 오류가 있으면 종료 코드 1.
//   node webpj/tools/port-map.mjs --write    → 기준선 단위 목록과 규칙으로 행·분류·규칙 접두를 다시 만든다. web·base·status·사람 메모는 보존한다.
//   node webpj/tools/port-map.mjs --why 이름 → 단위 이름(예: SidPool)의 분류 규칙과 사유를 출력한다.
// 이 도구는 로컬 파일과 git 기록만 읽고 네트워크를 쓰지 않는다.
// (2026-11-06 WB02-G: LEFT_JOBS.webpj.md 3.0·3.2절 순서1의 대응표·기준선 재반영 요구로 추가)
import fs from 'node:fs';
import path from 'node:path';
import { execFileSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';

// 저장소 루트의 절대 경로이다. (2026-11-06 WB02-G)
export const REPO_ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..');

// 대응표 파일의 저장소 상대 경로이다. (2026-11-06 WB02-G)
export const MAP_PATH = 'webpj/PORT_MAP.tsv';

// 대응표 기준선 cpppj 커밋(제품1579·표시11.01)이다. 이 시점의 소스 단위마다 대응표에 한 행이 있어야 한다. 판정 근거는 LEFT_JOBS.webpj.md 3.6절에 있다.
// (2026-11-15 WB04-E513 제품1313 `225553df`, 2026-12-24 E3000: 기준선 뒤 추가된 33단위를 등록하며 제품1555 `859f2b2f2`, 2026-12-26 E3029: 개선 AI·LAN 희생 3단위를 등록하며 제품1579로 옮김)
export const BASELINE = 'f99bf84d7';
// 대응표 기준선의 cpppj 제품 번호다. 대응표 머리말에 쓴다. (2026-12-24 E3000)
export const BASELINE_PRODUCT = '1579';
// cpppj 오라클 fixture(`tests/fixtures/cpppj/candidate-225553df`)를 모은 실행 파일의 기준선이다. 대응표 기준선과 따로 두어 기존 L2/L3 근거를 보존한다.
// 오라클 시험은 이 값과 fixture의 `cpppjCommit`을 대조한다. (2026-12-24 E3000: BASELINE에서 분리)
export const ORACLE_BASELINE = '225553df';

// 대응표가 다루는 cpppj 소스 폴더이다. platform/·app/ 은 원본에 없는 새 코드(콘솔·BMP·진입점)라 대응표에 넣지 않는다. (2026-11-06 WB02-G)
export const SCOPES = Object.freeze(['cpppj/src/o', 'cpppj/src/client', 'cpppj/src/zacket']);

// 단위를 이루는 소스 확장자와 대표 파일 선택 순서이다. (2026-11-06 WB02-G)
export const EXTENSIONS = Object.freeze(['.cpp', '.h', '.inc']);

// 대응표 열 이름과 순서이다. (2026-11-06 WB02-G)
export const COLUMNS = Object.freeze(['cpp', 'class', 'web', 'base', 'status', 'note']);

// 분류 이름이다. 3.0절의 다섯 분류에 옛 모델 제외(exclude-legacy)를 더했다. (2026-11-06 WB02-G, 2026-11-10 WB04-E246: exclude-legacy 추가)
export const CLASSES = Object.freeze(['port', 'adapt', 'exclude-mp', 'exclude-edit', 'exclude-host', 'exclude-legacy']);

// 상태 이름이다. todo→partial→port→session→oracle 순서로 올리며 제외 분류는 '-' 이다. (2026-11-06 WB02-G)
export const STATUSES = Object.freeze(['todo', 'partial', 'port', 'session', 'oracle', '-']);

// 후보 기준선의 신규 단위별 판정이다. 정확한 폴더와 이름을 함께 사용해 기존 규칙과 구별한다. (2026-11-15 WB04-E512)
const REBASELINE_CLASSES = JSON.parse(fs.readFileSync(path.join(REPO_ROOT, 'webpj/tools/rebaseline-225553df.json'), 'utf8')).classes;
// 제품1555 기준선으로 옮기며 225553df 뒤 추가된 33단위의 판정이다(Mod·LAN·진단·글꼴·튜토리얼 안내 등). (2026-12-24 E3000)
const REBASELINE_1555_CLASSES = JSON.parse(fs.readFileSync(path.join(REPO_ROOT, 'webpj/tools/rebaseline-859f2b2f2.json'), 'utf8')).classes;
// 제품1579 기준선으로 옮기며 859f2b2f2 뒤 추가된 3단위(20차 개선 AI 둘, LAN 희생 안내)의 판정이다. (2026-12-26 E3029)
const REBASELINE_1579_CLASSES = JSON.parse(fs.readFileSync(path.join(REPO_ROOT, 'webpj/tools/rebaseline-f99bf84d7.json'), 'utf8')).classes;

// 경로·이름 묶음으로 분류하는 규칙이다. 위에서부터 처음 맞는 규칙을 쓴다. keys 는 단위 경로, names 는 파일 이름, pattern 은 정규식이다.
// 각 규칙의 reason 은 근거(cpppj 머리 주석·CMake 주석·호출 위치)를 줄여 쓴 것이며 상세는 docs/webpj-port-map-20261106.md 3절에 있다.
// 단독 미션이 실제로 지나는 코드는 이름이 멀티플레이 같아도 port 다(LEFT_JOBS.webpj.md 1절 경계). (2026-11-06 WB02-G)
export const RULES = Object.freeze([
    // 지식(NSInfo) 준비 창의 메타 배치·플레이어 입력·버튼 그리기는 멀티플레이/메타맵 준비 창 전용이다. 단독 미션에서는 부착이 화면 배치 없이 끝나고 원본 단독 미션 화면에도 없다(docs/webpj-nsinfo-scope-20261122.md). (2026-11-22 WB04-E1176)
    { id: 'mp-nsinfo', class: 'exclude-mp', names: ['HudNsInfoMeta', 'HudPlayerButtonDraw', 'NativeNsInfoInput', 'NativePlayerInfoInput', 'RawNsInfoContext'], reason: 'NSInfo(멀티/메타 준비 창)의 메타 배치·플레이어 입력·버튼 그리기·생성 문맥. 단독 미션에서는 화면에 나오지 않는다(E1171·E1182)' },
    // 실제 소켓(TCP/UDP) 연결의 지연 FIFO·`lag` 분포는 멀티플레이 전용이다. 내부(단독) 미션은 큐를 설치하지 않는다(cpppj ClientCampaignTransport.cpp:322, 웹 core/client-campaign-transport.js 가 이미 웹 제외로 기록). (2026-11-22 WB04-E1187)
    // 메타(챌린지) 앞단: CS 장기 포인터·메타 참가자/전투 수신기 등록·접속 상태 28~33은 메타 목록에서만 쓰인다. 단독 미션은 CS 를 만들지 않으며(웹 core/raw-campaign-session-login-front.js 가 메타 CS 를 거부) 그 수신기가 받을 메타 패킷도 로컬 서버가 보내지 않는다(docs/webpj-meta-front-scope-20261122.md). (2026-11-22 WB04-E1188)
    // 메타·일반 Sprite 표시 갱신(가상 표 0x50c9f0·0x50cc08 객체의 dirty 처리)은 단독 미션에 해당 객체가 없다: 자산 TYPE 116개 중 Sprite 로 만들어지는 TYPE 이 없고(웹·cpppj 모두 생성 경로 없음) 실제 미션 20개를 시작해 풀을 훑어도 0개다(docs/webpj-meta-sprite-scope-20261122.md). (2026-11-22 WB04-E1203)
    // Fort CoreData 읽기(004beca0)는 첫 줄이 `if (missionPost || editor) return;` 인 자연 관문이다. 웹 단독 미션은 항상 missionPost 이고 편집기는 웹 범위 밖이라 본문이 실행되지 않는다(docs/webpj-fort-core-data-gate-20261122.md). (2026-11-22 WB04-E1204)
    { id: 'mp-fort-core-data', class: 'exclude-mp', names: ['FortCoreDataLoad'], reason: 'Fort CoreData 읽기. 미션(missionPost)·편집기에서는 첫 줄에서 반환하므로 단독 웹에서 실행되지 않는다(E1204)' },
    { id: 'mp-meta-sprite', class: 'exclude-mp', names: ['ClientMetaSpriteRefresh', 'NativeMetaSpriteRefresh'], reason: '메타·일반 Sprite 객체의 표시 갱신. 단독 미션에는 이 가상 표의 객체가 없다(E1203)' },
    { id: 'mp-meta-front', class: 'exclude-mp', names: ['ClientChallengeGlobals', 'ClientMetaPacketReceivers', 'NativeMetaConnectedState'], reason: '메타(챌린지) CS 포인터·메타 참가자/전투 수신기 등록·접속 상태 28~33. 단독은 CS 가 항상 0 이다(E1188)' },
    { id: 'mp-packet-delay', class: 'exclude-mp', names: ['RawPacketDelay'], reason: '실소켓 연결 지연 FIFO·lag 분포. 내부 미션에는 큐를 설치하지 않는다(E1187)' },
    { id: 'rebaseline-port', class: 'port', keys: REBASELINE_CLASSES.port, reason: '후보 기준선의 단독 공통 또는 스커미시 이식 경로(E498~E505)' },
    { id: 'rebaseline-adapt', class: 'adapt', keys: REBASELINE_CLASSES.adapt, reason: '후보 기준선의 웹 플랫폼 대체 경계(E498~E505)' },
    { id: 'rebaseline-edit', class: 'exclude-edit', keys: REBASELINE_CLASSES['exclude-edit'], reason: '후보 기준선의 편집기 전용 경로(E498~E505)' },
    { id: 'rebaseline-mp', class: 'exclude-mp', keys: REBASELINE_CLASSES['exclude-mp'], reason: '후보 기준선의 LAN·멀티플레이 전용 경로(E498~E505)' },
    { id: 'rebaseline-host', class: 'exclude-host', keys: REBASELINE_CLASSES['exclude-host'], reason: '후보 기준선의 호스트 전용 경로(E498~E505)' },
    // 225553df 뒤 cpppj가 더한 33단위(제품1555 기준선, E3000)다. 웹 모듈이 있는 단독/공통 기능은 port, 웹 플랫폼 대체(외장 비트맵 글꼴·설정 초기화 저장소)는 adapt,
    // LAN·MOD LAN 복구/입장/전투 묶음과 내용 삭제 복제는 exclude-mp, CPP 검사 전용 진단(다리 복구·패킷 실행 장부)은 exclude-host다. (2026-12-24 E3000)
    { id: 'rebaseline1555-port', class: 'port', keys: REBASELINE_1555_CLASSES.port, reason: '제품1555 기준선의 새 단독·공통 기능(E3000)' },
    { id: 'rebaseline1555-adapt', class: 'adapt', keys: REBASELINE_1555_CLASSES.adapt, reason: '제품1555 기준선의 웹 플랫폼 대체(E3000)' },
    { id: 'rebaseline1555-mp', class: 'exclude-mp', keys: REBASELINE_1555_CLASSES['exclude-mp'], reason: '제품1555 기준선의 LAN·MOD LAN 전용 경로(E3000)' },
    { id: 'rebaseline1555-host', class: 'exclude-host', keys: REBASELINE_1555_CLASSES['exclude-host'], reason: '제품1555 기준선의 CPP 검사 전용 진단(E3000)' },
    { id: 'rebaseline1579-port', class: 'port', keys: REBASELINE_1579_CLASSES.port, reason: '제품1579 기준선의 20차 개선 AI와 LAN 희생 안내. 셋 다 공유 웹 코어가 이식했다(E3029)' },
    { id: 'mp-lan-tcp', class: 'exclude-mp', names: ['LocalTcpTransport'], reason: '로컬 LAN TCP 프레임 전송(982). 단독은 zlocal 내부 양끝만 쓴다' },
    { id: 'mp-saved-battle', class: 'exclude-mp', names: ['RawSavedStateRead', 'SavedStateFiles', 'RawStartupStateCheck'], reason: '일반 전투 저장상태(!state.dat) 읽기·정리와 재접속 질문. 웹은 저장상태 파일이 없다' },
    { id: 'skirmish-outpost', class: 'port', names: ['RawOutpostLifecycle'], reason: '12차 스커미시의 Outpost 배치·거리 목록과 지역 소유 갱신' },
    { id: 'mp-zsend', class: 'exclude-mp', names: ['HtmlZsend'], reason: 'HTML $Zsend 의 87h 패킷을 11번 연결로 송신. WB02-E 에서 미연결로 결정' },
    { id: 'edit-editor', class: 'exclude-edit', pattern: /Editor/, reason: '이름에 Editor 가 든 편집기 전용 장치(UberEditor·섬 추가 창·작업본 파일·Test Battle 등)' },
    { id: 'edit-island-add', class: 'exclude-edit', names: ['RawIslandAdd', 'RawIslandPlacement'], reason: '편집기의 섬 한 개 추가와 임시 청크 지도 배치 검사' },
    // 기술 획득/신전 상승의 외곽 callback도 같은 두 snapshot 부모를 호출한다. 편집기 UI와 구별한다(WB04-E627).
    { id: 'campaign-snapshot-parent', class: 'port', names: ['RawFortSnapshotParent'], reason: 'RawCampaignSession.cpp4321·4328·6090의 캠페인 신전 상승/의식 완료/기술 획득도 SnapshotBattle/SnapshotFort의 공통 부모를 호출한다' },
    { id: 'campaign-snapshot-basics', class: 'port', names: ['RawFortSnapshotBasics'], reason: '같은 캠페인 snapshot의 Session5825..5845가 TypeNames/Deck writer를 실제 Template/생산 덱에 연결한다(E628)' },
    { id: 'campaign-content-save', class: 'port', names: ['RawFortContentSave'], reason: '캠페인 기술/객체 snapshot의 Session2566..2584·5899..5901가 같은 실제 ContentForm/finder/stream writer를 공유한다(E629)' },
    { id: 'campaign-object-save', class: 'port', names: ['RawFortObjectSave'], reason: '캠페인 snapshot의 Session2590..2623·6009..6028도 같은 단일 객체/청크 writer와 현재 월드 해시를 공유한다(E630)' },
    { id: 'campaign-objects-save', class: 'port', names: ['RawFortRegionSave', 'RawFortObjectsSave'], reason: '같은 캠페인 snapshot의 Session5869..5896가 전체 영역 순회/Temp·20영역/조건부Chaff 부모를 실제 Template·공간에 연결한다(E631)' },
    { id: 'campaign-territory-save', class: 'port', names: ['RawFortTerritorySave'], reason: '같은 캠페인 snapshot의 Session5853..5866가 기존120BYTE·현재 섬/청크·공유 난수와 새 Territory 노드를 연결한다(E632)' },
    // 전체 캠페인 snapshot도 같은 Money/Mission/Badges/CoreData 자식을 호출한다(WB04-E633, 4D-1a).
    { id: 'campaign-snapshot-writers', class: 'port', names: ['RawFortMoneySave', 'RawFortMissionSave', 'RawFortBadgesSave', 'RawFortCoreWrite'], reason: 'RawCampaignSession.cpp5924..5982의 캠페인 공용 전체 snapshot 자식이다. 편집기 Save as UI/파일 저장과 구별한다(E633)' },
    // Battle snapshot의 CoreData가 같은 인라인 SP writer를 공유한다(WB04-E634, 4D-1b 선행).
    { id: 'campaign-core-sp-write', class: 'port', names: ['RawFortSpWrite'], reason: 'RawCampaignSession.cpp4504..4507의 공용 CoreData child이며 같은 실제 stream/게임 난수로 SP를 직렬화한다(E634)' },
    // 단독 Players ▸ Send Money ▸ Send X 의 숫자 입력 창이 입력 창 부모(SaveFortNameDialog::ShowMoney/Buttons/Handle)와 그 조립(RawMenuSaveFort.inc)을 공유한다. Save as·설명·HTML Input·Scenario 입력은 편집기 전용이라 이식하지 않는다. (2026-11-22 WB04-E1168)
    { id: 'campaign-send-money-dialog', class: 'port', names: ['RawMenuSaveFort', 'SaveFortNameDialog'], reason: '단독 Send X 숫자 입력 창(Send X Storm Power)이 SaveFortNameDialog 의 ShowMoney·Buttons·Handle 과 RawMenuSaveFort 조립을 공유한다. 편집용 Save as·설명·HTML $Input·Scenario 입력은 제외' },
    {
        id: 'edit-fort-save', class: 'exclude-edit',
        names: ['RawFortObjectSave', 'RawFortObjectsSave', 'RawFortRegionSave', 'RawFortContentSave', 'RawFortTerritorySave', 'RawFortSnapshotBasics', 'RawFortSnapshotParent', 'RawFortMoneySave', 'RawFortMissionSave', 'RawFortBadgesSave', 'RawFortCoreWrite', 'RawFortSpWrite', 'RawFortSubscriberWrite', 'RawDataManagerFileSave'],
        reason: 'Fort 저장(Save as)·snapshot writer. Battle snapshot·CoreData 기록은 일반 전투(MP)와 공유한다',
    },
    // 신전 상승도004bd600을 호출한다. 같은 파일의004b5ec0 회복만 ExistingEditor 전용으로 남긴다. (2026-11-16 WB04-E588)
    { id: 'shared-territory-write', class: 'port', names: ['RawFortTerritoryRecover'], reason: 'RawCampaignVortex.inc:24의 단독 신전 상승도 WriteFortTerritoryRecords를 공유한다. RecoverFortTerritory는 편집기 전용으로 제외' },
    {
        id: 'edit-existing-fort', class: 'exclude-edit',
        names: ['RawFortDeckLoad', 'RawDeckRestore', 'RawFortSubscriberLoad', 'RawSubscriberIdGenerate', 'RawFortSubscriberChange'],
        reason: '기존 Fort Editor 설치의 Deck·Subscriber·지형 회복. RawFortContentsLoad는 일반 Objects에서도 공유한다(E275). TypeNames와 변환표 owner도 캠페인3484→3218→3345가 공유하므로 E573에서 이식 대상으로 복원했다',
    },
    // 실제 캠페인 저장 객체도 같은 TypeNames/변환표를 거친다. Editor 전용이라는 앞 판정을 호출 사슬 근거로 교정한다. (WB04-E573)
    { id: 'campaign-type-names', class: 'port', names: ['RawFortTypeNamesLoad', 'FortTypeConversionStorage'], reason: 'RawCampaignSession data.campaignObjects(3484)→ReadFortObjectStreams(3218)→PrepareFortTypeNames(3345)의 캠페인 공용 적재/255BYTE owner' },
    { id: 'edit-new-fort', class: 'exclude-edit', names: ['RawNewFort', 'RawCampaignNewFort', 'NewFortManagerDevices'], reason: '새 맵 Template manager·보호 작업본 파일. cpppj 987 뒤로 원격 Fort(MP)도 같은 생성을 쓴다' },
    // 단독 Tutorial Init도 같은 현재 Fort 이름 부모를 호출한다. Editor 삭제와 원격 경로는 별도로 제외한다. (2026-11-19 WB04-E884)
    { id: 'campaign-fort-name', class: 'port', names: ['RawFortCurrentName', 'FortCurrentNameDevices'], reason: 'UberGump의 단독 Tutorial Init → RequestMissionFort → SelectCurrentFortName이 같은 이름 선택 본체와 Client 장치를 호출한다. Editor 삭제·원격 경로는 제외' },
    { id: 'edit-map-list', class: 'exclude-edit', names: ['FortSelection', 'SoloMapCatalog', 'RawSoloMapList', 'TellMapMenus'], reason: '편집/단독(커스텀) 맵 선택·목록. WB03-I 에서 웹 제외(User Made Campaigns 포함)' },
    { id: 'host-cd', class: 'exclude-host', names: ['CdDirectory', 'CdPresence', 'ClientCdGlobals', 'RecheckCdInput'], reason: 'CD-ROM 루트 열거·표시 파일 탐색·RecheckCD' },
    { id: 'host-gpu', class: 'exclude-host', names: ['GpuPresenter', 'FsrConstants'], reason: '7차 Direct3D 11 AA/FSR 1.0 출력기' },
    { id: 'host-display-mode', class: 'exclude-host', names: ['ScreenModeTransition', 'ScreenResolutions', 'ScreenMouseKey'], reason: '해상도/전체화면 모드 전환·F12 전체화면 마우스 모드. 웹은 화면비 정책만 쓴다' },
    { id: 'host-tech-help', class: 'exclude-host', names: ['TechnicalHelp', 'TechnicalHelpClient'], reason: '별도 기술 도움말 프로그램 실행(WB02-E 미연결)' },
    { id: 'host-memory', class: 'exclude-host', names: ['RawAllocationFailure', 'ClientAllocationFailure'], reason: '메모리 할당 실패 new_handler·종료 수명(979)' },
    { id: 'host-win32', class: 'exclude-host', names: ['Win32FileError', 'ReadOnlyFileMap', 'FontFaceEncoding'], reason: 'Win32 오류→errno·파일 매핑·Windows ANSI 글꼴 이름 변환' },
    { id: 'host-dev-files', class: 'exclude-host', names: ['ObjectDumpDisk', 'RawObjectDump', 'RawProcessSummary', 'RawDataManagerDump', 'HelpListDisk', 'QuickHelpList'], reason: '개발자 진단 파일 출력(F7 객체 덤프·procSumm.txt·DataManager 덤프·CreateHelpList)' },
    { id: 'host-capture', class: 'exclude-host', names: ['RawCaptureSequence', 'ClientCaptureSequence', 'CaptureInput', 'RawIndexedBitmap', 'IndexedBitmapFile'], reason: '연속 화면 8비트 BMP 파일 저장(Capture 명령)' },
    { id: 'legacy-spatial', class: 'exclude-legacy', names: ['SquidSpatial'], reason: 'raw 풀 이전의 옛 std::map 공간 등록 모델. cpppj production 소비자는 없고(CMake 등록과 SpatialTests·PopTests 마지막 시험뿐) 같은 갱신은 SquidPop/SquidUnpop(raw 풀)이 대체해 웹은 raw 구현을 이식했다. 삭제하지 않은 옛 시험 fixture(spatial-x86)는 웹 대조에 쓰지 않는다' },
    { id: 'adapt-screen', class: 'adapt', names: ['Screen', 'ScreenPresentation', 'Cursor', 'ParticlePaletteMemory', 'GumpPointerBoundary', 'WindowTitle', 'TextClipboard'], reason: '화면 장치·표시 확대·하드웨어 커서·OS 입력 폴링·창 제목·클립보드. 웹은 Canvas/DOM 으로 대체' },
    // 인트로 영상(CD 전용 Smacker, 10.78 설치본에는 없음)은 사용자가 웹 빌드에서 제외하기로 정했다(2026-11-22 WB04-E1202, docs/webpj-intro-movie-decision-20261122.md). 재생·수명·PCM 출력·Smacker 해독·영상 Gump 가 모두 이 영상을 위한 것이다.
    { id: 'exclude-movie', class: 'exclude-host', names: ['RawMovieControls', 'MoviePlayback', 'MoviePcmOutput', 'MovieLifecycle', 'SmackerDecoder'], reason: 'CD 전용 인트로 영상 재생(Smacker). 웹 빌드에서 영상 제외로 결정(E1202)' },
    { id: 'adapt-sound', class: 'adapt', names: ['ClientAudio', 'SoundDevice', 'SoundMusicFile', 'SoundMusicRuntime', 'MoviePcmOutput', 'MovieTimer', 'SmackerDecoder', 'MovieLifecycle'], reason: 'DirectSound·WAVE 파일·음악 스레드·Smacker 디코더/PCM 출력. 웹은 Web Audio·영상 요소로 대체' },
    {
        id: 'adapt-file', class: 'adapt',
        names: ['BaseFile', 'RawBaseFileIO', 'RawBaseFileOpenPolicy', 'RawBaseFileReadPolicy', 'RawBaseFileWholeRead', 'StartupArchiveFiles', 'StartupFiles', 'RawConfigFileLoad', 'FileSpecQuery', 'ConfigFileRead', 'DataManagerFileRead', 'GifFileRead', 'PaletteFileRead', 'QuickHelpFileRead', 'TypeFileRead', 'XlatFileRead', 'NativeShapeFile', 'FontCacheFile', 'NativeFontCacheFile', 'ClientColorMapFile', 'RawColorMapCache', 'KoreanResources'],
        reason: 'FILE·VFS·FileSpec 검색·파일 읽기 경계와 캐시 파일. 웹은 준비 자료(www/data)와 game-files 조회로 대체',
    },
    { id: 'adapt-options', class: 'adapt', names: ['ClientOptionsDisk', 'ClientOptionsFile', 'ClientOptionsSaveIO'], reason: 'options.cfg 저장 장치. 웹은 버전 있는 브라우저 저장소로 대체' },
    { id: 'adapt-main', class: 'adapt', names: ['ClientMain'], reason: 'WinMain·창 프로시저·메인 루프. 웹은 netstorm.js 수명과 core/main-loop.js 순서 실행기로 대체' },
    { id: 'adapt-external', class: 'adapt', names: ['ExternalHelpClient'], reason: 'Windows URL 실행. 웹은 새 탭/창 열기(2026-11-05 사용자 결정)' },
    { id: 'adapt-screenshot', class: 'adapt', names: ['GifScreenshot'], reason: '화면 저장 GIF 파일 출력. 웹은 브라우저 내려받기 등으로 대체' },
    { id: 'adapt-log', class: 'adapt', names: ['RawTraceLog'], reason: 'trace 로그 스트림. 웹은 콘솔로 대체' },
    { id: 'zacket-default', class: 'port', pattern: /^zacket\//, reason: '단독 미션 내부 전송(zlocal 양끝)·Zone/로그인 바이트' },
    { id: 'o-default', class: 'port', pattern: /^o\//, reason: '원본 \\Ns\\O\\ 공용 규칙·자료 모듈' },
    { id: 'client-default', class: 'port', pattern: /^client\//, reason: '원본 클라이언트 모듈(화면·UI·입력·미션·세션)' },
]);

// 폴더째로 이 대응표 밖에 두는 웹 모듈과 사유이다. 편집기는 cpppj 분류에서 exclude-edit 이고 elecpj 와 함께 쓰므로 대응은 `elecpj/PORT_MAP.tsv` 의 edit 행이 맡는다. (2027-01-01 WB04-E3089)
export const SHARED_FOLDERS = Object.freeze({ 'www/editor/': '23차 커스텀 맵의 공유 편집 모듈(elecpj 에서 옮김, WB-CMAP-2)' });

// cpppj 단위에 대응하지 않는 웹 전용 모듈(webpj 기준 경로)과 사유이다. www 의 모든 .js 모듈은 대응표의 web 칸이나 이 목록 중 한 곳에 있어야 한다. (2026-11-06 WB02-G)
export const WEB_ONLY = Object.freeze({
    // 기준선1313 뒤 CP1452의 순수 상태기계이며 원본 이식량에 가산하지 않는다.
    // 공통 모드 계약의 WB 구현은 원본 이식1,007단위에 가산하지 않는 추가 기능이다(E1470~E1474).
    'www/modding/mod-package.js': '기준선에 없는 공통 패키지/정적 ES 모듈·경로/선언 검증 경계(E1473)',
    'www/modding/mod-store.js': '기준선에 없는 기본 꺼짐 모드 설치/활성/오류의 브라우저 저장 경계(E1473)',
    'www/modding/mod-worker-entry.js': '기준선에 없는 Worker 내부 SES 격리/정적 패키지 실행기(E1478)',
    'www/modding/mod-worker-source.js': '기준선에 없는 단일 번들의 실행기 데이터 해독·Native debug 읽기(E1478)',
    'www/modding/mod-math.js': '기준선에 없는 모드 전용 고정 JS 수학/엔진별 libm 차이 제거(E1480)',
    'www/ui/mod-panel.js': '기준선에 없는 모드 파일 가져오기/명시교체·활성/삭제·오류 관리 DOM(E1483)',
    'www/ui/accessible-menu.js': '메인 메뉴·도움말의 웹 접근성 층(원본 없음, webpj 전용, E3074)',
    'www/ui/main-menu-knowledge.js': '메인 메뉴 도움말의 지식 창(원본 없음, cpppj 1593 과 같은 동작, E3072)',
    'www/ui/homepage-menu.js': '번들 밖 homepage.js의 메인 메뉴 버튼 추가·클릭 변경(원본 없음, webpj·elecpj 전용, E3071)',
    'www/ui/settings-transfer-panel.js': '사용자 추가 요구의 설정 JSON 입력/클립보드 복사 DOM 창(E1487, 웹 전용)',
    'www/core/keep-island-upgrades.js': '21차 캠페인의 유닛 업그레이드. cpppj에는 없는 새 콘텐츠다(E3066)',
    'www/audio/scene-music-world.js': '장면 음악의 희생 의식·대기실 조회. 기준선 뒤에 생긴 cpppj client/SceneMusicWorld(CP1600)를 옮긴 것이며 다음 기준선 갱신 때 행으로 바꾼다(E3079)',
    'www/core/ai-pace.js': '11차 난이도의 인공지능별 행동 속도. 기준선 뒤에 생긴 cpppj o/AiPace(CP1615)를 옮긴 것이며 다음 기준선 갱신 때 행으로 바꾼다(E3097)',
    'www/core/ai-priest-safety.js': '20차 개선 AI의 사제 안전 판단. 기준선 뒤에 생긴 cpppj o/AiPriestSafety(CP1592)를 옮긴 것이며 다음 기준선 갱신 때 행으로 바꾼다(E3064)',
    'www/core/raw-campaign-session-ai-priest-safety.js': '위 판단을 Session의 사제·이동·경로에 연결. cpppj RawCampaignSession.cpp의 CP1592 변경분이다(E3064)',
    'www/platform/agent-view.js': 'WebMCP의 메시지 창·플레이 상태 조회(E3063)',
    'www/platform/game-agent-host.js': 'WebMCP에서 현재 게임의 값 조회·실제 DOM 입력·PNG와 녹화 장치를 연결하는 웹 전용 경계(WB04-E1372)',
    // 21차 캠페인 "Twisted Tide" 는 원본과 cpppj 에 없는 새 기능이다. (2026-12-29 E3055~E3057)
    'www/core/keep-island-setup.js': '21차 캠페인의 스테이지 자료 해석·머리말·월드 fort·파일 읽기(원본 없음, E3055)',
    'www/core/keep-island-waves.js': '21차 캠페인의 카운트다운·웨이브·승패 진행(원본 없음, E3055)',
    'www/core/keep-island-world.js': '21차 캠페인의 시작 배치·적 이동·신전 피해·보호·수입(원본 없음, E3056)',
    'www/core/keep-island-text.js': '21차 캠페인의 웨이브 표시와 승리 창 문구(원본 없음, E3056)',
    'www/render/keep-island-distortion.js': '21차 캠페인 적의 실행 중 색·크기·물결 왜곡(원본 없음, E3057)',
    'www/platform/placement-candidates.js': '덱에서 집은 다리·유닛의 배치 가능 좌표를 커서 순수 판정으로 찾는 WebMCP·elecpj MCP 분석 도구(원본 없음, AGENTS 4차, WB/EL-MCP-1 E2949)',
    'www/platform/game-recorder.js': '브라우저 Canvas와 게임 소리 출력 버스를 WebM으로 녹화하는 웹 전용 경계(WB04-E1372)',
    'www/platform/webmcp-tools.js': 'Document WebMCP의 도구 등록과 Abort 수명을 관리하는 웹 전용 경계(WB04-E1372)',
    'www/ui/rotate-button.js': '우클릭이 어려운 터치 화면에서 집은 다리·유닛을 돌리는 사용자 추가 요구의 DOM 버튼(E2933, webpj·elecpj 전용)',
    'www/render/draw-observer.js': '호스트가 논리 화면의 그리기를 함께 볼 수 있게 하는 관찰 지점(E3015, 관찰자가 없으면 아무 일도 하지 않음)',
    'www/platform/memory-map-files.js': '웹 판의 커스텀 맵을 메모리에만 두는 파일 장치(원본 없음, 23차, E3090)',
    'www/platform/web-editor.js': '메인 메뉴 Edit의 맵 생성·불러오기·내려받기 연결(원본 없음, 23차, E3090)',
    'www/ui/web-panel.js': '웹 창의 공통 틀: 배경·초점·닫기 확인·입력 막기·WebMCP 조회(원본 없음, E3095)',
    'www/ui/web-panel-text.js': '웹 창의 공통 문구와 스커미시 창의 여섯 언어 문구(원본 없음, E3095)',
    'www/ui/unit-tiles.js': '웹 창의 유닛 그림과 고르기 판(원본 없음, E3095)',
    'www/ui/skirmish-panel.js': '스커미시 설정 웹 창(값은 core/skirmish-setup.js, E3095)',
    'www/ui/tell-preview.js': '시나리오 메시지의 안내 창 미리보기(원본 없음, E3095)',
    'www/platform/pwa.js': '서비스 워커 등록과 새 판 적용(원본 없음, 웹 페이지 전용, E3081)',
    'www/service-worker.js': '오프라인 실행용 서비스 워커. 번들에 묶지 않는 단독 스크립트다(원본 없음, 웹 페이지 전용, E3081)',
    'www/bootstrap.js': 'webpack 번들의 진입 모듈로 Netstorm 을 만들어 시작하고 window.netstorm 을 노출하는 웹 전용 경계(WB04-E1293)',
    'www/platform/error-reporting.js': '브라우저 콘솔에 게임 예외와 실행 문맥을 남기는 웹 전용 경계(WB04-E862)',
    'www/platform/game-platform.js': '웹 기본 기능과 주입된 호스트 기능/글꼴 제공자를 분리하는 플랫폼 경계(E1508, 원본 이식량에 가산하지 않음)',
    'www/platform/host-extensions.js': '명시적 호스트 기능 등록과 기존 오류/동작 fallback을 유지하는 플랫폼 경계(E1510, 원본 이식량에 가산하지 않음)',
    'www/platform/settings-transfer.js': '사용자 추가 요구의 전체 설정/진행 JSON 검증·복사·원문 복구 저장 경계(E1487, 웹 전용)',
    'www/core/raw-campaign-session-sacrifice.js': '대응표에 있는 TechnologyListMenu·RitualChoiceInput을 현재 Session에 잇는 웹 접착 모듈(E3018)',
    'www/core/mission-name-alias.js': 'MissionBegin 단추의 원본 오타 미션 이름(BC1Menu)을 웹 자산의 bc1menu76 으로 연결하는 별칭 표(WB04-E1245, 2026-11-23 사용자 결정)',
    // 일본어 배포 목록은 게임 규칙이 없는 웹 전용 자산 준비 설정이다(E1410).
    'www/platform/japanese-font.js': 'WOFF2가 없는일본어글꼴을Google Fonts CSS/FontFaceSet으로준비하고실패/취소를처리하는웹전용경계(E1412)',
    'www/assets/japanese-asset-config.js': '공용 일본어 번역의 웹 배포 목록/묶음/경로 설정(E1410)',
    'www/assets/terrain-scene.js': '개발용 지형 미리보기의 정적 출력 목록(게임 규칙 없음, WB03-AA)',
    'www/ui/terrain-preview.js': '개발용 지형 미리보기 화면(?map=, WB03-AA)',
});

// git 명령을 저장소 루트에서 실행해 출력을 돌려준다. 실패하면 null 이다. (2026-11-06 WB02-G)
function git(...args) {
    try {
        return execFileSync('git', args, { cwd: REPO_ROOT, encoding: 'utf8', stdio: ['ignore', 'pipe', 'ignore'], maxBuffer: 1 << 28 });
    } catch {
        return null;
    }
}

// 저장소 상대 경로 → 단위 열쇠(`o/SidPool` 처럼 SCOPES 접두 'cpppj/src/' 를 뗀, 확장자 없는 경로). 범위 밖이거나 소스가 아니면 null 이다. (2026-11-06 WB02-G)
export function unitKey(file) {
    const normalized = file.replaceAll('\\', '/');
    if (!SCOPES.some((scope) => normalized.startsWith(`${scope}/`))) return null;
    const extension = path.posix.extname(normalized);
    if (!EXTENSIONS.includes(extension)) return null;
    return normalized.slice('cpppj/src/'.length, -extension.length);
}

// 단위 열쇠의 분류 규칙을 고른다. 반환: RULES 의 항목. 맞는 규칙이 없으면 null(미분류)이다. (2026-11-06 WB02-G)
export function classify(key) {
    const name = path.posix.basename(key);
    // 위에서부터 처음 맞는 규칙을 고른다.
    for (const rule of RULES) {
        if (rule.keys?.includes(key)) return rule;
        if (rule.names?.includes(name)) return rule;
        if (rule.pattern?.test(rule.pattern.source.startsWith('^') ? key : name)) return rule;
    }
    return null;
}

// revision 시점의 SCOPES 소스 파일 목록으로 단위 표를 만든다. 반환: Map(열쇠 → { key, files[], primary }). git 이 없으면 null 이다. (2026-11-06 WB02-G)
export function listUnits(revision = BASELINE) {
    const output = git('ls-tree', '-r', '--name-only', revision, '--', ...SCOPES);
    if (output === null) return null;
    const units = new Map();
    // 파일마다 같은 열쇠의 단위에 모은다.
    for (const file of output.split('\n').filter(Boolean)) {
        const key = unitKey(file);
        if (!key) continue;
        if (!units.has(key)) units.set(key, { key, files: [] });
        units.get(key).files.push(file);
    }
    // 단위마다 대표 파일을 .cpp→.h→.inc 순서로 고른다.
    for (const unit of units.values()) {
        unit.files.sort();
        unit.primary = EXTENSIONS.map((extension) => `cpppj/src/${unit.key}${extension}`).find((file) => unit.files.includes(file));
    }
    return new Map([...units.entries()].sort(([a], [b]) => a.localeCompare(b, 'en')));
}

// 대응표 글을 읽는다. `#` 줄은 머리말, 첫 비주석 줄은 열 이름이다. 반환: { rows[] } (행은 COLUMNS 를 열쇠로 하는 객체). (2026-11-06 WB02-G)
export function parseMap(text) {
    const lines = text.split(/\r?\n/).filter((line) => line.length > 0 && !line.startsWith('#'));
    if (lines.length === 0) return { header: null, rows: [] };
    const header = lines[0].split('\t');
    // 둘째 줄부터 행 객체로 바꾼다.
    const rows = lines.slice(1).map((line, index) => {
        const cells = line.split('\t');
        const row = Object.fromEntries(COLUMNS.map((column, at) => [column, cells[at] ?? '']));
        row.line = index + 2;
        row.cellCount = cells.length;
        return row;
    });
    return { header, rows };
}

// 대응표 파일을 읽는다. 없으면 빈 표이다. (2026-11-06 WB02-G)
export function readMap() {
    const full = path.join(REPO_ROOT, MAP_PATH);
    return fs.existsSync(full) ? parseMap(fs.readFileSync(full, 'utf8')) : { header: null, rows: [] };
}

// 메모 칸에서 `[규칙ID] ` 접두와 사람 메모를 나눈다. 반환: { rule, text }. (2026-11-06 WB02-G)
export function splitNote(note) {
    const match = /^\[([a-z0-9-]+)\]\s?(.*)$/.exec(note ?? '');
    return match ? { rule: match[1], text: match[2] } : { rule: null, text: note ?? '' };
}

// 대응표 머리말이다. 열 설명과 갱신 방법을 적는다. (2026-11-06 WB02-G)
const HEADER_COMMENT = [
    `# webpj 이식 대응표(WB02-G, 2026-11-06). 기준선 cpppj ${BASELINE}(제품${BASELINE_PRODUCT})의 ${SCOPES.join('·')} 소스 단위(.cpp/.h/.inc 묶음)마다 한 행이다.`,
    '# 열: cpp(대표 파일)	class(분류, tools/port-map.mjs 규칙이 정함)	web(웹 모듈, `;` 구분)	base(웹과 대조·판정한 cpppj 커밋)	status(todo/partial/port/session/oracle, 제외는 -)	note([규칙ID] 사람 메모)',
    '# 분류를 바꿀 때는 이 파일이 아니라 tools/port-map.mjs 의 RULES 와 사유를 고치고 --write 로 다시 만든다. web·base·status·사람 메모는 --write 가 보존한다.',
    '# 상세 규칙과 판정 기록: docs/webpj-port-map-20261106.md, LEFT_JOBS.webpj.md 3.0·3.6절.',
];

// 행 배열을 대응표 글로 만든다. 탭·줄바꿈은 칸 안에 넣을 수 없으므로 공백으로 바꾼다. (2026-11-06 WB02-G)
export function formatMap(rows) {
    const clean = (value) => String(value ?? '').replace(/[\t\r\n]+/g, ' ');
    return `${[...HEADER_COMMENT, COLUMNS.join('\t'), ...rows.map((row) => COLUMNS.map((column) => clean(row[column])).join('\t'))].join('\n')}\n`;
}

// 기준선 단위 표와 기존 행으로 새 행 배열을 만든다. 분류·규칙 접두는 규칙으로 다시 쓰고 web·base·status·사람 메모는 보존한다.
// 새 단위는 status todo(제외 분류는 '-')로 넣는다. 기준선에 없는 기존 행은 버린다(반환의 dropped). (2026-11-06 WB02-G)
export function rebuildRows(units, existing = []) {
    const byCpp = new Map(existing.map((row) => [row.cpp, row]));
    const rows = [];
    // 기준선 단위마다 행을 만든다.
    for (const unit of units.values()) {
        const rule = classify(unit.key);
        if (!rule) throw new Error(`분류 규칙 없음: ${unit.key}`);
        const old = byCpp.get(unit.primary);
        byCpp.delete(unit.primary);
        const excluded = rule.class.startsWith('exclude-');
        const status = old?.status && (excluded ? old.status === '-' : old.status !== '-') ? old.status : excluded ? '-' : 'todo';
        const human = splitNote(old?.note).text;
        rows.push({ cpp: unit.primary, class: rule.class, web: old?.web ?? '', base: old?.base ?? '', status, note: `[${rule.id}]${human ? ` ${human}` : ''}` });
    }
    return { rows, dropped: [...byCpp.keys()] };
}

// 웹 모듈 경로(webpj 기준)를 저장소 상대 경로로 바꾼다. (2026-11-06 WB02-G)
function webPath(module) {
    return path.posix.join('webpj', module);
}

// 대응표를 검사한다. units 를 주면 기준선 단위와 행이 일대일인지도 본다(git 이 없으면 null 을 넘겨 건너뛴다).
// 반환: { errors[], counts: { class: {…}, status: {…}, byClassStatus: {…} } }. (2026-11-06 WB02-G)
export function checkMap(map = readMap(), units = listUnits()) {
    const errors = [];
    if (!map.header || map.header.join('\t') !== COLUMNS.join('\t')) errors.push(`열 이름이 ${COLUMNS.join(',')} 이 아님`);
    const seen = new Set();
    const counts = { class: {}, status: {}, byClassStatus: {} };
    const commits = new Map();
    // 행마다 칸과 규칙·상태 조건을 확인한다.
    for (const row of map.rows) {
        const where = `${row.line}행 ${row.cpp}`;
        if (row.cellCount !== COLUMNS.length) errors.push(`${where}: 칸 수 ${row.cellCount}`);
        if (seen.has(row.cpp)) errors.push(`${where}: 중복 행`);
        seen.add(row.cpp);
        const key = unitKey(row.cpp);
        const rule = key ? classify(key) : null;
        if (!rule) errors.push(`${where}: 범위 밖 경로이거나 분류 규칙 없음`);
        else if (rule.class !== row.class) errors.push(`${where}: 분류 ${row.class} 가 규칙 ${rule.id}(${rule.class})와 다름`);
        if (!CLASSES.includes(row.class)) errors.push(`${where}: 모르는 분류 ${row.class}`);
        if (!STATUSES.includes(row.status)) errors.push(`${where}: 모르는 상태 ${row.status}`);
        const excluded = row.class.startsWith('exclude-');
        if (excluded !== (row.status === '-')) errors.push(`${where}: 제외 분류와 상태 '-' 가 맞지 않음`);
        const note = splitNote(row.note);
        if (rule && note.rule !== rule.id) errors.push(`${where}: 메모 접두 [${note.rule}] 가 규칙 [${rule.id}] 와 다름(--write 로 갱신)`);
        const modules = row.web ? row.web.split(';').map((item) => item.trim()) : [];
        // 웹 모듈은 webpj 안의 실제 파일이어야 한다.
        for (const module of modules) {
            if (!module || module.startsWith('/') || module.includes('..') || !fs.existsSync(path.join(REPO_ROOT, webPath(module)))) errors.push(`${where}: 없는 웹 모듈 ${module}`);
        }
        const tracked = !['todo', '-'].includes(row.status);
        if (tracked && (modules.length === 0 || !row.base)) errors.push(`${where}: 상태 ${row.status} 는 web 과 base 가 필요함`);
        if (row.status === 'todo' && modules.length > 0) errors.push(`${where}: web 이 있으면 todo 가 아님(partial 이상)`);
        if (row.base) {
            if (!commits.has(row.base)) commits.set(row.base, git('cat-file', '-e', `${row.base}^{commit}`) !== null);
            if (!commits.get(row.base)) errors.push(`${where}: base 커밋 ${row.base} 없음`);
        }
        counts.class[row.class] = (counts.class[row.class] ?? 0) + 1;
        counts.status[row.status] = (counts.status[row.status] ?? 0) + 1;
        const pair = `${row.class}/${row.status}`;
        counts.byClassStatus[pair] = (counts.byClassStatus[pair] ?? 0) + 1;
    }
    // 기준선 단위와 행이 일대일인지, 규칙의 이름이 실제 단위인지(오타 방지) 본다.
    if (units) {
        const expected = new Set([...units.values()].map((unit) => unit.primary));
        // 기준선 주 단위 중 대응표에 없는 것을 오류로 기록한다.
        for (const cpp of expected) if (!seen.has(cpp)) errors.push(`기준선 단위가 대응표에 없음: ${cpp}`);
        // 대응표에만 있고 기준선에 없는 행을 오류로 기록한다.
        for (const cpp of seen) if (!expected.has(cpp)) errors.push(`기준선에 없는 행: ${cpp}`);
        const names = new Set([...units.keys()].map((key) => path.posix.basename(key)));
        // 분류 규칙이 가리키는 이름이 기준선 단위에 있는지 확인한다.
        for (const rule of RULES) for (const name of rule.names ?? []) if (!names.has(name)) errors.push(`규칙 ${rule.id} 의 이름 ${name} 이 기준선 단위에 없음`);
    }
    // 웹 모듈마다 대응표 web 칸이나 WEB_ONLY 에 있어야 한다.
    const mapped = new Set(map.rows.flatMap((row) => (row.web ? row.web.split(';').map((item) => item.trim()) : [])));
    // 대응표에도 웹 전용 목록에도 없는 웹 모듈을 오류로 기록한다.
    for (const module of listWebModules()) if (!mapped.has(module) && !Object.hasOwn(WEB_ONLY, module) && !Object.keys(SHARED_FOLDERS).some((folder) => module.startsWith(folder))) errors.push(`대응도 웹 전용 표시도 없는 웹 모듈: ${module}`);
    // 웹 전용 목록의 모듈이 대응표와 겹치지 않고 실제로 있는지 확인한다.
    for (const module of Object.keys(WEB_ONLY)) {
        if (mapped.has(module)) errors.push(`웹 전용 모듈이 대응표에도 있음: ${module}`);
        if (!fs.existsSync(path.join(REPO_ROOT, webPath(module)))) errors.push(`없는 웹 전용 모듈: ${module}`);
    }
    return { errors, counts };
}

// webpj/www 아래 JavaScript 모듈(webpj 기준 경로)을 모은다. 자산 복사본(www/data)과 의존 패키지는 뺀다. (2026-11-06 WB02-G)
export function listWebModules() {
    const root = path.join(REPO_ROOT, 'webpj', 'www');
    const found = [];
    // 폴더를 깊이 우선으로 훑는다.
    const walk = (directory) => {
        // 폴더 항목을 돌며 하위 폴더는 재귀하고 파일은 상대 경로와 해시를 모은다.
        for (const entry of fs.readdirSync(directory, { withFileTypes: true })) {
            const full = path.join(directory, entry.name);
            const relative = path.relative(path.join(REPO_ROOT, 'webpj'), full).replaceAll('\\', '/');
            if (entry.isDirectory()) { if (relative !== 'www/data' && relative !== 'www/dist' && entry.name !== 'node_modules') walk(full); } // www/dist 는 webpack 산출물이라 제외한다. (2026-11-24 WB04-E1293)
            else if (entry.name.endsWith('.js')) found.push(relative);
        }
    };
    walk(root);
    return found.sort();
}

// 저장소 상대 cpppj 소스 경로의 대응표 행 base 를 돌려준다(판정을 마친 커밋). 행이 없거나 base 가 비면 null 이다.
// tools/fixture-manifest.mjs 가 cpppj 근거 소스의 재검토 기준으로 쓴다. (2026-11-06 WB02-G)
export function reviewedBase(file, map = readMap()) {
    const key = unitKey(file);
    if (!key) return null;
    const row = map.rows.find((item) => unitKey(item.cpp) === key);
    return row?.base || null;
}

// 주석만 바꾼 커밋의 제목에 붙이는 표시이다. 코드가 같으므로 이식 대상 변경으로 세지 않는다. dotnetpj/tools/cpp_sync.py 도 같은 표시를 쓴다. (2026-12-30: 소스 점검의 주석 보완 커밋)
const COMMENT_ONLY = '[주석만]';

// 기준선(또는 행 base) 뒤 cpppj 변경을 모은다. 반환: { changed[], added[], removed[] }.
//  - changed: 행 단위의 변경 { cpp, class, status, base, commits[] , verdict } — verdict 는 판정 안내(제외 분류는 ① 자동, 미이식은 이식 때 판정, 이식분은 ②/③ 판정 필요)
//  - added: 기준선 뒤 새로 생긴 범위 안 소스(대응표에 없음), removed: HEAD 에서 사라진 기준선 단위 파일. (2026-11-06 WB02-G)
export function collectChanges(map = readMap(), units = listUnits()) {
    if (!units) return null;
    const rowByKey = new Map(map.rows.map((row) => [unitKey(row.cpp), row]));
    const fileToKey = new Map();
    // 기준선 단위 파일 → 열쇠 대응을 만든다.
    for (const unit of units.values()) for (const file of unit.files) fileToKey.set(file, unit.key);
    const head = listUnits('HEAD') ?? new Map();
    const headFiles = new Set([...head.values()].flatMap((unit) => unit.files));
    const added = [...headFiles].filter((file) => !fileToKey.has(file)).sort();
    const removed = [...fileToKey.keys()].filter((file) => !headFiles.has(file)).sort();
    // 단위별 기준 커밋(행 base, 없으면 기준선)마다 한 번씩 git log 를 모아 부른다.
    const groups = new Map();
    // 단위를 기준 커밋별로 묶어 git log 를 커밋당 한 번만 부르게 한다.
    for (const unit of units.values()) {
        const base = rowByKey.get(unit.key)?.base || BASELINE;
        if (!groups.has(base)) groups.set(base, []);
        groups.get(base).push(unit);
    }
    const changed = [];
    // 기준 커밋 묶음마다 변경 파일을 커밋별로 읽는다.
    for (const [base, members] of groups) {
        const memberKeys = new Set(members.map((unit) => unit.key));
        const log = git('log', '--format=@%h %s', '--name-only', `${base}..HEAD`, '--', ...SCOPES) ?? '';
        const perKey = new Map();
        let current = null;
        // 로그 줄을 커밋 머리(@해시 제목)와 파일 이름으로 나눈다.
        for (const line of log.split('\n')) {
            if (line.startsWith('@')) { current = line.includes(COMMENT_ONLY) ? null : line.slice(1); continue; }
            const key = fileToKey.get(line.trim());
            if (!current || !key || !memberKeys.has(key)) continue;
            if (!perKey.has(key)) perKey.set(key, new Set());
            perKey.get(key).add(current);
        }
        // 변경이 있는 단위마다 판정 안내를 붙인다.
        for (const [key, set] of perKey) {
            const row = rowByKey.get(key);
            const excluded = row?.class.startsWith('exclude-');
            const verdict = excluded ? '① 자동(제외 분류, 기록만)' : row?.status === 'todo' ? '이식 때 판정(아직 웹에 없음)' : '②/③ 판정 필요(웹에 이식분 있음)';
            changed.push({ cpp: row?.cpp ?? key, class: row?.class ?? '?', status: row?.status ?? '?', base, commits: [...set], verdict });
        }
    }
    changed.sort((a, b) => a.cpp.localeCompare(b.cpp, 'en'));
    return { changed, added, removed };
}

// --why: 단위 이름의 분류 규칙과 사유를 출력한다. (2026-11-06 WB02-G)
function explain(name, units) {
    const keys = [...(units?.keys() ?? [])].filter((key) => path.posix.basename(key) === name || key === name);
    if (keys.length === 0) { console.log(`기준선 단위에 ${name} 없음`); return 1; }
    // 같은 이름이 여러 폴더에 있으면 모두 보여 준다.
    for (const key of keys) {
        const rule = classify(key);
        console.log(`${key}\t${rule.class}\t[${rule.id}] ${rule.reason}`);
    }
    return 0;
}

// 명령줄 진입점이다. (2026-11-06 WB02-G)
function main(argv) {
    const units = listUnits();
    if (!units) { console.error(`git 기록에서 기준선 ${BASELINE} 을 읽지 못했습니다.`); return 1; }
    const whyAt = argv.indexOf('--why');
    if (whyAt >= 0) return explain(argv[whyAt + 1] ?? '', units);
    if (argv.includes('--write')) {
        const { rows, dropped } = rebuildRows(units, readMap().rows);
        fs.writeFileSync(path.join(REPO_ROOT, MAP_PATH), formatMap(rows), 'utf8');
        console.log(`대응표 갱신: ${rows.length}행${dropped.length ? `, 기준선에 없어 뺀 행 ${dropped.length}개: ${dropped.join(' ')}` : ''}`);
        return 0;
    }
    const map = readMap();
    const { errors, counts } = checkMap(map, units);
    console.log(`대응표 ${map.rows.length}행 (기준선 ${BASELINE} 단위 ${units.size}개), 오류 ${errors.length}개`);
    console.log(`분류: ${CLASSES.map((name) => `${name} ${counts.class[name] ?? 0}`).join(', ')}`);
    console.log(`상태: ${STATUSES.map((name) => `${name} ${counts.status[name] ?? 0}`).join(', ')}`);
    // 대응표 검사 오류를 모두 출력한다.
    for (const error of errors) console.log(`오류\t${error}`);
    const changes = collectChanges(map, units);
    // 기준선(또는 행 base) 뒤 변경을 출력한다.
    for (const item of changes.changed) console.log(`cpppj 변경\t${item.cpp}\t${item.class}/${item.status}\t${item.base} 이후 ${item.commits.length}커밋\t${item.verdict}\t${item.commits.join(' | ')}`);
    // 기준선 뒤 새로 생긴 cpppj 파일을 출력한다.
    for (const file of changes.added) console.log(`새 파일\t${file}\t기준선 뒤 추가(대응표 밖, 재기준선 때 등록)`);
    // HEAD 에서 삭제된 파일을 출력한다.
    for (const file of changes.removed) console.log(`삭제\t${file}\tHEAD 에 없음`);
    if (changes.changed.length + changes.added.length + changes.removed.length === 0) console.log('기준선(행 base) 뒤 cpppj 변경 없음');
    return errors.length > 0 ? 1 : 0;
}

if (process.argv[1] && path.resolve(process.argv[1]) === fileURLToPath(import.meta.url)) process.exitCode = main(process.argv.slice(2));
