// 현재 CPP Objects 접두의 전체 stdout와 수집/입력/링크 출처를 새 fixture에만 보존한다.
import fs from 'node:fs';
import path from 'node:path';
import {spawnSync} from 'node:child_process';
import {createHash} from 'node:crypto';
import {fileURLToPath} from 'node:url';
// 실제 실행물/새 출력 경로와 원본 바이트의 SHA 함수를 준비한다.
const [executable,output]=process.argv.slice(2),repository=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'../..'),sha=(bytes)=>createHash('sha256').update(bytes).digest('hex');
if(!executable||!output||fs.existsSync(output)||fs.existsSync(output+'.json'))throw new Error('사용법: native-fort-objects-oracle.mjs EXE 새TSV');
const result=spawnSync(path.resolve(executable),[],{encoding:'utf8',windowsHide:true,maxBuffer:4*1024*1024});if(result.error)throw result.error;if(result.status!==0)throw new Error('CPP Objects 접두 관측 실패:'+result.stderr);
const bytes=Buffer.from(result.stdout.replace(/\r\n/gu,'\n')),rows=bytes.toString('utf8').trimEnd().split('\n'),sources={};
for(const name of ['cpppj/src/client/NativeFortSnapshot.cpp','cpppj/src/client/NativeFortSnapshot.h','cpppj/src/client/RawSurfaceStorage.cpp','cpppj/src/client/CurrentAllocationBytes.h','cpppj/src/client/CampaignTemplateStorage.cpp','cpppj/src/o/RawFortSnapshotBasics.cpp','cpppj/src/o/RawFortContentSave.cpp','cpppj/src/client/NativeFortSaveVirtual.cpp','cpppj/src/o/RawFortObjectSave.cpp','cpppj/src/o/RawFortObjectsSave.cpp','cpppj/src/o/RawFortRegionSave.cpp','cpppj/src/o/RawFortTerritorySave.cpp','cpppj/src/o/RawFortMoneySave.cpp','cpppj/src/o/ChunkMap.cpp','cpppj/src/o/SquidHash.cpp','cpppj/src/client/ClientPlayerRecords.cpp','cpppj/src/o/RawFortSnapshotParent.cpp','cpppj/src/o/RawPlayerTemplateState.cpp','cpppj/src/o/RawSquidLevel.cpp','cpppj/src/o/RawSquidFinder.cpp','cpppj/src/o/RawPathAnimation.cpp','cpppj/build/lib/Release/netstorm.lib','elecpj/tools/native-fort-objects-probe.cpp','elecpj/tools/native-fort-objects-oracle.mjs','elecpj/tools/native-fort-objects-oracle/CMakeLists.txt','elecpj/tests/native-fort-objects-support.mjs'])sources[name]=sha(fs.readFileSync(path.join(repository,name))); // 실제 입력과 제품의 직접 의존 출처만 기록한다.
const metadata={kind:'CPP actual public Native Battle Objects Territory prefix with following Money proof and explicit unwritten first count WORD mask',host:process.env.COMPUTERNAME,node:process.version,cases:rows.filter((row)=>row.startsWith('case\t')).length,rows:rows.length,sha256:sha(bytes),executableSha256:sha(fs.readFileSync(executable)),decoderSha256:sha(fs.readFileSync(path.join(path.dirname(executable),'NetstormSmacker.dll'))),sources};
fs.writeFileSync(output,bytes,{flag:'wx'});fs.writeFileSync(output+'.json',JSON.stringify(metadata,null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({cases:metadata.cases,rows:metadata.rows,sha256:metadata.sha256}));
