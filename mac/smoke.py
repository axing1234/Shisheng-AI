import urllib.request,subprocess,sys,json,os,tempfile
from pathlib import Path
bin=Path(sys.argv[1])
with tempfile.TemporaryDirectory() as t:
 env=dict(os.environ,SHISHENG_TEST='1',SHISHENG_BIN=str(bin),HOME=t)
 proc=subprocess.Popen([bin/'Shisheng'],env=env,stdout=subprocess.PIPE)
 try:
  url=proc.stdout.readline().decode().strip()
  assert len(urllib.request.urlopen(url,timeout=10).read())>1000
  def post(cmd,**kw):
   req=urllib.request.Request(url,json.dumps(dict(cmd=cmd,**kw)).encode(),{'Content-Type':'application/json','Origin':url.rsplit('/',1)[0]})
   r=json.load(urllib.request.urlopen(req));assert 'error' not in r,r;return r['value']
  print(post('init')['installed'])
  print(post('save',name='test',ext='srt',text='sample'))
  print(post('quit'))
  assert proc.wait(timeout=5)==0
 finally:
  if proc.poll() is None: proc.terminate()
 audio=Path(t)/'sample.wav'
 subprocess.run(['say','-o',t+'/voice.aiff','Welcome to the new application. Thank you for joining us today.'],check=True)
 subprocess.run([bin/'ffmpeg','-loglevel','error','-i',t+'/voice.aiff',audio],check=True)
 r=subprocess.run([bin/'node',bin.parent/'Resources/run.cjs',audio,t,'en','none','review','clean'],env=dict(env,TINY_DESKTOP='1'),stdout=subprocess.PIPE,text=True,timeout=90)
 print(r.stdout[-500:])
 assert r.returncode==0 and 'CUE ' in r.stdout
