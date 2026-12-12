"""Transparent housing + animated paper chamber, compiled into the WPF widget."""
from pathlib import Path
import base64,struct
from playwright.sync_api import sync_playwright
r=Path(__file__).resolve().parents[1]
dest=r/'desktop/assets'
dest.mkdir(exist_ok=True)
data={}
svg=(r/'web/logo.svg').read_bytes()
# Preserve the original standalone 512px-to-256px application icon pipeline.
icon_svg=svg.replace(b'<svg ',b'<svg width="512" height="512" ',1)

# Replace only the in-memory desktop renderer. The web release is independent.
engine=(r/'web/engine.js').read_text(encoding='utf-8')
start=' function planet(x,y,r,ink){'
end=' return {box,grad,path,halo,label,circle,screw,planet}'
if engine.count(start)!=1 or engine.count(end)!=1:
 raise RuntimeError('Review the desktop logo adapter against the current engine')
before,body=engine.split(start)
_,after=body.split(end)
engine=before+"""
 function planet(x,y,r,ink){
  // No monochrome, rotated mark on the stamp. Keep its rings and lettering.
  if(ink)return;
  const s=r/182;
  c.drawImage(window.nativeLogo,x-260*s,y-259*s,512*s,512*s);
 }
"""+end+after
with sync_playwright() as p:
 b=p.chromium.launch(headless=True,channel='msedge')
 pg=b.new_page(offline=True)
 pg.add_script_tag(content=engine)
 pg.evaluate("""async([svg,iconSvg])=>{
 let img=new Image();img.src='data:image/svg+xml;base64,'+svg;await img.decode();window.nativeLogo=img;
 const icon=new Image();icon.src='data:image/svg+xml;base64,'+iconSvg;await icon.decode();
 const m=document.createElement('canvas'),part=document.createElement('canvas');
 let a=GudaoMachine.create(m,2),c=part.getContext('2d');
 window.sprite=(i)=>{
   if(i>=175){a.setSkin(i-174);i=-1}
   let sz=i===-2?[256,256]:i===-1?[1000,1250]:[756,378];
   part.width=sz[0];part.height=sz[1];c.imageSmoothingQuality='high';
   if(i===-2){c.drawImage(icon,61,61,390,395,0,0,256,256)}
   else{
    a.draw({id:2,t:Math.max(0,i/30),desktop:true});
    if(i===-1){c.drawImage(m,0,0,1000,1250)}
    else c.drawImage(m,260,1104,1080,540,0,0,756,378)
   }
   return part.toDataURL(i<0?'image/png':'image/jpeg',.925).split(',')[1]
 }
}""",[base64.b64encode(blob).decode() for blob in (svg,icon_svg)])
 count=pg.evaluate('GudaoMachine.skins.length')
 for i in range(-2,174+count):
  data[i]=base64.b64decode(pg.evaluate('i=>sprite(i)',i))
 b.close()
(dest/'logo.png').write_bytes(data[-2])
(dest/'base.png').write_bytes(data[-1])
(dest/'brand.ico').write_bytes(struct.pack('<HHHBBBBHHII',0,1,1,0,0,0,0,1,32,len(data[-2]),22)+data[-2])
with (dest/'art.bin').open('wb') as f:
 for val in data.values(): f.write(struct.pack('<I',len(val))+val)
print('Graphics embedded',sum(map(len,data.values())))
