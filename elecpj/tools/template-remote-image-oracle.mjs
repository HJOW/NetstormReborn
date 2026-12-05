// 실제 CPP 저장소 공개 수신 부모의 전체 관측과 실행/원문/재생 입력 출처를 신규 파일에 고정한다.
import fs from 'node:fs';
import path from 'node:path';
import {spawnSync} from 'node:child_process';
import {createHash} from 'node:crypto';
import {fileURLToPath} from 'node:url';
// 명시 실행 파일과 신규 출력만 선택한다. 원본은 입력으로만 읽는다.
const[executable,output]=process.argv.slice(2),repository=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'../..'),sha=(bytes)=>createHash('sha256').update(bytes).digest('hex');
if(!executable||!output||fs.existsSync(output)||fs.existsSync(output+'.json'))throw new Error('사용법: template-remote-image-oracle.mjs EXE 새JSONL');
const run=spawnSync(path.resolve(executable),[path.join(repository,'originals/d/TEST01.fort')],{encoding:'utf8',windowsHide:true,maxBuffer:32*1024*1024});if(run.error)throw run.error;if(run.status!==0)throw new Error('CPP Template 수신 관측 실패:'+run.stderr);
const data=Buffer.from(run.stdout.replace(/\r\n/gu,'\n')),rows=data.toString('utf8').trimEnd().split('\n').map((line)=>JSON.parse(line)),sources={};if(rows.length!==24||rows.some((row,index)=>row.id!==index))throw new Error('CPP Template 수신 사례/순서 오류');
for(const name of ['cpppj/src/client/CampaignTemplateStorage.cpp','cpppj/src/client/CampaignTemplateStorage.h','cpppj/src/o/RawDataManagerImage.cpp','cpppj/src/o/RawDataManagerResize.cpp','cpppj/src/o/RawDataManagerSelection.cpp','cpppj/src/o/RawMemStream.cpp','cpppj/src/o/RawTemplateLoad.cpp','cpppj/build/lib/Release/netstorm.lib','elecpj/tools/template-remote-image-probe.cpp','elecpj/tools/template-remote-image-oracle.mjs','elecpj/tools/template-remote-image-oracle/CMakeLists.txt','elecpj/tests/template-remote-image-support.mjs'])sources[name]=sha(fs.readFileSync(path.join(repository,name))); // 실제 제품 라이브러리와 고정 LF 재생/관측 도구의 원문이다.
const metadata={kind:'CPP actual CampaignTemplateStorage::ReadImage; whole headers/managers and all section16BYTE/physical buffers; fixed signature this/current body/Changed; no GUI network writes',host:process.env.COMPUTERNAME,node:process.version,cases:rows.length,sha256:sha(data),executableSha256:sha(fs.readFileSync(executable)),decoderSha256:sha(fs.readFileSync(path.join(path.dirname(executable),'NetstormSmacker.dll'))),sources,inputs:{'originals/d/TEST01.fort':sha(fs.readFileSync(path.join(repository,'originals/d/TEST01.fort')))}};
fs.writeFileSync(output,data,{flag:'wx'});fs.writeFileSync(output+'.json',JSON.stringify(metadata,null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({cases:metadata.cases,bytes:data.length,sha256:metadata.sha256}));
