const fs=require('fs'),{execFileSync}=require('child_process'),s=require('./service.cjs'),{commit}=require('./catalog.json')
for(const name of ['zh.tzf.gz','en-ru-uk.tzf.gz','silero_vad.onnx.gz','tinylid.bin.gz']){
 if(s.valid(name))continue
 execFileSync('curl',['-q','-fsSL','--retry','3','--proto','=https','https://raw.githubusercontent.com/dkaraush/tinyasr/'+commit+'/models/'+name,'-o',name])
 if(!s.valid(name))throw Error('校验失败 '+name)
}
