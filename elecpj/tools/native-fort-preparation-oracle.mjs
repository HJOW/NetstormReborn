// 실제 CPP FortDescend 출력/출처를 새 fixture로만 보존한다.
import fs from 'node:fs';
import path from 'node:path';
import {spawnSync} from 'node:child_process';
import {createHash} from 'node:crypto';
import {fileURLToPath} from 'node:url';
// 관측 경로와 SHA 함수는 실제 출력만 다룬다.
const [executable,output]=process.argv.slice(2),repository=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'../..'),sha=(bytes)=>createHash('sha256').update(bytes).digest('hex');
if(!executable||!output||fs.existsSync(output)||fs.existsSync(output+'.json'))throw new Error('사용법: native-fort-preparation-oracle.mjs EXE 새TSV');
const result=spawnSync(path.resolve(executable),[],{encoding:'utf8',windowsHide:true,maxBuffer:8*1024*1024});if(result.error)throw result.error;if(result.status!==0)throw new Error('CPP FortDescend 관측 실패:'+result.stderr);
const raw=Buffer.from(result.stdout.replace(/\r\n/gu,'\n')),messages=[],rows=[];for(const line of raw.toString('utf8').trimEnd().split('\n')){if(/^(case|globals|result|warning|headers|islands|chunk|territory)\t/u.test(line))rows.push(line);else if(line.startsWith('WARNING:'))messages.push(line);else throw new Error('미등록 CPP 콘솔 출력:'+line);} // 실제 로그 줄만 별도 보존하며 알 수 없는 출력은 버리지 않는다.
const bytes=Buffer.from(rows.join('\n')+'\n'),sources={};
for(const name of ['cpppj/src/client/NativeFortPreparation.cpp','cpppj/src/client/NativeFortPreparation.h','cpppj/src/client/ClientMain.h','cpppj/src/client/ClientGameplayGlobals.h','cpppj/src/client/ClientLocalStateGlobals.h','cpppj/src/client/CampaignTemplateStorage.h','cpppj/src/client/RawSurfaceWorld.h','cpppj/src/client/RawButtonControls.h','cpppj/src/o/RawFortTerritoryRecover.cpp','cpppj/src/o/RawMemStream.cpp','cpppj/build/lib/Release/netstorm.lib','elecpj/tools/native-fort-preparation-probe.cpp','elecpj/tools/native-fort-preparation-oracle.mjs','elecpj/tools/native-fort-preparation-oracle/CMakeLists.txt','elecpj/tests/native-fort-preparation-support.mjs'])sources[name]=sha(fs.readFileSync(path.join(repository,name))); // 직접 본문/입력/실제 링크 출처를 함께 기록한다.
const metadata={kind:'CPP actual Client and PrepareNativeFortDescend public call observations',host:process.env.COMPUTERNAME,node:process.version,cases:rows.filter((row)=>row.startsWith('case\t')).length,rows:rows.length,sha256:sha(bytes),rawStdoutSha256:sha(raw),messages,stderr:result.stderr,executableSha256:sha(fs.readFileSync(executable)),decoderSha256:sha(fs.readFileSync(path.join(path.dirname(executable),'NetstormSmacker.dll'))),sources};
fs.writeFileSync(output,bytes,{flag:'wx'});fs.writeFileSync(output+'.json',JSON.stringify(metadata,null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({cases:metadata.cases,rows:metadata.rows,sha256:metadata.sha256}));
