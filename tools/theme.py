from pathlib import Path
from uuid import uuid5, NAMESPACE_URL
from shutil import copyfile
import subprocess as sp
import os, re, sys, configparser, struct
from collections import OrderedDict
work=Path.cwd()
stage=work/'release'
stage.mkdir(exist_ok=True)
extras=stage/'更多选项'
cldir=extras/'经典配色（会启用对比度模式）'
backup=extras/'手动安装'
resdir=backup/'WhistlerAssets2'
for d in [cldir,backup,resdir]:d.mkdir(exist_ok=True,parents=True)
def write_txt(path,body,enc='utf-16'):
 path.write_bytes((body.strip().replace('\r\n','\n')+'\n').replace('\n','\r\n').encode(enc))
def guid(name):
 return '{'+str(uuid5(NAMESPACE_URL,'wc-user-Whistler.2/'+name)).upper()+'}'
def add(name, pairs):
 return '['+name+']\n'+''.join(k+'='+str(v)+'\n' for k,v in pairs.items())+'\n'
def header(name):
 return add("Theme",dict(DisplayName=name, ThemeId=guid(name),SetLogonBackground=0))
def selector():
 return add("MasterThemeSelector",dict(MTSM="RJSPBS"))
icons={'20D04FE0-3AEA-1069-A2D8-08002B30309D':{'DefaultValue':'Computer'},
       '59031A47-3F72-44A7-89C5-5595FE6B30EE':{'DefaultValue':'Files'},
       'F02C1A0D-BE21-4350-88B0-7367FC96EF3C':{'DefaultValue':'Network'},
       '645FF040-5081-101B-9F08-00AA002F954E':{'Full':'Full','Empty':'Empty'}}
roles='Arrow Help AppStarting Wait Crosshair IBeam NWPen No SizeNS SizeWE SizeNWSE SizeNESW SizeAll UpArrow Hand Pin Person'.split()
def native(mode,manual):
 name='Watercolor Whistler '+mode+(' Local' if manual else '')
 root='%LOCALAPPDATA%\\Microsoft\\Windows\\Themes\\WhistlerAssets2\\'+mode+'\\' if manual else ''
 pic=root+'DesktopBackground\\Whistler-'+mode+'.png'
 prefix=root+'WS'+mode[0]+'2-'
 accent='316AC5' if mode=='Light' else '5297F9'
 out=header(name)
 for cls,items in icons.items():
  out+=add('CLSID\\{'+cls+'}\\DefaultIcon',{k:prefix+v+'.ico' for k,v in items.items()})
 cur={r:prefix+r+('.ani' if r in ['AppStarting','Wait'] else '.cur') for r in roles}
 cur["DefaultValue"]='Watercolor Whistler '+mode
 out+=add(r'Control Panel\Cursors',cur)
 out+=add(r'Control Panel\Desktop',dict(Wallpaper=pic,TileWallpaper=0,WallpaperStyle=10,Pattern='',MultimonBackgrounds=0,PicturePosition=4,WindowsSpotlight=0))
 out+=add('VisualStyles',dict(Path=r'%ResourceDir%\Themes\Aero\Aero.msstyles',ColorStyle='NormalColor',Size='NormalSize',AutoColorization=0,ColorizationColor='0xC4'+accent,SystemMode=mode,AppMode=mode,VisualStyleVersion=10))
 return out+selector()
def color(s):
 return ' '.join(str(x) for x in bytes.fromhex(s))
