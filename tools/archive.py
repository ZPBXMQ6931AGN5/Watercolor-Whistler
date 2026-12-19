import os,ctypes as c,zipfile,re,hashlib,struct,subprocess,sys
from pathlib import Path
import configparser
import ctypes.wintypes as w
from collections import Counter
from theme import stage,work,resdir,backup,cldir,roles,icons
cfgread=c.WinDLL('kernel32',use_last_error=True).GetPrivateProfileStringW
cfgread.argtypes=[w.LPCWSTR,w.LPCWSTR,w.LPCWSTR,w.LPWSTR,w.DWORD,w.LPCWSTR]
cfgread.restype=w.DWORD
seen_guids=set()
def check_theme(t,mode,kind):
 config=configparser.ConfigParser(interpolation=None)
 config.optionxform=str
 content=t.read_bytes()
 assert content.startswith(b'\xff\xfe')
 s=content.decode('utf-16')
 assert '\n' not in s.replace('\r\n','')
 assert not any(k.lower() in s.lower() for k in ['http:', 'https:', 'ftp:',r'\\','..','C:\\','D:\\','exe=',r'.dll','Shellstyle','Professional.msstyles','[Boot]','[Metrics]','RssFeed','Screensave'])
 config.read_string(s)
 for sec in config:
  for key,value in config[sec].items():
   buf=c.create_unicode_buffer(2048)
   cfgread(sec,key,'NA',buf,2048,str(t.resolve()))
   assert value==buf.value,(t,sec,key,value,buf.value)
 assert config['MasterThemeSelector']['MTSM']=='RJSPBS'
 uid=config['Theme']['ThemeId']
 assert uid not in seen_guids;seen_guids.add(uid)
 visual=config['VisualStyles'];desktop=config[r'Control Panel\Desktop']
 style=visual['Path'].replace('%SystemRoot%',os.environ['SystemRoot']).replace('%ResourceDir%',os.environ['SystemRoot']+'\\Resources')
 assert Path(style).is_file()
 if kind=='contrast':
  assert 'aerolite.msstyles' in style.lower()
  assert visual['HighContrast']==('3' if mode=='Dark' else '4')
  assert not desktop['Wallpaper']
  palette=config[r'Control Panel\Colors']
  assert len(palette)==31
  def L(key):
   x=[int(v)/255 for v in palette[key].split()]
   assert len(x)==3 and min(x)>=0 and max(x)<=1
   return sum(wc*(u/12.92 if u<.04045 else ((u+.055)/1.055)**2.4) for wc,u in zip([.2126,.7152,.0722],x))
  for a,b in [('ActiveTitle','TitleText'),('InactiveTitle','InactiveTitleText'),('Window','WindowText'),('Hilight','HilightText'),('ButtonFace','ButtonText'),('Window','HotTrackingColor'),('Menu','MenuText'),('InfoWindow','InfoText')]:
   lo,hi=sorted((L(a),L(b)))
   assert (hi+.05)/(lo+.05)>4.5
 else:
  assert r'Control Panel\Colors' not in config and 'HighContrast' not in visual
  assert 'aero.msstyles' in style.lower()
  assert visual['AutoColorization']=='0' and visual['ColorizationColor']==('0xC4316AC5' if mode=='Light' else '0xC45297F9')
  assert visual['AppMode']==visual['SystemMode']==mode
  assert desktop['WallpaperStyle']=='10' and desktop['TileWallpaper']=='0'
  prefix='%LOCALAPPDATA%\\Microsoft\\Windows\\Themes\\WhistlerAssets2\\'+mode+'\\' if kind=='manual' else ''
  root=resdir/mode if kind=='manual' else t.parent
  names=[desktop['Wallpaper']]
  cur=config[r'Control Panel\Cursors']
  for role in roles:names.append(cur[role])
  for cls,items in icons.items():
   for k in items:names.append(config['CLSID\\{'+cls+'}\\DefaultIcon'][k])
  assert len(names)==len(set(names))==23
  files=set()
  for name in names:
   assert name.startswith(prefix)
   f=(root/name[len(prefix):]).resolve()
   assert f.is_relative_to(root.resolve()) and f.is_file()
   files.add(f)
   if f.suffix=='.png':
    data=f.read_bytes()
    assert data[:8]==b'\x89PNG\r\n\x1a\n' and struct.unpack_from('>2I',data,16)==(1672,941)
   if f.suffix=='.ani':
    data=f.read_bytes()
    assert data[:4]==b'RIFF' and data[8:16]==b'ACONanih' and len(data)==struct.unpack_from('<I',data,4)[0]+8
    assert struct.unpack_from('<9I',data,20)==(36,8,8,0,0,32,1,6,1)
    idx=68;frames=set()
    for frame in range(8):
     tag,size=struct.unpack_from('<4sI',data,idx); assert tag==b'icon'
     fr=data[idx+8:idx+8+size];assert fr[:6]==b'\0\0\x02\0\x05\0'
     frames.add(fr);idx+=8+size+(size%2)
    assert idx==len(data) and len(frames)==8
  assert files=={q.resolve() for q in root.rglob('*') if q.is_file() and q.suffix!='.theme'}
 print('OK',kind,t.name,'- Windows profile API validated',sum(len(config[s]) for s in config),'fields')
