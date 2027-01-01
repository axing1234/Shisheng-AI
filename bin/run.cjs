'use strict';
const fs=require('node:fs'),path=require('node:path'),{spawn}=require('node:child_process');
let [src,out,lang,format,types,keep]=process.argv.slice(2);
const bin=name=>path.join(process.platform==='darwin'&&name.endsWith('.exe')&&process.env.SHISHENG_BIN||__dirname,process.platform==='win32'?name:name.replace(/\.exe$/,''));
let child,canceled=false;
const remote=/^https?:\/\//i.test(src);
let input=src,title=path.parse(src).name;
function cancel(){
 canceled=true;
 if(child?.pid&&!child.killed){
  if(child.downloader&&process.platform==="win32")spawn(path.join(process.env.SystemRoot,'System32','taskkill.exe'),['/PID',String(child.pid),'/T','/F'],{windowsHide:true});
  else child.kill();
 }
}
async function download(dir){
 const u=new URL(src);
 if(u.username||u.password)throw Error('请使用不含账号和密码的链接。');
 console.log('正在解析视频链接…');
 await new Promise((resolve,reject)=>{
 const options=['--ignore-config','--no-playlist','--max-downloads','1','--no-cache-dir','--socket-timeout','25','--retries','2','--fragment-retries','2','--abort-on-unavailable-fragments','--match-filters','!is_live','--ffmpeg-location',bin('ffmpeg.exe'),'--js-runtimes','node:'+bin('node.exe'),'--encoding','utf-8','--no-simulate','--newline','--progress','--progress-template','download:PROGRESS %(progress._percent_str)s','--print','after_move:TITLE %(title)s','-f',keep==='keep'?'bestvideo*+bestaudio/best':'bestaudio/best','-o','source.%(ext)s','--',src];
 child=spawn(bin('yt-dlp.exe'),options,{cwd:dir,windowsHide:true,stdio:['ignore','pipe','pipe']});
 child.downloader=true;
 let log='',prev='';
 child.stderr.setEncoding('utf8').on('data',s=>log=(log+s).slice(-4000));
 require('node:readline').createInterface({input:child.stdout}).on('line',line=>{
  if(line.startsWith('TITLE '))title=line.slice(6);
  const m=line.match(/^PROGRESS\s+([0-9.]+)/);
  if(m&&prev!==Math.floor(+m[1])){prev=Math.floor(+m[1]);console.log('正在下载媒体  '+prev+'%')}
 });
 child.on('error',reject);
 child.on('close',code=>{
 child=null;
 if(canceled)return reject(Error('已取消'));
 let media=fs.readdirSync(dir).find(s=>/^source\.(?!part|ytdl|temp)[a-z0-9]+$/i.test(s));
 if(!media||code!==0&&code!==101)return reject(Error(/sign in|login|cookie|403|401|private/i.test(log)?'网站限制访问，请使用公开链接或导入本地文件。':/timeout|timed out|resolve|connection/i.test(log)?'连接失败，请检查网络和链接是否有效。':'无法获取音轨，请检查链接是否公开、可播放且受支持。'));
 input=path.join(dir,media);
 resolve();
 });
 });
 title=title.replace(/[<>:"/\\|?*\x00-\x1f]/g,'_').trim().slice(0,80).replace(/[. ]+$/,'');
 if(!title||/^(con|prn|aux|nul|com\d|lpt\d)(\.|$)/i.test(title))title='拾声视频';
}
if(process.env.TINY_DESKTOP)process.stdin.on('data',cancel).on('end',cancel);
function check(){if(canceled)throw Error('已取消')}
function decode(args){
 return new Promise((resolve,reject)=>{
 let log='';
 child=spawn(bin('ffmpeg.exe'),['-nostdin','-v','error','-protocol_whitelist','file,pipe',...(remote?['-format_whitelist','mov,mp4,m4a,3gp,3g2,mj2,matroska,webm,avi,flv,mpeg,mpegts,mp3,aac,wav,ogg,flac,asf,opus']:[]),'-i',input,...args],{windowsHide:true});
 child.stderr.on('data',b=>log=(log+b).slice(-1000));
 child.on('error',reject);
 child.on('close',n=>{child=null;n===0?resolve():reject(Error(canceled?'已取消':/matches no streams/i.test(log)?'未找到音轨，请检查视频。':'音频处理失败 '+log))});
 });
}
async function recognize(pcm){
 const read=n=>fs.readFileSync(bin(n));
 const x=new WebAssembly.Instance(new WebAssembly.Module(read('tinyasr.wasm')),{env:{now:()=>performance.now()/1000}}).exports;
 const bytes=()=>Buffer.from(x.memory.buffer);
 const str=p=>{let b=bytes();return b.toString('utf8',p,b.indexOf(0,p))};
 function put(b){let p=x.tinyasr_alloc(b.length);b.copy(bytes(),p);return [p,b.length]}
 const load=n=>put(require('node:zlib').gunzipSync(read(n+'.gz')));
 const svc=require('./service.cjs'),file=svc.model(lang);if(!svc.valid(file))throw Error('请在设置中下载对应语言模型');let a=put(require('node:zlib').gunzipSync(fs.readFileSync(file))),v=load('silero_vad.onnx'),e=x.tinyasr_alloc(512);
 let m=x.tinyasr_load(...a,...v,e,512);
 if(!m)throw Error(str(e)||'模型加载失败');
 x.tinyasr_dealloc(...a);x.tinyasr_dealloc(...v);
 let l=put(Buffer.from(lang+'\0')),f=x.tinyasr_file_new(m,l[0],4,e,512);
 if(!f)throw Error(str(e)||'识别初始化失败');
 const words=[],drain=()=>{let p;while(p=x.tinyasr_file_next(f))words.push(...JSON.parse(str(p)))};
 const size=fs.statSync(pcm).size,fd=fs.openSync(pcm,'r'),chunk=320000,p=x.tinyasr_alloc(chunk);
 try{
 let last=-1;
 for(let i=0;i<size;){
 check();
 let n=fs.readSync(fd,bytes(),p,chunk,null);
 if(!n)throw Error('音轨读取中断');
 x.tinyasr_file_push(f,p,n/4);drain();i+=n;
 let pct=Math.floor(i/size*99);
 if(last!==pct)console.log('正在识别语音  '+pct+'%');last=pct;
 await new Promise(r=>setImmediate(r));
 }
 x.tinyasr_file_finish(f);drain();x.tinyasr_file_free(f);
 }finally{fs.closeSync(fd)}
 
 return cues(words,size/64000);
}
function cues(words,duration){
 let lines=[],s='',start,end=0;
 function flush(){
 if(s.trim())lines.push({s:s.trim(),a:Math.round(start*1000),b:Math.round(end*1000)});
 s='';
 }
 for(let w of words){
 let t=w.text;
 if(!t.trim()){if(t.includes('\n'))flush();continue}
 if(s&&(w.start-end>.58||w.start-start>5.5||s.length+t.length>(lang==='en'?64:24)))flush();
 if(!s)start=Math.max(0,w.start);
 s+=(s&&!w.join&&!/^\s/.test(t)?' ':'')+t;end=w.end??w.start+.2;
 if(/[。！？!?；.]$/.test(s.trim())||s.length>=14&&/[，,]$/.test(s.trim()))flush();
 }
 flush();
 const max=Math.round(duration*1000);
 lines=lines.filter(c=>c.a<max);
 for(let i=0;i<lines.length;i++){
 let c=lines[i],next=lines[i+1]?.a??max;
 c.b=Math.min(next,max,Math.max(c.a+800,c.b+150));
 }
 return lines.filter(c=>c.b>c.a);
}
function detect(pcm){
 console.log('正在判断语音语言…');
 const ex=new WebAssembly.Instance(new WebAssembly.Module(fs.readFileSync(bin('tinyasr.wasm'))),{env:{now:()=>performance.now()/1000}}).exports;
 const buf=()=>Buffer.from(ex.memory.buffer);
 const blob=require('node:zlib').gunzipSync(fs.readFileSync(bin('tinylid.bin.gz')));
 const p=ex.tinylid_alloc(blob.length);blob.copy(buf(),p);
 const h=ex.tinylid_load(p,blob.length);if(!h)throw Error('无法加载语言识别模型');
 const names=[],n=ex.tinylid_num_languages(h);
 for(let i=0;i<n;i++){let a=ex.tinylid_language(h,i);names.push(buf().toString('utf8',a,buf().indexOf(0,a)))}
 const size=fs.statSync(pcm).size,span=64000*10;
 const data=Buffer.alloc(span);let picks=[];
 const fd=fs.openSync(pcm,'r');
 try{
 for(let i=0;i<Math.min(16,Math.ceil(size/span));i++){
 const pos=size<=16*span?i*span:Math.floor((size-span)*i/15/4)*4;
 let len=fs.readSync(fd,data,0,span,pos),energy=0;
 for(let j=0;j<len;j+=128)energy+=Math.abs(data.readFloatLE(j));
 picks.push({pos,energy,len});
 }
 const a=ex.tinylid_alloc(span),o=ex.tinylid_alloc(n*4);let zh=0,en=0;
 for(const {pos,len,energy} of picks.sort((a,b)=>b.energy-a.energy).slice(0,3)){
 if(!energy)continue;
 fs.readSync(fd,buf(),a,len,pos);
 if(ex.tinylid_predict(h,a,len/4,16000,0,o)!==0)continue;
 const probs=new Float32Array(ex.memory.buffer,o,n);
 zh+=probs[names.indexOf('zh')]||0;en+=probs[names.indexOf('en')]||0;
 }
 if(process.env.LID_TEST)console.log(names,zh,en);
 return en>zh?'en':'zh-Hans';
 }finally{fs.closeSync(fd)}
}
function publish(file,ext){
 let dest=path.join(out,title+ext);
 for(let j=2;fs.existsSync(dest);j++)dest=path.join(out,title+' ('+j+')'+ext);
 try{fs.linkSync(file,dest)}catch(e){fs.copyFileSync(file,dest,fs.constants.COPYFILE_EXCL)}
 console.log('已保存  '+path.basename(dest));
}
async function main(){
 const dir=fs.mkdtempSync(path.join(out,'.tiny-')),tmp=n=>path.join(dir,n);
 try{
 if(remote){await download(dir);check()}
 const pcm=tmp('voice.raw'),args=[];
 if(format!=='none')args.push('-map','0:a:0','-vn',...(format==='mp3'?['-c:a','libmp3lame','-b:a','192k','-ac','2']:['-c:a','pcm_s16le']),tmp('audio.'+format));
 if(types!=='none')args.push('-map','0:a:0','-af','aresample=async=1:first_pts=0','-ar','16000','-ac','1','-f','f32le',pcm);
 console.log('正在提取音频…');await decode(args);check();
 if(remote&&keep==='keep'){
 const ext=path.extname(input).toLowerCase();
 if(!/^\.(mp4|webm|mkv|mov|avi|flv|ts|mpeg|mpg|m4v|wmv|m4a|mp3|aac|ogg|wav|flac|opus|3gp)$/.test(ext))throw Error('不支持保留这种媒体格式');
 publish(input,ext);
 }
 if(format!=='none')publish(tmp('audio.'+format),'.'+format);
 if(types!=='none'){
 if(lang==='auto')lang=detect(pcm);
 console.log('正在识别  '+lang);
 const lines=await recognize(pcm);check();
 if(!lines.length)throw Error('没有识别到语音，请检查音轨。');
 console.log('META '+JSON.stringify({title,lang}));
 for(const c of lines)console.log('CUE '+JSON.stringify(c));
 }
 }finally{fs.rmSync(dir,{recursive:true,force:true,maxRetries:6})}
}
main().catch(e=>{console.error(e.message);process.exitCode=1}).finally(()=>{if(process.env.TINY_DESKTOP)process.stdin.destroy()});