# Standard color pairs for the optional built-in contrast renderer. Its desktop has no wallpaper.
colors={
'ActiveTitle':('275BB0','264D8F'),
'Background':('004E98','0C1930'),
'ButtonFace':('EBEBE4','20334F'),
'ButtonText':('142543','F1F6FF'),
'GrayText':('4D5E70','B1C5DD'),
'Hilight':('2457AA','9AC9FF'),
'HilightText':('FFFFFF','07182C'),
'HotTrackingColor':('154D9F','A2D1FF'),
'InactiveTitle':('D0DFF6','26364C'),
'InactiveTitleText':('273857','DCEAFF'),
'TitleText':('FFFFFF','FFFFFF'),
'Window':('FFFFFF','101C30'),
'WindowText':('112240','F1F6FF'),
'Scrollbar':('EBEBE4','20334F'),
'Menu':('F4F4F0','182A42'),
'WindowFrame':('224875','ADC8EB'),
'MenuText':('142543','F3F7FF'),
'ActiveBorder':('316AC5','82BAFF'),
'InactiveBorder':('7588A9','627B9D'),
'AppWorkspace':('B5C8E3','0C1930'),
'ButtonShadow':('8799AB','0A1527'),
'ButtonHilight':('FFFFFF','5179AD'),
'ButtonDkShadow':('4B627D','050D1E'),
'ButtonLight':('F7F8FC','365785'),
'InfoText':('142543','F1F6FF'),
'InfoWindow':('FFFFE1','223752'),
'ButtonAlternateFace':('DCEAFF','20406D'),
'GradientActiveTitle':('316AC5','1B3869'),
'GradientInactiveTitle':('BACEEB','1D2F49'),
'MenuHilight':('2457AA','9AC9FF'),
'MenuBar':('F4F4F0','182A42')}
def classic(mode):
 dark=mode=='Dark'
 out=header('Whistler Classic '+mode+' (Contrast)')
 out+=add(r'Control Panel\Colors',{k:color(v[dark]) for k,v in colors.items()})
 out+=add(r'Control Panel\Desktop',dict(Wallpaper='',TileWallpaper=0,WallpaperStyle=10,Pattern=''))
 out+=add('VisualStyles',dict(Path=r'%SystemRoot%\Resources\Themes\Aero\AeroLite.msstyles',ColorStyle='NormalColor',Size='NormalSize',HighContrast=(3 if dark else 4)))
 return out+selector()
def build(mode):
 src=work/'pack'/mode
 fname='Whistler-'+mode
 theme=fname+'.theme'
 (src/'DesktopBackground').mkdir(exist_ok=True)
 copyfile(work/(fname+'.png'),src/'DesktopBackground'/(fname+'.png'))
 write_txt(src/theme,native(mode,False))
 write_txt(backup/('WhistlerLocal-'+mode+'.theme'),native(mode,True))
 write_txt(cldir/('Whistler-Contrast-'+mode+'.theme'),classic(mode))
 allfiles=[p for p in sorted(src.rglob('*')) if p.is_file() and p.name!=theme]
 assert len(allfiles)==23
 for f in allfiles:
  t=resdir/mode/f.relative_to(src)
  t.parent.mkdir(exist_ok=True,parents=True)
  copyfile(f,t)
 cab=stage/(fname+'.deskthemepack')
 lines=['.OPTION EXPLICIT','.Set CabinetNameTemplate='+cab.name,
        '.Set Cabinet=on','.Set Compress=on','.Set CompressionType=MSZIP',
        '.Set MaxCabinetSize=0','.Set MaxDiskSize=0','.Set MaxDiskFileCount=0',
        '.Set DiskDirectoryTemplate=release','.Set RptFileName='+mode+'.rpt','.Set InfFileName='+mode+'.inf',
        f'"pack\\{mode}\\{theme}" "{theme}"']
 for f in sorted(allfiles,key=lambda p:(len(p.relative_to(src).parts),p.name)):
  rel=f.relative_to(src)
  if len(rel.parts)>1:lines.append('.Set DestinationDir=DesktopBackground')
  lines.append('"'+str(f.relative_to(work))+'" "'+f.name+'"')
 ddf=work/(mode+'.ddf');write_txt(ddf,'\n'.join(lines),'ascii')
 result=sp.run(['makecab.exe','/V1','/F',ddf.name],cwd=work,stdout=sp.PIPE,stderr=sp.STDOUT)
 if result.returncode:print(result.stdout.decode('gbk',errors='replace'));result.check_returncode()
 print(cab.name,cab.stat().st_size)
 assert cab.read_bytes()[:4]==b'MSCF'
if __name__=='__main__':
 for m in ('Light','Dark'):build(m)
 copyfile(work/'source.jpg',extras/'Professional-800x600.jpg')