for mode in ['Light','Dark']:
 check=work/'check'/mode;orig=work/'pack'/mode
 a,b=[{str(f.relative_to(p)):f.read_bytes() for f in p.rglob('*') if f.is_file()} for p in (check,orig)]
 assert a==b and len(a)==24
 for name,data in a.items():
  if not name.endswith('theme'):assert (resdir/mode/name).read_bytes()==data
 print(mode,'CAB - verified 24 identical files')
 check_theme(check/('Whistler-'+mode+'.theme'),mode,'native')
 check_theme(backup/('WhistlerLocal-'+mode+'.theme'),mode,'manual')
 check_theme(cldir/('Whistler-Contrast-'+mode+'.theme'),mode,'contrast')
assert len(seen_guids)==6
assert (stage/'更多选项'/'Professional-800x600.jpg').read_bytes()==(work/'source.jpg').read_bytes()
assert (stage/'使用说明.txt').read_text('utf-8-sig').startswith('Watercolor')
expected=['.ico','.ani','.cur','.theme','.png','.deskthemepack','.txt','.jpg']
allfiles=[f for f in stage.rglob('*') if f.is_file()]
assert all(f.suffix in expected for f in allfiles)
print('ZIP entries',len(allfiles),Counter(f.suffix for f in allfiles))
out=work/'artifacts'
out.mkdir(parents=True,exist_ok=True)
artifact=out/'Watercolor-Win10-11.zip'
with zipfile.ZipFile(artifact,'w',zipfile.ZIP_DEFLATED,compresslevel=9) as z:
 for f in sorted(allfiles,key=lambda f:(len(f.relative_to(stage).parts),f.name)):
  z.write(f,'Watercolor-Whistler/'+f.relative_to(stage).as_posix())
with zipfile.ZipFile(artifact) as z:
 assert z.testzip() is None and len(z.namelist())==len(allfiles)==55
 assert all('..' not in n and not n.startswith('/') and '\\' not in n and len(n)<120 for n in z.namelist())
 for f in allfiles:assert z.read('Watercolor-Whistler/'+f.relative_to(stage).as_posix())==f.read_bytes()
print(artifact,artifact.stat().st_size,hashlib.sha256(artifact.read_bytes()).hexdigest())
from shutil import copyfile
copyfile(stage/'Watercolor-Preview.png',out/'Watercolor-Preview.png')
for mode in ('Light','Dark'):
 new=work/('Whistler-'+mode+'.png')
 assert (work/'check'/mode/'DesktopBackground'/new.name).read_bytes()==new.read_bytes()

for asset in [t for t in stage.rglob('*') if t.is_file()]:
 assert not asset.read_bytes()[:2]==b'MZ'
print('No PE in native payload')
starter=work/'Start'
assert (starter/'Source'/'StartButton.bmp').read_bytes()[:2]==b'BM'
assert (starter/'Source'/'Whistler.ico').read_bytes()==(work/'check'/'Light'/'WSL2-Computer.ico').read_bytes()
assert (starter/'WhistlerStart.exe').read_bytes()[:2]==b'MZ'
assert len(list(starter.rglob('*.exe')))==1
for f in (starter/'ButtonStrips').glob('*.png'):
 size=struct.unpack_from('>2I',f.read_bytes(),16)
 assert size==((55,66) if f.stem.endswith('Start') else (29,75))
assert len(list((starter/'ButtonStrips').glob('*.png')))==4
extra=out/'Whistler-Start.zip'
items=[f for f in starter.rglob('*') if f.is_file()]
assert len(items)==14
with zipfile.ZipFile(extra,'w',zipfile.ZIP_DEFLATED,compresslevel=9)as z:
 for f in sorted(items):z.write(f,'Whistler-Start/'+f.relative_to(starter).as_posix())
with zipfile.ZipFile(extra)as z:
 assert z.testzip() is None and len(z.namelist())==14
 for f in items:assert z.read('Whistler-Start/'+f.relative_to(starter).as_posix())==f.read_bytes()
print('Optional package verified:',extra,extra.stat().st_size,hashlib.sha256(extra.read_bytes()).hexdigest())
