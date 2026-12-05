// 실제 CPP 상태 수신/등록/소유 복제의 전체 입력·결과와 실행/링크 출처를 새 파일에만 동결한다.
import fs from 'node:fs';
import path from 'node:path';
import {spawnSync} from 'node:child_process';
import {createHash} from 'node:crypto';
import {fileURLToPath} from 'node:url';
// 고정 실행 파일·신규 경로와 원시 BYTE의 SHA-256 장치다.
const [executable,output]=process.argv.slice(2),repository=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'../..'),sha=(value)=>createHash('sha256').update(value).digest('hex');
if(!executable||!output||fs.existsSync(output)||fs.existsSync(output+'.json'))throw new Error('사용법: state-battle-start-oracle.mjs EXE 새JSONL');
const result=spawnSync(path.resolve(executable),[],{encoding:'utf8',windowsHide:true,maxBuffer:4*1024*1024});if(result.error)throw result.error;if(result.status!==0)throw new Error('CPP 상태 시작 관측 실패:'+result.stderr);
const data=Buffer.from(result.stdout.replace(/\r\n/gu,'\n')),rows=data.toString('utf8').trimEnd().split('\n').map((line)=>JSON.parse(line)),sources={};if(rows.length!==56||rows.some((row,index)=>row.id!==index))throw new Error('CPP 상태 시작 관측 사례/순서 오류');
for(const name of ['cpppj/src/o/RawStateBattleStart.cpp','cpppj/src/o/RawStateBattleStart.h','cpppj/src/o/RawCheckingFlag.h','cpppj/src/o/RawLocalMissionState.h','cpppj/src/o/RawPacketCopy.cpp','cpppj/src/o/RawPacketCopy.h','cpppj/src/o/PacketRegistrationTable.cpp','cpppj/src/o/PacketRegistrationTable.h','cpppj/src/o/RawPacketDispatch.cpp','cpppj/src/o/RawPacketDispatch.h','cpppj/build/lib/Release/netstorm.lib','elecpj/tools/state-battle-start-probe.cpp','elecpj/tools/state-battle-start-oracle.mjs','elecpj/tools/state-battle-start-oracle/CMakeLists.txt','elecpj/tests/state-battle-start-support.mjs'])sources[name]=sha(fs.readFileSync(path.join(repository,name))); // 실제 본문/표·링크와 외부 효과 재생 입력의 출처를 보존한다.
const metadata={kind:'CPP actual RawStateBattleStart + RawPacketCopies/PacketRegistrationTable lease; no game GUI sockets',host:process.env.COMPUTERNAME,node:process.version,cases:rows.length,sha256:sha(data),executableSha256:sha(fs.readFileSync(executable)),decoderSha256:sha(fs.readFileSync(path.join(path.dirname(executable),'NetstormSmacker.dll'))),sources};
fs.writeFileSync(output,data,{flag:'wx'});fs.writeFileSync(output+'.json',JSON.stringify(metadata,null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({cases:metadata.cases,sha256:metadata.sha256}));
