/* Gudao Rewind / deterministic, no files, no network. Units: 800 x 1000. */
(function(){
'use strict';
const PI=Math.PI,TAU=PI*2, {sin,cos,floor,max,min,abs,pow}=Math;
const clamp=x=>max(0,min(1,x)), ease=x=>{x=clamp(x);return x*x*(3-2*x)},mix=(a,b,k)=>a+(b-a)*k;
function random(seed){return ()=>((seed=(Math.imul(seed,1664525)+1013904223)>>>0)/4294967296)}
function surface(w,h){let s=document.createElement('canvas');s.width=w;s.height=h;return s}
function kit(c){
 function box(x,y,w,h,r,col,border,l=1){c.beginPath();c.roundRect(x,y,w,h,r);if(col){c.fillStyle=col;c.fill()}if(border){c.strokeStyle=border;c.lineWidth=l;c.stroke()}}
 function grad(x,y,x2,y2,...s){const g=c.createLinearGradient(x,y,x2,y2);s.forEach((a,i)=>Array.isArray(a)?g.addColorStop(...a):g.addColorStop(i/(s.length-1),a));return g}
 function halo(x,y,r,rgb,a=1,s=1){c.save();c.translate(x,y);c.scale(1,s);let h=c.createRadialGradient(0,0,0,0,0,r);h.addColorStop(0,'rgba('+rgb+','+a+')');h.addColorStop(1,'rgba('+rgb+',0)');c.fillStyle=h;c.fillRect(-r,-r,2*r,2*r);c.restore()}
 function path(pts,col,line,w=1){c.beginPath();pts.forEach(([x,y],i)=>i?c.lineTo(x,y):c.moveTo(x,y));if(col){c.closePath();c.fillStyle=col;c.fill()}if(line){c.strokeStyle=line;c.lineWidth=w;c.stroke()}}
 function label(t,x,y,size,col,align='left',font='GD, Microsoft YaHei, sans-serif',weight=700){c.fillStyle=col;c.font=weight+' '+size+'px '+font;c.textAlign=align;c.textBaseline='middle';c.fillText(t,x,y)}
 function circle(x,y,r,co,edge,w=1){c.beginPath();c.arc(x,y,r,0,TAU);if(co){c.fillStyle=co;c.fill()}if(edge){c.strokeStyle=edge;c.lineWidth=w;c.stroke()}}
 function screw(x,y){circle(x,y,8,'#110d0c52','#ffffff61');circle(x,y,6.2,grad(x-4,y-6,x+3,y+6,'#f5f2dc','#8e8b7c','#c2bbb0'));path([[x-3.6,y+2.6],[x+3.6,y-2.6]],null,'#57534b',2.7)}
 // Same 512-unit vector paths as the original web/logo.svg.
 function planet(x,y,r,ink){
  c.save();c.translate(x,y);c.scale(r/182,r/182);c.translate(-260,-259);
  c.save();c.translate(246,286);c.rotate(-PI/15);c.translate(-246,-286);
  circle(246,286,164);c.clip();
  box(48,90,264,180,48,ink||'#19B8A6');
  box(329,74,168,238,48,ink||'#4F76FF');
  box(37,288,173,214,44,ink||'#FF625C');
  box(228,288,291,222,50,ink||'#4F76FF');
  c.restore();
  c.translate(388,119);c.rotate(PI/15);
  box(-44,-44,88,88,22,ink||'#FFCA3A');c.restore()
 }
 return {box,grad,path,halo,label,circle,screw,planet}
}
const papers=[
 ['年终奖','年终奖发放单','¥ 88,000.00','演示金额','已核准','#196249','PAYROLL'],
 ['加班通知','加班通知','周六  08:00','全员到岗','特急','#b83522','NOTICE'],
 ['周报','本周工作报告','第  38  稿','最终修订版','重写','#2d55a7','REPORT'],
 ['自定义','自定义纸条','今天也要开心','写给自己','收到','#673894','MEMO']
];
const mono='Consolas, monospace';
function paper(id,custom){
 let sheet=surface(1080,1080),c=sheet.getContext('2d');c.scale(3,3);
 let {box,grad,path,halo,label,circle,planet}=kit(c),[,title,num,note,stamp,col,kind]=papers[id];
 box(0,0,360,360,0,grad(0,30,348,30,'#e9e4d6','#fffdf7','#fffdf8','#faf7ed','#ece6d8'));
 const rng=random(64);
 for(let i=0;i<2300;i++){c.fillStyle='rgba(110,80,24,'+rng()*.07+')';c.fillRect(rng()*360,rng()*360,rng()*1.4,.8)}
 planet(39,34,16);label('鼓捣星球',62,35,16,col);label('NO. 001-0'+(id+1),333,35,14,col,'right',mono);
 box(24,58,312,3,0,col);box(24,64,312,1,0,col);
 label(title,180,106,title.length>5?41:48,'#252829','center');
 label(kind.split('').join(' '),180,143,14,col,'center',mono);
 if(id!==3){
  box(22,166,316,102,7,col+'10',col+'56',1);
  label(note,38,187,17,col);
  label(num,178,229,(id===0?44:42),col,'center',id===0?'Arial':'GD, Microsoft YaHei, sans-serif',800);
 }else{
  let ch=Array.from(custom||num);let s=ch.length<=8?34:28;
  (ch.length>9?[ch.slice(0,9),ch.slice(9,18)]:[ch]).forEach((a,i)=>label(a.join(''),180,(ch.length>9?193:214)+i*39,s,col,'center'));
 }
 label('GD   /   2026',25,296,16,'#605e53','left',mono);
 for(let x=25;x<157;x+=2+floor(rng()*4))box(x,312,1+rng()*2,19,0,'#3d403b');
 c.save();c.translate(284,295);c.rotate(-.31);
 circle(0,0,47,null,'#d4372a',3);circle(0,0,41,null,'#d4372a',1.2);
 label(stamp,0,0,stamp.length===3?23:29,'#d4372a','center');planet(0,-25,8,'#d4372a');label('· GD ·',0,25,12,'#d4372a','center',mono);c.restore();
 box(0,0,360,360,0,grad(0,325,0,360,'#30230c00','#30230c19'));
 return sheet
}
// Precompute each flake's path. Lower edges of the document leave the cutter first.
// A height map makes the pile grow under the cutter; each bounce loses energy.
function fragments(){
 const rnd=random(662909),arr=[],bins=new Float32Array(50);bins.fill(818);
 for(let j=0;j<12;j++)for(let i=0;i<24;i++){
  let x=227+15*i, vx=(rnd()-.5)*372+(.5-i/24)*68, v=150+84*rnd(), gravity=1320, start=.22+(j+rnd()*.56)/12*2.20;
  let dx=max(157,min(643,x+vx*.56)),b=Math.round((dx-150)/10);
  let y=bins[b]-4-rnd()*3;
  for(let a=b-1;a<=b+1;a++)if(a>=0&&a<50)bins[a]=max(657,bins[a]-(a===b?8:3.25));
  let t=(Math.sqrt(v*v+2*gravity*(y-545))-v)/gravity;
  arr.push({i,j,x,vx,v,start,dx,y,t,side:rnd()*TAU,spin:(rnd()-.5)*12,end:(rnd()-.5)*2.4,bounce:4+11*rnd(),burn:rnd()*.48+abs(dx-400)/470,seed:rnd()})
 }
 return arr
}
const pieces=fragments();
function frame(c){
 const {box,grad,path,halo,label,circle,screw,planet}=kit(c);
 // Rubber feet and shadow, satin warm ABS shell and recessed cap.
 halo(400,951,395,'0,3,8',.92,.136);halo(400,958,350,'0,0,0',.93,.061);
 [139,548].forEach(x=>box(x,923,113,39,10,grad(x,929,x,962,'#101417','#303337','#0c0e0e')));
 box(80,410,640,537,59,grad(80,0,720,0,'#837b68',[.027,'#b4ad9f'],[.08,'#eae4d7'],[.23,'#eee9df'],[.72,'#e6dfd1'],[.925,'#d4cfc3'],[.982,'#9e9a8d'],'#655e54'),'#191a1b',2.5);
 box(81,471,638,475,58,grad(0,488,0,946,'#402b1dcc',[.16,'#82735b00'],[.86,'#fff7e600'],[.98,'#3e332969'],'#2b211a9c'));
 box(79,475,642,71,21,grad(0,504,0,546,'#060707','#0a07069c','#2f251200'));
 box(105,524,590,311,34,grad(0,523,0,835,'#4c483e','#706d64','#fffcef'));
 box(110,529,580,301,31,grad(90,590,701,770,'#242526','#464b4b','#191c1e'),'#373532',2);
 box(123,542,554,278,24,grad(400,544,400,820,'#080e14','#172936','#1c303b','#14242d','#090c10'),'#060a0c',3);
 halo(402,753,288,'76,117,132',.33,.65);
 for(let j=0;j<20;j++){box(137+j*27,560,2,240,1,'#a6c7d508')}
 box(130,549,540,43,0,grad(0,550,0,592,'#000c','#0000'));
 for(let n=0;n<12;n++)box(337+n*11,566,6,3,1,'#ffffff18');
}
function crown(c,theme=0){
 const {box,grad,path,halo,label,circle,screw,planet}=kit(c);
 // Each cap uses a face, bevel, edge, metal highlight and wordmark.
 const [face,mid,dark,rim,shine,ink]=[
   ['#303c52','#232e43','#101827','#43536f','#70829d','#f7f7ed'],
   ['#f1f3f2','#dadfea','#778391','#b0becb','#ffffff','#162636'],
   ['#1c514f','#153f40','#0b292c','#386b66','#70a698','#f0fffa']
 ][theme];
 box(75,398,650,123,36,grad(0,438,0,523,dark,'#171b20','#07090c'));
 box(74,385,652,128,36,grad(74,404,726,404,dark,[.023,rim],[.063,face],[.32,face],[.82,mid],[.95,face],[.985,rim],dark),'#0b1320',2);
 box(75,386,650,127,36,grad(0,417,0,513,'#ffffff33',[.1,'#ffffff08'],[.72,'#090d1700'],[.96,'#0b102544'],'#09101d9e'));
 c.beginPath();c.moveTo(80,389);c.lineTo(105,351);c.quadraticCurveTo(118,332,150,332);c.lineTo(650,332);c.quadraticCurveTo(682,332,695,351);c.lineTo(720,389);c.quadraticCurveTo(739,421,686,421);c.lineTo(114,421);c.quadraticCurveTo(61,421,80,389);c.fillStyle=grad(0,332,0,421,shine,rim,face,rim);c.fill();c.strokeStyle=shine;c.lineWidth=2;c.stroke();
 box(133,357,534,44,19,grad(0,358,0,401,dark,'#18202a',shine),rim,2);
 box(137,360,526,37,15,'#242935');box(146,366,508,25,10,'#0a0f17');
 for(let n=0;n<8;n++)for(let x of [155,594])box(x+n*6,370,2.5,18,1,'#393e47');
 planet(134,464,30);label('鼓捣星球',174,464,30,ink);
 box(321,442,2,43,1,'#899cb96f');
 for(let i=0;i<8;i++)box(345+i*10,453,5,23,3,grad(0,452,0,477,dark,'#09111c',rim));
 box(444,432,239,63,14,dark,rim,2);box(447,435,233,57,12,'#101820','#060c13',2);
}
function pane(c){
 const {box,grad,path,halo,label,circle,screw}=kit(c);
 c.save();box(122,541,556,280,24);c.clip();
 path([[99,541],[315,541],[192,826],[96,826]],grad(147,536,150,815,'#d2f4ff20','#f5fcff02'));
 path([[339,541],[368,541],[245,826],[216,826]],'#d7fcff09');
 path([[619,539],[670,539],[545,828],[494,828]],'#effaff08');
 box(124,542,553,280,24,grad(124,0,675,0,'#05091380',[.055,'#0b151f00'],[.9,'#0b151f00'],'#05081684'),'#ffffff2b',2);
 for(let i=0;i<12;i++)box(141,598+17*i,i%3===0?19:9,2,1,'#f4fffd73');
 box(125,545,550,273,24,null,'#e8fcff33',1.7);
 c.restore();
 for(let x of [126,674])for(let y of [544,815])screw(x,y);
}
function button(c,i,active,pressed,pulse,desktop){
 const {box,grad,path,halo,label,circle}=kit(c);
 const w=174, x=121+i*192,y=852;
 let co=[['#47535e','#252e37','#10161c','#fff9e9'],['#ff9953','#ff5b12','#a53203','#331b10'],['#98f7dd','#57dcbc','#147b64','#0c372f']][i];
 c.save();c.translate(x,y);box(-4,-4,w+8,76,21,'#8a8074','#fff8e088',2);box(-2,-2,w+4,73,20,'#1d1e21');
 if(active && i>0)halo(w/2,33,126,i===1?'255,85,16':'80,255,189',.37+.1*sin(pulse*4),.58);
 box(1,3,w-2,64,17,co[2]);c.translate(0,pressed?7:0);
 box(1,0,w-2,58,16,grad(0,0,0,58,co[0],co[1]),'#ffffff78',1.5);
 if(!active)box(1,0,w-2,58,16,'#d7d4cc91');
 c.globalAlpha=active?1:.58;
 let s=co[3];label([desktop?'记录':'碎纸','点火','后悔'][i],102,28,29,s,'center');
 c.translate(40,29);c.lineWidth=3.4;c.lineCap='round';c.lineJoin='round';c.strokeStyle=s;c.fillStyle=s;
 if(i===0&&desktop){box(-12,-14,24,28,3,null,s,2.8);for(let j=-6;j<=6;j+=6)box(-7,j,14,2,1,s)}else if(i===0){box(-11,-12,22,10,1,null,s,2.8);box(-15,1,30,3,1,s);for(let j=-9;j<=9;j+=6)box(j-1.4,7,3,7,1,s)}
 else if(i===1){c.beginPath();c.moveTo(-1,-17);c.bezierCurveTo(0,-6,-14,-4,-12,5);c.bezierCurveTo(-10,18,10,17,12,5);c.quadraticCurveTo(13,-3,8,-8);c.lineTo(6,-2);c.quadraticCurveTo(6,-12,-1,-17);c.fill();c.fillStyle=co[0];c.beginPath();c.moveTo(1,0);c.quadraticCurveTo(-10,10,0,12);c.quadraticCurveTo(9,12,1,0);c.fill()}
 else{c.beginPath();c.moveTo(-12,-4);c.lineTo(2,-4);c.bezierCurveTo(15,-4,15,12,2,12);c.lineTo(-4,12);c.stroke();path([[-5,-11],[-13,-4],[-5,3]],null,s,3.8)}
 c.restore()
}
function create(canvas,ratio=1,theme=0){
 let c=canvas.getContext('2d');let s=ratio;
 canvas.width=800*s;canvas.height=1000*s;
 function cache(fn){let b=surface(800*s,1000*s),ctx=b.getContext('2d');ctx.scale(s,s);fn(ctx);return b}
 let back=cache(frame),head=cache(c=>crown(c,theme)),glass=cache(pane);
 let stock=papers.map((p,i)=>paper(i));
 const {box,grad,path,halo,label,circle}=kit(c);
 function draw({id=0,t=0,time=0,pressed=-1,reverse=false,drag=0,swap=0,custom='',hover=-1,desktop=false,showcase=false}={}){
  if(id===3&&custom!==stock[3].custom){stock[3]=paper(3,custom);stock[3].custom=custom}
  const sheet=stock[id],k=ease((t-.02)/2.36),burn=t-3.4;
  const moving=t>0&&t<3.4,firing=burn>0&&burn<2.4;
  c.setTransform(s,0,0,s,0,0);c.clearRect(0,0,800,1000);c.save();
  if(!desktop&&t>0&&t<2.6)c.translate(sin(t*86)*1.25,cos(t*48)*1.4);
  c.drawImage(back,0,0,800,1000);c.drawImage(head,0,0,800,1000);
  if(k<1&&!desktop){
   c.save();box(87,-100,626,481,5);c.clip();
   let d=drag*(1-k),shift=swap*396;
   c.translate(400-shift,381+k*371+d+sin(time*2)*1.8*(1-k));c.rotate(-.035*(1-ease(t/.5))-.18*swap);
   box(-172,-354,363,365,3,'#0713204f');
   c.drawImage(sheet,-180,-360,360,360);
   c.restore();
   c.fillStyle=grad(0,341,0,381,'#15090100','#180e0861');c.fillRect(214,345,374,36);
  }
  box(148,381,504,10,4,grad(0,381,0,391,'#101215','#434749','#070a0b'));
  for(let q of [191,609])path([[q-7,409],[q+7,409],[q,402]],'#8c3a12');
  let led=reverse?'#72ffe0':firing?'#ffbc56':moving?'#ffb161':t>=5.8?'#f8a060':'#8bffce';
  let state=reverse?'正在复原':t<=0?'等待进纸':moving?'正在碎纸':t<=3.4?'碎纸完成':firing?'正在焚烧':'只剩灰烬';
  if(!desktop){halo(470,464,17,reverse?'55,242,179':'240,171,93',.28);circle(470,464,5.2,led);
  label(state,490,463,22,led);
  for(let a=0;a<7;a++){let h=moving||reverse||firing?8+23*abs(sin((a+1)*1.41+t*7)):6+3*a;box(598+a*9,464-h/2,5,h,1.6,(moving||reverse||a<4)?led:'#475451')}
  }
  c.save();box(124,543,552,275,23);c.clip();
  let g=grad(0,543,0,576,'#171a1c','#94a0a3','#3e474d','#11161c');
  box(173,542,454,33,3,g);
  for(let i=0;i<30;i++){
   let x=175+15*i;box(x,541,5,34,1,'#0c151bcc');
   box(x+5,543+((t*125+i%2*12)%24),8,6,1,'#ffffff49');
  }
  if(reverse)halo(400,573,310,'24,255,207',.49,.76);
  for(const q of pieces){
   let u=t-q.start;if(u<0)continue;
   let fall=min(q.t,u),r=fall/q.t,hit=max(0,u-q.t);
   let x=mix(q.x,q.dx,r)+sin(q.side+fall*14)*10*sin(r*PI);
   let y=545+q.v*fall+660*fall*fall-max(0,sin(min(1,hit*6)*PI))*q.bounce;
   let rot=mix(q.spin*fall,q.end+PI/2,ease(hit/.19));
   let b=ease((burn-q.burn)/.55);
   let h=31*(.29+.71*abs(cos(q.spin*fall*2+q.side+hit*(1-ease(hit/.2))))),w=14.8;
   if(b>0){y=mix(y,815-(823-q.y)*.18,b);x+=12*sin(q.side)*b;w*=1-.47*b;h*=1-.84*b;rot=mix(rot,q.end*.72,b)}
   c.save();c.translate(x,y);c.rotate(rot);
   if(b<.99){c.drawImage(sheet,q.i*45,(11-q.j)*90,45,90,-w/2,-h/2,w,h);
   c.fillStyle='rgba(4,11,19,'+(.06+.24*abs(sin(rot*1.5+q.side))+b*.65)+')';c.fillRect(-w/2,-h/2,w,h)}
   if(b>0){c.globalAlpha=b;c.fillStyle=b<.71?'#ff7722':q.seed>.922?'#f87936':'hsl(20,7%,'+(20+q.seed*40)+'%)';c.fillRect(-w*.5,-h*.5,w,h)}
   c.restore()
  }
  if(firing)flames(c,burn);
  if(burn>1.5)halo(394,811,230,'255,73,4',.22*ease((burn-1.5)*2),.18);
  c.restore();c.drawImage(glass,0,0,800,1000);
  if(firing){let p=ease(burn/.45)*(1-ease((burn-1.25)/1.07));halo(398,749,400,'255,83,7',.24*p,.68)}
  const allowed=[t===0,t===3.4,t>0];
  for(let i=0;i<3;i++)button(c,i,desktop||showcase&&i===0||allowed[i]||pressed===i||reverse&&i===2,pressed===i,time,desktop||showcase);
  c.restore()
 }
 return {draw}
}
function flames(c,t){
 const {halo,circle,grad}=kit(c);
 let energy=ease(t/.4)*(1-ease((t-1.33)/1.02));
 if(!energy)return;
 c.save();c.globalAlpha=energy;halo(394,780,384,'255,54,2',1,.88);
 c.globalAlpha=1;
 for(let layer=0;layer<4;layer++){
  let m=[1.28,1.04,.8,.48][layer],a=layer*.7;
  let cols=[['#ff30006b','#ff2b00'],['#ff7903','#ff4d00'],['#ffbd17','#ff7700'],['#ffffbc','#ffe431']][layer];
  c.fillStyle=grad(0,588,0,817,cols[0],cols[1]);
  c.beginPath();c.moveTo(132,827);
  for(let j=0;j<=36;j++){
   let x=138+j*14.6, n=x*.06+a;
   let f=.43+.28*sin(n+t*11)+.16*sin(n*2.13-t*14.1)+.15*cos(n*.49+t*18);
   let h=max(0,(54+f*147)*m*(1-.38*pow((x-400)/266,2))*(.95+.05*sin(t*31))*energy*ease((t-abs(x-400)*.0014)/.36));
   c.quadraticCurveTo(x+7,835-h*.46,x+14*sin(n+t*8)*energy,822-h)
  }
  c.lineTo(671,831);c.closePath();c.fill()
 }
 c.globalCompositeOperation='lighter';
 for(let i=0;i<86;i++){
  let z=(i*.618+t*(.78+.37*cos(i*981)))%1,x=169+((i*127.381)%443)+sin(i+t*3)*24*z,y=822-z*304;
  c.globalAlpha=energy*(1-z);c.fillStyle=i%2?'#ffd997':'#ff6320';c.beginPath();c.ellipse(x,y,1.1+i%2,2+i%6,sin(i+t),0,TAU);c.fill()
 }
 c.restore()
}
window.GudaoMachine={create,papers,kit,clamp,ease,mix,fragments:pieces.length};
})();
