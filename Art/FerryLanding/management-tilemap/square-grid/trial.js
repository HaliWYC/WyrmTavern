'use strict';
const $ = sel=>document.querySelector(sel);
const canvas=$('canvas'),ctx=canvas.getContext('2d');
const {width,height,tile,nodes,floor,stairBounds,obstacles,combat:{step,origin,cost,entrances}}=window.ferryTrial;
const grid=new Map(nodes.map(v=>[String(v),v]));
const images={};
const scenes={
 hall:['大厅全景','脚下箭头显示人物朝向。面朝右时，往右上走仍朝右，往左上走会转向左。停步后保持朝向。',[0,0,720],[[360,295],[410,295],[360,345]],[110,645]],
 pair:['正方形战斗格','前后和左右的脚底中心都相隔 50 像素。试走可以查看亚瑟绕开同伴的路线。',[210,145,350],[[360,295],[410,295],[360,345]],[460,395]],
 corner:['柜台转角','柜台右侧留出转身位置。绕过柜角要先向右走，再向北走。员工隔板仍然封闭。',[135,80,345],[[260,295],[360,245],[210,345]],[310,245]],
 kitchen:['厨房 · 单人通行','沿地垫走到门心。门槛只触发一次进门动作，不额外占用一列格子。',[220,35,300],[[360,245],[410,145],[310,295]],[360,145]],
 warehouse:['仓库 · 单人通行','门洞、门牌和地垫共用门前格的中线。沿这一列直走即可进门。',[320,30,300],[[460,245],[510,145],[410,295]],[460,145]],
 entry:['正门 · 双人并排','开口宽 100 像素，亚瑟与猎人各占一格。试走止于门沿，暂未连接室外。',[10,410,300],[[110,545],[160,645],[210,495]],[110,645]],
 stairs:['楼梯 · 双列直行','楼梯宽 100 像素，两列都能沿格心直达梯脚。试走止于第一阶前，二楼未接入。',[405,20,315],[[610,295],[660,195],[510,245]],[610,195]],
 backdoor:['后门 · 已上锁','可以走到门前。当前锁门不提供过门动作。',[404,32,301],[[560,245],[510,145],[460,245]],[560,145]]
};
let zone='hall',view='battle',camera,party,plan,foot,hover,travel,finished=false,lane=0,restFacing=0;
// The sprite rows run clockwise from south in canvas coordinates.
const headings=['南','西','北','东'];
function face(dx,dy){
 if(!dx&&!dy)return;
 // On a diagonal, keep the sprite's current axis and follow the sign of travel.
 const horizontal=restFacing===1||restFacing===3;
 const next=dx&&(!dy||horizontal) ? (dx>0?3:1) : (dy>0?0:2);
 if(next===restFacing)return;
 restFacing=next;
 $('#heading').textContent='面朝'+headings[restFacing];
}
const same=(a,b)=>String(a)===String(b);
const door=()=>entrances.find(e=>e.id===zone);
function route(start,end) {
 const blocked=new Set(party.slice(1).map(String));
 const free=v=>grid.has(String(v))&&!blocked.has(String(v));
 if(!free(end))return null;
 const queue=[{path:[start],points:0}],seen=new Set();
 while(queue.length){
  queue.sort((a,b)=>a.points-b.points);
  const r=queue.shift(),a=r.path.at(-1);
  if(seen.has(String(a)))continue;
  seen.add(String(a));
  if(same(a,end))return r;
  for(const [dx,dy] of [[0,-1],[1,0],[-1,0],[0,1],[1,-1],[-1,-1],[1,1],[-1,1]]){
   const b=[a[0]+dx*step,a[1]+dy*step];
   if(!free(b)||seen.has(String(b)))continue;
   if(dx&&dy&&(!free([b[0],a[1]])||!free([a[0],b[1]])))continue;
   queue.push({path:r.path.concat([b]),points:r.points+(dx&&dy?cost.diagonal:cost.straight)});
  }
 }
 return null;
}
function scenario(key,side=0){
 cancelAnimationFrame(travel);travel=0;finished=false;zone=key;hover=null;
 lane=side;face(0,1);
 $('#side').hidden=!['entry','stairs'].includes(key);
 $('#side').textContent=lane?'换到左侧':'换到右侧';
 const [name,note,cam,people,dest]=scenes[key];
 $('#name').textContent=name;$('#note').textContent=note;camera=cam;party=people.map(p=>p.slice());
 if(lane) [party[0][0],party[1][0]]=[party[1][0],party[0][0]];
 foot=party[0];plan=route(foot,lane?door().cells[1]:dest);
 if(!plan)throw new Error('无法到达 '+key);
 $('#go').textContent='试走 · '+plan.points+' 点';$('#go').disabled=false;
 for(const el of document.querySelectorAll('[data-key]'))el.setAttribute('aria-pressed',String(el.dataset.key===key));
 report();draw();
}
function report(){
 const r=hover||plan;
 $('#read').textContent=finished&&!hover?'已到达 · '+plan.points+' 点':r.path.length-1+' 步　·　'+r.points+' 点移动力';
}
function pathLine(points){
 ctx.beginPath();points.forEach(([x,y],i)=>i?ctx.lineTo(x,y):ctx.moveTo(x,y));
 ctx.strokeStyle='#392613';ctx.lineWidth=3;ctx.stroke();ctx.strokeStyle='#ffe3a0';ctx.lineWidth=1.4;ctx.stroke();
 for(const [x,y] of points){ctx.beginPath();ctx.arc(x,y,2.3,0,Math.PI*2);ctx.fillStyle='#ffdb8c';ctx.fill()}
}
function draw(frame=0){
 const [l,t,size]=camera,scale=canvas.width/size;
 ctx.setTransform(scale,0,0,scale,-l*scale,-t*scale);ctx.imageSmoothingEnabled=false;
 ctx.drawImage(images.hall,0,0,width,height);
 for(const e of entrances.filter(e=>e.state==='threshold')){
  const x=e.cells[0][0],left=x-step;
  if(Math.abs(foot[0]-x)<=27.5&&foot[1]<=floor.y+32.5)
    ctx.drawImage(images.opened,(left-310)*1.6,0,160,144,left,floor.y-90,100,90);
 }
 if(view!=='plain'){
  const [counter,rail]=obstacles;
  ctx.save();ctx.beginPath();ctx.moveTo(rail.x+rail.width,floor.y);ctx.lineTo(stairBounds.x,floor.y);
  ctx.lineTo(stairBounds.x,stairBounds.y+stairBounds.height);ctx.lineTo(floor.x+floor.width,stairBounds.y+stairBounds.height);
  ctx.lineTo(floor.x+floor.width,floor.y+floor.height);ctx.lineTo(floor.x,floor.y+floor.height);
  ctx.lineTo(floor.x,counter.y+counter.height);ctx.lineTo(counter.x+counter.width,counter.y+counter.height);
  ctx.lineTo(counter.x+counter.width,counter.y);ctx.lineTo(rail.x+rail.width,counter.y);ctx.closePath();ctx.clip();
  ctx.beginPath();ctx.lineWidth=.75;ctx.strokeStyle='#35231991';
  if(view==='art'){
   for(let v=0;v<=width;v+=tile){ctx.moveTo(v,0);ctx.lineTo(v,height);ctx.moveTo(0,v);ctx.lineTo(width,v)}
  }else for(const [x,y] of nodes)ctx.rect(x-step/2,y-step/2,step,step);
  ctx.stroke();
  if(view==='battle'){
   function mark([x,y],col){
    ctx.fillStyle=col+'4b';ctx.strokeStyle=col;ctx.lineWidth=1.15;
    ctx.fillRect(x-step/2+1,y-step/2+1,step-2,step-2);ctx.strokeRect(x-step/2+1,y-step/2+1,step-2,step-2);
   }
   for(const e of entrances)if(e.state!=='locked')e.cells.forEach(p=>mark(p,'#a9d8f4'));
   party.forEach((p,i)=>mark(p,i?'#ffd07a':'#82dfcb'));
   if(hover||(!finished&&zone!=='hall'&&zone!=='pair')){
    const r=hover||plan;mark(r.path.at(-1),'#fff5c8');pathLine(r.path);
   }
  }
  ctx.restore();
 }
 const actors=party.map((p,i)=>[i? p:foot,i]).sort((a,b)=>a[0][1]-b[0][1]);
 for(const [[x,y],i] of actors){
   if(view!=='plain'){
    ctx.beginPath();ctx.ellipse(x,y,12,5.4,0,0,Math.PI*2);ctx.fillStyle='#20110ea8';ctx.fill();
    ctx.strokeStyle=i?'#ffda91':'#87ffe2';ctx.lineWidth=1.6;ctx.stroke();
   }
   ctx.drawImage(images.actors,(i?0:frame)*96,(4*i+(i?0:restFacing))*128,96,128,x-30,y-72.5,60,80);
 }
 if(view==='battle'){
   ctx.save();ctx.translate(...foot);ctx.rotate((restFacing+1)*Math.PI/2);
   ctx.beginPath();ctx.moveTo(20,0);ctx.lineTo(11,-5);ctx.lineTo(13,0);ctx.lineTo(11,5);ctx.closePath();
   ctx.lineWidth=1.3;ctx.strokeStyle='#20332e';ctx.fillStyle='#98ffe3';ctx.stroke();ctx.fill();ctx.restore();
 }
}
function walk(r,useEntrance){
 if(travel||!r)return;
 hover=null;plan=r;finished=false;$('#go').disabled=true;$('#go').textContent='行走中';report();
 const path=r.path.slice(),e=door();
 if(!same(foot,path[0]))path.unshift(foot);
 if(useEntrance&&e?.targets.length)path.push(e.targets[lane]);
 const chunks=path.slice(1).map(([x,y],i)=>{
   const start=path[i],dx=x-start[0],dy=y-start[1];
   return {start,dx,dy,len:Math.hypot(dx,dy)};
 }).filter(c=>c.len>0);
 const start=performance.now();
 const reduce=matchMedia('(prefers-reduced-motion: reduce)').matches;
 // Visit every turn even if one frame covers several steps or the entire route.
 let segment=0,completed=0;
 function tick(time){
  const moved=reduce?Infinity:Math.max(0,time-start)*.109;
  while(segment<chunks.length){
   const c=chunks[segment],d=moved-completed;
   face(c.dx,c.dy);
   if(d>=c.len){completed+=c.len;segment++;continue}
   foot=[c.start[0]+c.dx*d/c.len,c.start[1]+c.dy*d/c.len];
   draw(1+Math.floor(moved*8/21.45)%8);travel=requestAnimationFrame(tick);return;
  }
  travel=0;finished=true;party[0]=r.path.at(-1);foot=path.at(-1);
  $('#go').disabled=false;$('#go').textContent='回到起点';report();draw();
 }
 travel=requestAnimationFrame(tick);
}
function cell(ev){
 const b=canvas.getBoundingClientRect(),[l,t,size]=camera;
 const x=l+(ev.clientX-b.left)*size/b.width,y=t+(ev.clientY-b.top)*size/b.height;
 if(x<floor.x||x>floor.x+floor.width||y<floor.y||y>floor.y+floor.height||
    obstacles.some(r=>x>=r.x&&x<r.x+r.width&&y>=r.y&&y<r.y+r.height))return null;
 return grid.get(String([x,y].map((v,i)=>origin[i]+step*Math.round((v-origin[i])/step))));
}
function pick(ev){
 if(travel)return;
 const dest=cell(ev);hover=dest&&!same(dest,party[0])?route(party[0],dest):null;
 canvas.style.cursor=hover?'pointer':'default';report();draw();
}
async function init(){
 await Promise.all(['hall','opened','actors'].map(async name=>{
   const img=new Image();img.src=name==='hall'?'../entrance-view.png':name+'.png';await img.decode();images[name]=img;
 }));
 $('#count').textContent=nodes.length;
 for(const b of document.querySelectorAll('[data-key]'))b.onclick=()=>scenario(b.dataset.key);
 for(const b of document.querySelectorAll('[data-view]'))b.onclick=()=>{
   view=b.dataset.view;
   for(const el of document.querySelectorAll('[data-view]'))el.setAttribute('aria-pressed',String(el===b));
   draw();
 };
 $('#side').onclick=()=>scenario(zone,1-lane);
 $('#go').onclick=()=>finished?scenario(zone,lane):walk(plan,true);
 canvas.onpointermove=pick;canvas.onpointerleave=()=>{if(!travel){hover=null;report();draw()}};
 canvas.onclick=ev=>{pick(ev);if(hover)walk(hover,false)};
 scenario('hall');
}
init().catch(e=>{$('#read').textContent='载入失败，请保留试排目录中的配套文件。';console.error(e)});
