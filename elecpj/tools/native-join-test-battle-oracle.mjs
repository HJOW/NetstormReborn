// 공개 CPP Join의 전체 stdout와 실행물/연결/입력 출처를 새 fixture에만 보존한다.
import fs from 'node:fs';
import path from 'node:path';
import {spawnSync} from 'node:child_process';
import {createHash} from 'node:crypto';
import {fileURLToPath} from 'node:url';
// 이미 수집한 fixture는 덮어쓰지 않는다.
const [executable,output]=process.argv.slice(2),repository=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'../..'),sha=(bytes)=>createHash('sha256').update(bytes).digest('hex');
if(!executable||!output||fs.existsSync(output)||fs.existsSync(output+'.json'))throw new Error('사용법: native-join-test-battle-oracle.mjs EXE 새TSV');
const result=spawnSync(path.resolve(executable),[],{encoding:'utf8',windowsHide:true,maxBuffer:4*1024*1024});if(result.error)throw result.error;if(result.status!==0)throw new Error('CPP 공개 Join 관측 실패:'+result.stderr);
const bytes=Buffer.from(result.stdout.replace(/\r\n/gu,'\n')),rows=bytes.toString('utf8').trimEnd().split('\n'),sources={};
for(const name of ['cpppj/src/client/NativeJoinTestBattle.cpp','cpppj/src/client/ClientCampaignTransport.cpp','cpppj/src/o/RawStateBattleStart.cpp','cpppj/src/o/RawGameAuxState.h','cpppj/src/client/ClientLocalStateGlobals.h','cpppj/src/client/ClientPacketRecord.cpp','cpppj/src/client/CurrentAllocationBytes.h','cpppj/build/lib/Release/netstorm.lib','elecpj/tools/native-join-test-battle-probe.cpp','elecpj/tools/native-join-test-battle-oracle.mjs','elecpj/tools/native-join-test-battle-oracle/CMakeLists.txt','elecpj/tests/native-join-test-battle-support.mjs'])sources[name]=sha(fs.readFileSync(path.join(repository,name))); // 실제 본문/기록/현재 헤더와 독립 입력의 출처다.
const metadata={kind:'CPP actual public JoinNativeTestBattle and ReceiveClientBattleStartPeer, full state globals diagnostics actual record file and Source failure',host:process.env.COMPUTERNAME,node:process.version,cases:rows.filter((row)=>row.startsWith('case\t')).length,rows:rows.length,sha256:sha(bytes),executableSha256:sha(fs.readFileSync(executable)),decoderSha256:sha(fs.readFileSync(path.join(path.dirname(executable),'NetstormSmacker.dll'))),sources};
fs.writeFileSync(output,bytes,{flag:'wx'});fs.writeFileSync(output+'.json',JSON.stringify(metadata,null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({cases:metadata.cases,rows:metadata.rows,sha256:metadata.sha256}));
