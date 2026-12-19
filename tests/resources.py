import ctypes as c
from ctypes import wintypes as w
import sys, struct
from pathlib import Path
user=c.WinDLL('user32',use_last_error=True)
gdi=c.WinDLL('gdi32',use_last_error=True)
class ICONINFO(c.Structure):
 _fields_=[('icon',w.BOOL),('x',w.DWORD),('y',w.DWORD),('mask',w.HBITMAP),('color',w.HBITMAP)]
class BITMAP(c.Structure):
 _fields_=[('type',w.LONG),('width',w.LONG),('height',w.LONG),('stride',w.LONG),('planes',w.WORD),('bpp',w.WORD),('bits',c.c_void_p)]
def proc(dll,name,res,*types):
 f=getattr(dll,name);f.restype=res;f.argtypes=types;return f
load=proc(user,'LoadImageW',w.HANDLE,w.HINSTANCE,w.LPCWSTR,w.UINT,c.c_int,c.c_int,w.UINT)
loadcur=proc(user,'LoadCursorFromFileW',w.HANDLE,w.LPCWSTR)
info=proc(user,'GetIconInfo',w.BOOL,w.HANDLE,c.POINTER(ICONINFO))
obj=proc(gdi,'GetObjectW',c.c_int,w.HANDLE,c.c_int,c.POINTER(BITMAP))
free=proc(gdi,'DeleteObject',w.BOOL,w.HANDLE)
freeicon=proc(user,'DestroyIcon',w.BOOL,w.HANDLE)
freecur=proc(user,'DestroyCursor',w.BOOL,w.HANDLE)
def check(path,sz,kind):
 p=str(path.resolve())
 h=load(None,p,kind,sz,sz,0x10) if sz else loadcur(p)
 if not h:raise Exception(p,sz,c.WinError(c.get_last_error()))
 ii=ICONINFO();assert info(h,c.byref(ii)),(p,c.get_last_error())
 bmp=BITMAP();assert obj(ii.color,c.sizeof(bmp),c.byref(bmp))>0
 assert bool(ii.icon)==(kind==1)
 wd,ht=bmp.width,bmp.height
 assert wd==ht and bmp.bpp==32,(p,sz,wd,ht,bmp.bpp)
 assert 0<=ii.x<wd and 0<=ii.y<ht
 for b in [ii.mask,ii.color]:
  if b:free(b)
 (freecur if kind==2 else freeicon)(h)
 return (wd,ii.x,ii.y)

import csv, math
dc=proc(gdi,'CreateCompatibleDC',w.HDC,w.HDC)(None)
dibsec=proc(gdi,"CreateDIBSection",w.HBITMAP,w.HDC,c.c_void_p,w.UINT,c.POINTER(c.c_void_p),w.HANDLE,w.DWORD)
select=proc(gdi,"SelectObject",w.HANDLE,w.HDC,w.HANDLE)
draw=proc(user,"DrawIconEx",w.BOOL,w.HDC,c.c_int,c.c_int,w.HANDLE,c.c_int,c.c_int,w.UINT,w.HBRUSH,w.UINT)
flush=proc(gdi,"GdiFlush",w.BOOL)


def draw_frames(path,size,kind):
 # Ask Windows to render each scaled resource in an offscreen BGRA buffer.
 ptr=c.c_void_p()
 hdr=c.create_string_buffer(struct.pack('<Iii2H6I',40,size,-size,1,32,0,size*size*4,0,0,0,0))
 bitmap=dibsec(dc,hdr,0,c.byref(ptr),None,0)
 assert bitmap
 old=select(dc,bitmap)
 handle=load(None,str(path.resolve()),kind,size,size,0x10)
 assert handle
 try:
  frames=set()
  for frame in range(8 if path.suffix=='.ani' else 1):
   c.memset(ptr,0,size*size*4)
   assert draw(dc,0,0,handle,size,size,frame,None,3)
   flush()
   raw=c.string_at(ptr,size*size*4)
   assert any(raw[3::4]),(path,size,'missing alpha')
   frames.add(raw)
  assert len(frames)==(8 if path.suffix=='.ani' else 1),(path,size,len(frames))
  return len(frames)
 finally:
  select(dc,old);free(bitmap)
  (freecur if kind==2 else freeicon)(handle)

def test(root, report):
 total=0
 resolutions={}
 for f in sorted(root.rglob('*')):
  if f.suffix not in ('.ico','.cur','.ani'):continue
  data=f.read_bytes()
  if f.suffix=='.ani':data=data[data.index(b'icon')+8:]
  magic,kind,count=struct.unpack_from('<3H',data)
  assert magic==0 and kind==(1 if f.suffix=='.ico' else 2)
  sizes={}
  for k in range(count):
   width,height,_,_,x,y,nbytes,off=struct.unpack_from('<4B2H2I',data,6+k*16)
   assert off+nbytes<=len(data) and width==height
   sizes[width or 256]=(x,y)
  if kind==2:check(f,0,kind);total+=1
  for sz in sizes:
   wd,x,y=check(f,sz,kind)
   assert wd==sz and (kind==1 or (x,y)==sizes[sz]),(f,sz,(x,y),sizes[sz])
   total+=1
  resolutions[f]=sizes
 assert len(resolutions)==44
 print(len(resolutions),'assets;',total,'native loads including default cursors')
 scales=[100,125,150,175,200,225,250,275,300,350,400,450,500]
 with report.open('w',newline='',encoding='utf-8') as fo:
  output=csv.writer(fo)
  output.writerow(['scale_pct','dpi','desktop_px','cursor_px','icons_loaded','pointers_loaded','max_hotspot_delta_px','animated_frames','non_native_size_requests','result'])
  for scale in scales:
   errors=[];counts=[0,0,0];animated=0;resampled=0
   for path,sizes in resolutions.items():
    kind=1 if path.suffix=='.ico' else 2
    for logical in ([16,32,48] if kind==1 else [32]):
     requested=(logical*scale+50)//100
     actual,x,y=check(path,requested,kind)
     assert actual==requested
     if kind==2:
      x32,y32=sizes[32]
      errors.append(max(abs(x-x32*scale/100),abs(y-y32*scale/100)))
     n=draw_frames(path,requested,kind)
     if n>1:animated+=n
     counts[kind]+=1
     resampled+=int(requested not in sizes)
   print('scale',scale,'max hot spot error',max(errors),'px, resampled',resampled,'frames',animated)
   assert max(errors)<=.5 and counts==[0,30,34] and animated==32
   output.writerow([scale,96*scale//100,48*scale//100,32*scale//100,*counts[1:],max(errors),animated,resampled,'PASS'])

if __name__=='__main__':
 try:
  test(Path(sys.argv[1] if len(sys.argv)>1 else 'check'),Path('reports/asset-scaling.csv'))
 finally:
  proc(gdi,'DeleteDC',w.BOOL,w.HDC)(dc)
