// 실제 CPP 창의 자식 필드/진단과 수집 출처를 새 fixture에만 보존한다.
import fs from 'node:fs';
import path from 'node:path';
import {spawnSync} from 'node:child_process';
import {createHash} from 'node:crypto';
import {fileURLToPath} from 'node:url';
// 입력 경로와 SHA 함수는 실제 관측 바이트만 읽는다.
const [executable,output]=process.argv.slice(2),repository=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'../..'),sha=(bytes)=>createHash('sha256').update(bytes).digest('hex');
if(!executable||!output||fs.existsSync(output)||fs.existsSync(output+'.json'))throw new Error('사용법: multiplayer-options-oracle.mjs EXE 새TSV');
const result=spawnSync(path.resolve(executable),[],{encoding:'utf8',windowsHide:true,maxBuffer:8*1024*1024});if(result.error)throw result.error;if(result.status!==0)throw new Error('CPP Multiplayer Options 관측 실패:'+result.stderr);
const bytes=Buffer.from(result.stdout.replace(/\r\n/gu,'\n')),rows=bytes.toString('utf8').trimEnd().split('\n'),sources={};
for(const name of ['cpppj/src/client/RawMenuMultiplayer.inc','cpppj/src/client/MultiplayerOptionsWindow.h','cpppj/src/client/RawMenuControls.cpp','cpppj/src/client/RawMenuControls.h','cpppj/src/client/RawTextEntryControls.cpp','cpppj/src/client/GumpCreate.h','cpppj/src/client/GumpTree.cpp','cpppj/src/client/BitmapFont.cpp','cpppj/build/lib/Release/netstorm.lib','originals/netstorm.tarc','elecpj/tools/multiplayer-options-probe.cpp','elecpj/tools/multiplayer-options-oracle.mjs','elecpj/tools/native-multiplayer-options-oracle/CMakeLists.txt','elecpj/tests/multiplayer-options-support.mjs'])sources[name]=sha(fs.readFileSync(path.join(repository,name))); // 직접 공장/자산/입력/빌드와 링크 출처를 함께 기록한다.
const metadata={kind:'CPP actual RawMenuControls MultiplayerOptions factory attach handle public observations',host:process.env.COMPUTERNAME,node:process.version,cases:rows.filter((row)=>row.startsWith('case\t')).length,rows:rows.length,sha256:sha(bytes),executableSha256:sha(fs.readFileSync(executable)),decoderSha256:sha(fs.readFileSync(path.join(path.dirname(executable),'NetstormSmacker.dll'))),fontFamily:'Arial',sources};
fs.writeFileSync(output,bytes,{flag:'wx'});fs.writeFileSync(output+'.json',JSON.stringify(metadata,null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({cases:metadata.cases,rows:metadata.rows,sha256:metadata.sha256}));
