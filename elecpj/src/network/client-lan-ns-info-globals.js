// CPP ClientNsInfoGlobals의 현재 LAN 서버 목록/체크섬·명령 전역을 공용 표시 물리에 추가한다.
import {ClientNsInfoGlobals} from '../../../webpj/www/core/client-ns-info-globals.js';
import {readRootServerRecord} from './root-server-endpoint.js';
// 실제 BYTE 문자열의 첫NUL까지만 읽고 Unicode 대소문자 변환은 하지 않는다.
function ctext(value) { return value.split('\0')[0]; }
// 현재 C locale의 ASCII 소문자만 적용하고 상위BYTE를 그대로 보존한다.
function lower(value) { return value.replace(/[A-Z]/gu,(byte)=>String.fromCharCode(byte.charCodeAt(0)+32)); }
// 같은 실제 목적 BYTE의 첫NUL 앞 문자열을 빌린다.
function text(bytes) { const end=bytes.indexOf(0);return Array.from(bytes.subarray(0,end<0?bytes.length:end),(byte)=>String.fromCharCode(byte)).join(''); }
// 같은 Client가 사용하는 NSInfo 표시/서버 행이다. 생성은 파일·네트워크를 열지 않는다.
export class ClientLanNsInfoGlobals extends ClientNsInfoGlobals {
    rosterOrder=new Uint32Array(40); // 원문 목록 정렬의 같은40DWORD다.
    passedDiags=0;rootServerBroadcastPort=0; // 현재 설정이 채우는 진단/검색 포트 DWORD다.
    serverListChecksum=0; // 새 행/Load/명시 재계산에서만 갱신하는 같은 바이트 합이다.
    leaveMenuCommand=0x02000006;kickoffCommand=0x020000ba; // 현재 Leave/추방 메뉴가 읽는 원문 명령이다.
    sortOptionsCommand=0x0200012e;setOptionCommand=0x0200012d; // 정렬/옵션의 현재 명령 DWORD다.
    excludeTypeCommand=0x020000bb;restoreTypeCommand=0x020000bc; // 제외/복원 TYPE 메뉴의 현재 명령 DWORD다.
    // 앞선 공통 원문 행 읽기가 성공한 뒤에만 현재 체크섬을 다시 계산한다.
    loadServerNames(file) { super.loadServerNames(file);this.recalculateServerChecksum(); }
    // 유효하지 않은 index는 목적지/현재 subscriber를 건드리지 않는다.
    readServerFields(index,endpoint=new Uint8Array(0),name=new Uint8Array(0),subscriber=null) { index|=0;if(index>=0&&index<this.servers.length)readRootServerRecord(this.servers[index],endpoint,name,subscriber); }
    // endpoint 전체 일치가 아닌 첫 부분 일치를 교체하고 기존 값 보존/체크섬 지연을 유지한다.
    upsertServer(row,preserveValue) {
        const endpoint=new Uint8Array(79),description=new Uint8Array(79),value={value:0};readRootServerRecord(row,endpoint,description,value);const name=lower(text(endpoint)),title=text(description);
        for(let index=0;index<this.servers.length;index++){ // 현재 행 순서의 첫 대소문자 무시 부분 일치만 선택한다.
            if(!lower(ctext(this.servers[index])).includes(name))continue;const previous={value:0};this.readServerFields(index,undefined,undefined,previous);this.servers[index]=name+';'+title+';'+(preserveValue?previous.value:value.value);return;
        }
        const formatted=name+';'+title+';'+value.value;if(this.servers.some((candidate)=>lower(ctext(candidate))===lower(formatted)))return;this.servers.push(formatted);this.recalculateServerChecksum();
    }
    // 현재 유효 행의 이름/표시를 다시 읽고 signed DWORD 값으로 같은 upsert를 실행한다.
    setServerValue(index,value) { index|=0;if(index<0||index>=this.servers.length)return;const endpoint=new Uint8Array(79),description=new Uint8Array(79);this.readServerFields(index,endpoint,description);this.upsertServer(text(endpoint)+';'+text(description)+';'+(value|0),false); }
    // NUL/별도 구분자를 더하지 않고 각 현재 unsigned BYTE+1을 DWORD 합계에 쓴다.
    recalculateServerChecksum() { this.serverListChecksum=0;for(const row of this.servers)for(const byte of ctext(row))this.serverListChecksum=(this.serverListChecksum+byte.charCodeAt(0)+1)>>>0; } // 현재 모든 행의 실제 바이트 순회다.
}
