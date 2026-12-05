// CPP 실제 지역 wire 함수/불변 경로의 전체 stdout와 실행·링크·입력 출처를 새 파일에만 동결한다.
import fs from 'node:fs';
import path from 'node:path';
import {spawnSync} from 'node:child_process';
import {createHash} from 'node:crypto';
import {fileURLToPath} from 'node:url';
// 현재 실제 실행물과 신규 경로·원시 BYTE의 SHA 함수를 준비한다.
const [executable,output]=process.argv.slice(2),repository=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'../..'),sha=(bytes)=>createHash('sha256').update(bytes).digest('hex');
if(!executable||!output||fs.existsSync(output)||fs.existsSync(output+'.json'))throw new Error('사용법: lan-lobby-wire-oracle.mjs EXE 새TSV');
const result=spawnSync(path.resolve(executable),[],{encoding:'utf8',windowsHide:true,maxBuffer:4*1024*1024});if(result.error)throw result.error;if(result.status!==0)throw new Error('CPP LAN wire 관측 실패:'+result.stderr);
const bytes=Buffer.from(result.stdout.replace(/\r\n/gu,'\n')),rows=bytes.toString('utf8').trimEnd().split('\n'),sources={};
for(const name of ['cpppj/src/client/LanBattleLobby.cpp','cpppj/src/client/LanBattleLobby.h','cpppj/src/client/LanBattleRoutes.cpp','cpppj/src/client/LanBattleRoutes.h','cpppj/src/client/LocalTcpTransport.cpp','cpppj/src/client/LocalTcpTransport.h','cpppj/src/client/ModLanAdmission.cpp','cpppj/src/client/ModLanSnapshot.cpp','cpppj/build/lib/Release/netstorm.lib','elecpj/tools/lan-lobby-wire-probe.cpp','elecpj/tools/lan-lobby-wire-oracle.mjs','elecpj/tools/lan-lobby-wire-oracle/CMakeLists.txt','elecpj/tests/lan-lobby-wire-support.mjs'])sources[name]=sha(fs.readFileSync(path.join(repository,name))); // 같은 실제 wire 함수/링크와 명시 입력의 출처만 기록한다.
const metadata={kind:'CPP actual LanBattleLobby anonymous wire functions and LanBattleRoutes without Host Join Poll sockets or game',host:process.env.COMPUTERNAME,node:process.version,cases:rows.length,rows:rows.length,sha256:sha(bytes),executableSha256:sha(fs.readFileSync(executable)),decoderSha256:sha(fs.readFileSync(path.join(path.dirname(executable),'NetstormSmacker.dll'))),sources};
fs.writeFileSync(output,bytes,{flag:'wx'});fs.writeFileSync(output+'.json',JSON.stringify(metadata,null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({cases:metadata.cases,rows:metadata.rows,sha256:metadata.sha256}));
