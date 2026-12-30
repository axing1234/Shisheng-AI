from pathlib import Path
import zipfile,sys,plistlib,os,hashlib
os.chdir(Path(__file__).resolve().parent)
dist=Path('dist')
dist.mkdir(exist_ok=True)
target=sys.argv[1]
mac=target=='mac'
name={'win':'Windows-x64','mac':'macOS-Universal','lite':'Windows-x64-Online'}[target]
file=dist/('Shisheng-AI-1.0.0-'+name+'.zip')
base='拾声 AI.app/Contents/' if mac else '拾声AI/'
with zipfile.ZipFile(file,'w',zipfile.ZIP_DEFLATED,compresslevel=2) as z:
 if mac:
  z.writestr(base+'Info.plist',plistlib.dumps(dict(CFBundleIdentifier='top.a-xing.shisheng',CFBundleName='拾声 AI',CFBundleExecutable='Shisheng',CFBundleVersion='1.0.0',CFBundleShortVersionString='1.0.0',CFBundlePackageType='APPL',LSMinimumSystemVersion='13.5')))
  entry=zipfile.ZipInfo(base+'MacOS/Shisheng');entry.create_system=3;entry.external_attr=0o100755<<16
  z.writestr(entry,Path('mac/launch').read_text('utf-8-sig').encode())
  base+='Resources/'
  for n in ['server.cjs','index.html']:z.write('mac/'+n,base+'bin/'+n)
 else:
  for n in ['拾声AI.exe','拾声AI.exe.config']:z.write(n,base+n)
  if target=='lite':
   for n in ['install.ps1','安装.cmd']:z.write(n,base+n)
 for p in Path('bin').iterdir():
  if p.suffix not in ['.wasm','.txt','.cjs','.json']:continue
  z.write(p,base+p.as_posix())
 if target=='win':
  for n in ['node.exe','ffmpeg.exe','yt-dlp.exe','zh.tzf.gz','en-ru-uk.tzf.gz','tinylid.bin.gz','silero_vad.onnx.gz']:z.write('bin/'+n,base+'bin/'+n)
 for p in [Path('使用说明.txt'),Path('README.md'),*Path('docs').glob('*')]:z.write(p,('' if mac else base)+p.as_posix())
with zipfile.ZipFile(file) as z:assert z.testzip() is None
print(file,file.stat().st_size,hashlib.sha256(file.read_bytes()).hexdigest())
