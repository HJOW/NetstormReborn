// 같은 독립 입력을 실제 CPP console에 전달하고 새 TSV/출처만 저장한다.
import fs from 'node:fs';
import path from 'node:path';
import {spawnSync} from 'node:child_process';
import {createHash} from 'node:crypto';
import {fileURLToPath} from 'node:url';
import {rootLoginInputs,rootLoginInputText} from './root-login-inputs.mjs';
// 입력과 관측 바이트를 별도로 고정한다.
const repository=path.resolve(path.dirname(fileURLToPath(import.meta.url)),'../..'),[executable,output]=process.argv.slice(2),sha=(bytes)=>createHash('sha256').update(bytes).digest('hex'),inputs=rootLoginInputs(),input=rootLoginInputText(inputs);
if(!executable||!output||process.argv.length!==4)throw new Error('사용법: root-login-oracle.mjs EXE 새TSV');
const destination=path.resolve(output);if(fs.existsSync(destination)||fs.existsSync(destination+'.json'))throw new Error('기존 관측을 보존할 새 출력 경로가 필요합니다.');
const result=spawnSync(path.resolve(executable),[],{input,windowsHide:true,encoding:'utf8',maxBuffer:4*1024*1024});if(result.error)throw result.error;if(result.status!==0)throw new Error('CPP Root 입력/응답 관측 실패: '+result.stderr);
const rows=result.stdout.split(/\r?\n/u).filter((line)=>line.startsWith('root\t'));if(rows.length!==inputs.length)throw new Error('CPP Root 입력/응답 행 수 불일치');
const bytes=Buffer.from(rows.join('\n')+'\n'),files=['cpppj/src/client/RootServerEndpoint.cpp','cpppj/src/o/RawRootLoginReply.cpp','elecpj/tools/root-login-probe.cpp','elecpj/tools/root-login-inputs.mjs','cpppj/build/lib/Release/netstorm.lib'],sources={};for(const name of files)sources[name]=sha(fs.readFileSync(path.join(repository,name))); // 당시 실제 CPP/독립 입력/링크 입력이다.
fs.writeFileSync(destination,bytes,{flag:'wx'});fs.writeFileSync(destination+'.json',JSON.stringify({kind:'CPP RootServerEndpoint and RawRootLoginReply actual calls',host:process.env.COMPUTERNAME,node:process.version,rows:rows.length,sha256:sha(bytes),inputSha256:sha(input),sources},null,2)+'\n',{flag:'wx'});console.log(JSON.stringify({output:destination,rows:rows.length,sha256:sha(bytes)}));
