const $=s=>document.querySelector(s),cv=$('canvas'),api=GudaoMachine, doc=$('#docs'),entry=$('#write'),hint=$('#hint'),demo=$('#demo');
let skin=0;
try{skin=Math.max(0,api.skins.indexOf(localStorage.getItem('gudao.rewind.skin')))}catch{}
const {draw,setSkin}=api.create(cv,Math.min(2.5,Math.max(1.4,devicePixelRatio)),skin);
const gallery=$('#gallery'),tiles=$('#tiles');
function chooseSkin(i){
 skin=i;setSkin(i);
 try{localStorage.setItem('gudao.rewind.skin',api.skins[i])}catch{}
 gallery.close()
}
$('#skin').onclick=()=>{
 if(!tiles.children.length)api.skins.forEach((name,i)=>{
   let b=document.createElement('button'),pic=document.createElement('canvas'),title=document.createElement('span');
   title.textContent=name;api.thumbnail(pic,i);b.append(pic,title);
   b.onclick=()=>chooseSkin(i);
   b.onpointerenter=()=>setSkin(i);
   b.onpointerleave=()=>setSkin(skin);
   tiles.append(b)
 });
 Array.from(tiles.children).forEach((b,i)=>b.setAttribute('aria-pressed',String(i===skin)));
 gallery.showModal();tiles.children[skin].focus()
};
gallery.onclose=()=>setSkin(skin);
$('#close-skins').onclick=()=>gallery.close();
gallery.onclick=e=>{if(e.target===gallery)gallery.close()};
let t=0,id=0,drag=0,move=null,pressed=-1,dt=0,swap=0,down=null,autoplay=false,queue=0,active=true,audio,source,fx;
const pads=[$('#drop'),$('#fire'),$('#undo')];
function noise(mode,duration) {
 if(!active)return;
 try {
  audio??=new (window.AudioContext||window.webkitAudioContext)();
  audio.resume();let sr=audio.sampleRate,n=Math.floor(sr*duration),buf=audio.createBuffer(1,n,sr),a=buf.getChannelData(0);
  let z=0;
  for(let i=0;i<n;i++){
   let x=i/sr,r=x/duration,f=Math.min(1,x*35,(duration-x)*12);
   let b=Math.random()*2-1;z=.88*z+.12*b;
   a[i]=f*(mode===0?(.08*Math.sin(585*x)+.18*z+.02*b)*(.76+.24*Math.sin(x*133)):mode===1?.39*z*(1-r*.7)+.018*b:mode===2?(.07*Math.sin(6.28*(185*x+180*x*x))+.25*z)*(.74+.26*Math.cos(x*76)):Math.sin(4400*x)*.1)
  }
  if(source){try{source.stop()}catch{}}
  source=audio.createBufferSource();source.buffer=buf;source.connect(audio.destination);source.start()
 }catch{}
}
function now(){return performance.now()/1000}
function pauseDemo(){autoplay=false;clearTimeout(queue);$('#demo span').textContent='看一遍演示'}
function sync(){
 pads.forEach((k,i)=>k.disabled=i===2?t===0||move?.to===0:!!move||t!==[0,3.4][i]);
 let s=move?move.to===0?'正在倒带，纸屑原路返回':move.to===3.4?'正在碎纸…':'正在焚烧…':t===0?'下拖纸张，或按「碎纸」':t===3.4?'点火烧掉，还是按「后悔」？':'按「后悔」把它救回来';
 if(hint.textContent!==s)hint.textContent=s;
 entry.disabled=!!move||t!==0;
}
function go(i,auto=false){
 if(!auto)pauseDemo();
 if(i<0||i>2||pads[i].disabled)return;
 drag=0;down=null;
 let to=[3.4,5.8,0][i],dur=i===2?Math.max(.6,t*.61):to-t;
 pressed=i;dt=now();move={at:dt,from:t,to,dur};noise(i,dur);sync()
}
function select(x){
 pauseDemo();id=x;t=0;move=null;drag=0;swap=now();pressed=-1;noise(3,.055);
 Array.from(doc.children).forEach((b,i)=>b.setAttribute('aria-pressed',i===x?'true':'false'));
 entry.hidden=x!==3;sync();if(x===3)entry.focus()
}
api.papers.forEach(([name],i)=>{
 let b=document.createElement('button');b.setAttribute('aria-pressed',i?'false':'true');
 const paths=['M4 10h16v10H4zM3 6h18v4H3zM12 6v14M12 6Q5 6 7 3T12 6T17 3T12 6','M4 9h16v12H4zM4 9V5h16v4M8 3v4m8-4v4m-8 7h4m-4 3h7','M6 3h8l5 5v13H6zM9 12h7m-7 4h6M14 3v5h5','M4 20l5-1L21 7l-4-4L5 15zM14 6l4 4'];
 b.innerHTML='<svg viewBox="0 0 24 24"><path d="'+paths[i]+'"/></svg>'+name;b.onclick=()=>select(i);doc.append(b)
});
pads.forEach((b,i)=>b.onclick=()=>go(i));
demo.onclick=()=>{
 if(autoplay){pauseDemo();return}
 select(id);autoplay=true;$('#demo span').textContent='停止演示';go(0,true)
};
$('#sound').onclick=()=>{
 active=!active;$('#sound').setAttribute('aria-pressed',String(active));
 $('#sound span').textContent=active?'音效开':'音效关';$('#waves').setAttribute('d',active?'M16 8q4 4 0 8m3-11q7 7 0 14':'M16 9l6 6m0-6l-6 6');
 if(!active)source?.stop();else noise(3,.07)
};
cv.onpointerdown=e=>{
 let pos=cv.getBoundingClientRect(),y=(e.clientY-pos.top)*1000/pos.height,x=(e.clientX-pos.left)*800/pos.width;
 if(!move&&t===0&&x>201&&x<601&&y<387){
  cv.setPointerCapture(e.pointerId);down=y;drag=0;pauseDemo()
 }
};
cv.onpointermove=e=>{
 let pos=cv.getBoundingClientRect(),y=(e.clientY-pos.top)*1000/pos.height,x=(e.clientX-pos.left)*800/pos.width;
 if(down!=null)drag=Math.min(125,Math.max(0,y-down));
 cv.style.cursor=down!=null?'grabbing':(!move&&t===0&&x>201&&x<601&&y<387?'grab':'auto')
};
cv.onpointerup=()=>{if(down!=null){let pushed=drag;down=null;go(0);if(move)move.at-=pushed?2.36*Math.acos(1-2*pushed/371)/Math.PI:0;drag=0}};
cv.onpointercancel=()=>{down=null;drag=0};
document.addEventListener('keydown',e=>{
 if(gallery.open||e.target.tagName==='INPUT'||e.target.tagName==='BUTTON'||e.repeat||e.altKey||e.ctrlKey||e.metaKey)return;
 if(e.code==='Space'){e.preventDefault();go(t===0?0:t===3.4?1:2)}
 if(e.code==='KeyZ')go(2)
});
for(const ev of ['dragover','drop'])window.addEventListener(ev,e=>e.preventDefault());
let lastFrame=0;
function tick(){
 let tm=now();
 if(!move&&down===null&&tm-swap>.25&&tm-lastFrame<.050){requestAnimationFrame(tick);return}
 lastFrame=tm;
 if(move){
  let p=api.clamp((tm-move.at)/move.dur);t=api.mix(move.from,move.to,p);
  if(p>=1){t=move.to;move=null;if(autoplay){
   if(t===0)pauseDemo();else queue=setTimeout(()=>go(t===3.4?1:2,true),560)
  }}
  sync()
 }
 draw({id,t,time:tm,drag,pressed:tm-dt<.21?pressed:-1,reverse:move?.to===0,swap:swap?1-api.ease((tm-swap)/.24):0,custom:entry.value});
 requestAnimationFrame(tick)
}
sync();tick();
