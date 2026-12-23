import fs from 'node:fs/promises';
import path from 'node:path';
import {fileURLToPath, pathToFileURL} from 'node:url';
import {build} from './build_marketing_spaces.mjs';

const RUNTIME='C:/Program Files/WindowsApps/OpenAI.CodexPrimaryRuntime.v26-1123-915-0_26.1123.915.0_x64__3k8sg7r9htsxt/dependencies';
process.env.RUNTIME_NODE_MODULES=RUNTIME+'/node/node_modules';
process.env.RUNTIME_NODE=RUNTIME+'/node/bin/node.exe';
process.env.RUNTIME_PYTHON=RUNTIME+'/python/python.exe';
const SKILL='C:/Users/user/.codex/plugins/cache/openai-primary-runtime/presentations/26.1123.11515/skills/presentations';
const ROOT=path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../..');
const PRIVATE=path.join(ROOT,'.codex-marketing-build');
const FINAL=path.join(ROOT,'docs/마케팅/1159_마케팅_계획서_20261130_정승운_Ver01.pptx');
const {Presentation,PresentationFile}=await import(pathToFileURL(RUNTIME+'/node/node_modules/@oai/artifact-tool/dist/artifact_tool.mjs').href);
await fs.mkdir(PRIVATE,{recursive:true});
const p=Presentation.create({slideSize:{width:1280,height:720}});
const s=p.slides.add();s.background.fill='#17131F';
s.images.add({blob:new Uint8Array(await fs.readFile(ROOT+'/docs/images/01_keyart.png')),contentType:'image/png',fit:'cover',position:{left:0,top:0,width:750,height:720}});
s.shapes.add({geometry:'rect',position:{left:750,top:0,width:530,height:720},fill:'#17131F',line:{fill:'none',width:0}});
function text(t,x,y,w,h,size,color,bold=false){const a=s.shapes.add({geometry:'textbox',position:{left:x,top:y,width:w,height:h},fill:'none',line:{fill:'none',width:0}});a.text=t;a.text.style={typeface:'Malgun Gothic',fontSize:size,color,bold,insets:0};}
text('11:59',798,125,435,125,90,'#E0A63A',true);
text('마케팅 계획서',800,274,422,70,43,'#F3EDE2',true);
text('SNS / 데브로그 / 굿즈\n창업지원 연계',802,389,410,93,24,'#B7ACC5');
text('데모 공개 범위  2장까지',802,530,410,45,23,'#F3EDE2',true);
text('2026.11.30 / 정승운 / Ver01',802,631,420,34,17,'#B7ACC5');
s.speakerNotes.text='11:59 마케팅 계획서 / Markdown 검수본 기반. 확정: 데모 2장까지. 운영 주기, 플랫폼, 목표, 예산, 가격은 제안값. 기존 프로젝트 키 아트 사용.';
await build({presentation:p,input:{start:2,end:18}});
console.log('Built',p.slides.items.length,'slides');
const candidate=path.join(PRIVATE,'candidate.pptx');
await(await PresentationFile.exportPptx(p)).save(candidate);
console.log('Exported draft');
for(let i=0;i<p.slides.items.length;i++){
 const png=await p.export({slide:p.slides.items[i],format:'png',scale:1.25});
 await fs.writeFile(path.join(PRIVATE,`slide-${String(i+1).padStart(2,'0')}.png`),new Uint8Array(await png.arrayBuffer()));
 console.log('Rendered',i+1);
}
const {finalizePresentation}=await import(pathToFileURL(SKILL+'/container_tools/artifact_tool_utils.mjs').href);
const tableSlides=[5,9,10,12,13,14,15,16];
const result=await finalizePresentation({
 workspaceDir:ROOT,candidatePath:candidate,finalPath:FINAL,
 pythonExecutable:RUNTIME+'/python/python.exe',
 integrityValidatorPath:SKILL+'/container_tools/inspect_presentation_package_integrity.py',
 layoutValidatorPath:SKILL+'/container_tools/inspect_presentation_layout_geometry.py',
 layoutArgs:['--expected-slide-size-emu','12192000,6858000','--validate-bullet-geometry','--validate-heading-fit',...tableSlides.flatMap(n=>['--require-native-table-slide',String(n)])],
 explicitTotalSlideCount:18,
 requiredNativeTableOwnerSlides:tableSlides,
 requiredNativeChartOwnerSlides:[],
 fontPolicy:{basis:'design',families:['Malgun Gothic']},
 verifyArtifactToolImport:true,
 receiptPath:path.join(PRIVATE,'validation.json')
});
console.log(JSON.stringify(result,null,2));
