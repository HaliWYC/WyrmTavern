'use strict';

// Floor coordinates are physical metres, starting at the centreline's south threshold.
// Painting projects a metre of depth into 40 pixels; physics always stays in floor metres.
const canvas = document.querySelector('#hall');
const ctx = canvas.getContext('2d');
const distanceLabel = document.querySelector('#distance');
const gridButton = document.querySelector('#grid');
const loading = document.querySelector('#loading');
const HALL_W = 12, HALL_D = 17.94, TILE = 0.5;
const BAR = rect(1.25,15,HALL_W,16.08);
const BAR_WING = rect(BAR.x2-.68,BAR.z2,BAR.x2,16.70);
const X_SCALE = 64, DEPTH_SCALE = 40;
const serving = document.body.dataset.trial === 'service';
const SPEED = 1.4, GUEST_RADIUS = .275, RADIUS = serving ? .38 : .275;
const px = m => Math.round(m * X_SCALE);
const py = z => Math.round((18 - z) * DEPTH_SCALE);
const clamp = (v, low, high) => Math.max(low, Math.min(v, high));
const atlas = new Image(), furnitureSheet = new Image(), walker = new Image(), diners = new Image();
const counter = new Image(), counterReturn = new Image(), counterSamples = new Image(), counterFrame = new Image();
const counterBanners = new Image();
const spawn = serving ? {x:1.86,z:3.2} : {x:6,z:0};
const player = { ...spawn, facing:0, stride:0, moving:false };
const tableCentres = [[3.5,5.5],[9,4.2],[3.5,10.8],[9,10.8]];
const guests = [];
const rise = {progress:0, wantsStand:false, waiting:false, trayContact:0, blockedX:0, blockedZ:0};
const guestButton = document.querySelector('#guest'), guestStatus = document.querySelector('#guest-status');
const held = new Set(), blockers = [], furniture = [];
const camera = {x:0,y:0};
let targets = [], showGrid = false, prevDepth = '', lastTime, floorImage;
const wood = {rim:'#634329',light:'#cc9a59',face:'#9e683b',top:'#bb8950',shade:'#79502f',dark:'#4f3828'};

function fill(x,y,w,h,color) {
  ctx.fillStyle=color; ctx.fillRect(Math.round(x),Math.round(y),Math.round(w),Math.round(h));
}
function poly(points,color) {
  ctx.fillStyle=color;ctx.beginPath();
  points.forEach(([x,y],i)=> i ? ctx.lineTo(x,y) : ctx.moveTo(x,y));
  ctx.closePath();ctx.fill();
}
function sprite(sx,sy,sw,sh,x,y,w=sw,h=sh) {
  ctx.drawImage(atlas,sx,sy,sw,sh,Math.round(x),Math.round(y),Math.round(w),Math.round(h));
}
function rect(x1,z1,x2,z2) { return {x1,z1,x2,z2}; }
function addFurniture(bounds,paint) {
  blockers.push(bounds); furniture.push({depth:bounds.z1,paint});
}
function touchGuest(x,z,guest) {
  return (x-guest.x)**2+(z-guest.z)**2 < (RADIUS+GUEST_RADIUS)**2-1e-9;
}
function circleFree(x,z) {
  if (x < RADIUS || x > HALL_W - RADIUS || z > HALL_D-RADIUS || z < 0) return false;
  if (z < RADIUS && (x < 5+RADIUS || x > 7-RADIUS)) return false;
  return !guests.some(guest=>touchGuest(x,z,guest)) && !blockers.some(b => {
    const dx=x-clamp(x,b.x1,b.x2), dz=z-clamp(z,b.z1,b.z2);
    return dx*dx+dz*dz < RADIUS*RADIUS-1e-8;
  });
}
// All fittings use the same top-left source rectangles as the Unity sprite sheet.
function fitting(sx,sw,sh,bounds) {
  const x=px((bounds.x1+bounds.x2)/2)-Math.floor(sw/2);
  ctx.drawImage(furnitureSheet,sx,0,sw,sh,x,py(bounds.z1)-sh,sw,sh);
}
function cup(x,y) {
  fill(x-3,y-1,6,6,'#654930');fill(x-2,y,4,4,'#ad8150');
  fill(x-3,y-2,6,2,'#ecd49c');fill(x-2,y-2,4,1,'#705136');
  fill(x+3,y,2,3,'#ccb185');
}
function plate(x,y) {
  fill(x-6,y-3,11,7,'#745b41');fill(x-7,y-2,13,4,'#c7b089');fill(x-5,y-3,9,6,'#dbca9d');
  fill(x-3,y-2,6,4,'#bd8045');fill(x-2,y-2,3,1,'#e8b972');
}
function drawCounterGrid(left,top) {
  // Each patch of cloth spans 1.62 × .72 m. Both axes use the hall's floor projection.
  ctx.save();
  ctx.lineWidth=1;
  ctx.strokeStyle='#ffedb375';
  ctx.beginPath();
  for(const offset of [211,334]){
    const x=left+offset+.5,y=top+8.5;
    const w=.18*X_SCALE,h=.18*DEPTH_SCALE;
    for(let col=0;col<=9;col++){ctx.moveTo(x+col*w,y);ctx.lineTo(x+col*w,y+4*h);}
    for(let row=0;row<=4;row++){ctx.moveTo(x,y+row*h);ctx.lineTo(x+9*w,y+row*h);}
  }
  ctx.stroke();
  ctx.restore();
}
function table(cx,cz,index) {
  const top=rect(cx-.425,cz-1.2,cx+.425,cz+1.2);
  addFurniture(top,()=>{
    fitting(0,55,136,top);
    const x=px(cx),y=py(cz)-37;
    plate(x-6,y-16);cup(x+10,y-9);
    if(index%2===0){plate(x+5,y+15);cup(x-11,y+10);}
    else {cup(x-6,y+17);}
  });
  for(const sign of [-1,1]){
    const centre=cx+sign*.78;
    const bench=rect(centre-.17,cz-1.14,centre+.17,cz+1.14);
    const signIndex=sign===-1?0:1;
    addFurniture(bench,()=>{
      fitting(58,21,116,bench);
      const guest=guests[index*2+signIndex];
      if(guest && (guest.index!==0 || rise.progress<.7)) drawGuest(guest);
    });
  }
}
function furnish(){
  tableCentres.forEach(([x,z],i)=>{
    table(x,z,i);
    if(serving) for(const side of [-1,1])guests.push({x:x+side*.78,z,index:guests.length});
  });
  const keg=rect(5.70,17.57,6.30,17.95);
  addFurniture(keg,()=>sprite(48,100,32,48,px(6)-20,py(keg.z1)-40,40,40));
  addFurniture(BAR_WING,()=>{
    ctx.drawImage(counterReturn,px(BAR_WING.x1),py(BAR_WING.z1)-counterReturn.naturalHeight);
  });
  addFurniture(BAR,()=>{
    const x=px(BAR.x1),floorY=py(BAR.z1),y=floorY-counter.naturalHeight;
    ctx.drawImage(counter,x,y);
    if(showGrid)drawCounterGrid(x,y);
    if(serving)ctx.drawImage(counterSamples,x,y);
    const frameTop=floorY-counterFrame.naturalHeight;
    ctx.drawImage(counterFrame,x,frameTop);
    ctx.drawImage(counterBanners,x,frameTop);
  });
  const stair=rect(0,4.4,1.2,7.56);
  addFurniture(stair,()=>fitting(281,77,193,stair));
}
function paintFloor(){
  floorImage=document.createElement('canvas');
  floorImage.width=px(HALL_W);floorImage.height=720;
  const c=floorImage.getContext('2d');c.imageSmoothingEnabled=false;
  for(let row=0;row<36;row++)for(let col=0;col<24;col++){
    const hash=((col+1)*73856093)^((row+815)*19349663);
    const pick=((hash>>>3)^(hash>>>14))&7;
    c.drawImage(atlas,32*pick,0,32,20,col*32,row*20,32,20);
  }
}
function doorway(x) {
  const foot=py(HALL_D);
  sprite(0,100,48,60,px(x)-32,foot-94,64,94);
}
function backWall(){
  const foot=py(HALL_D);
  for(let col=0;col<12;col++){
    const bay=[0,1,2,0,3,1,0,2,3,0,1,2][col];
    sprite(bay*64,20,64,80,col*64,foot-102,64,102);
  }
  for(let x=0;x<=12;x+=2) sprite(80,100,16,60,px(x)-4,foot-102,9,102);
  doorway(3.075);doorway(7.075);
  fill(px(2.54)-3,foot-40,2,16,'#775034');
  fill(px(2.54)-5,foot-26,6,6,'#cd8d4a');
}
function sides(){
  const back=py(HALL_D),front=py(0),right=px(HALL_W);
  for(const x of [-11,right]){
    fill(x,back-75,11,front-back+75,'#634a37');
    fill(x+1,back-75,7,front-back+68,'#b99a72');
    fill(x+2,back-75,3,front-back+69,'#ccb393');
    for(let z=0;z<18;z+=2.8){
      const y=py(z)-30;
      fill(x,y,11,6,wood.rim);fill(x+2,y,5,3,wood.top);
    }
  }
  for(const x of [0,px(7)]){
    const width=px(5);
    fill(x,front-12,width,16,wood.dark);
    fill(x,front-12,width,3,wood.light);fill(x,front-9,width,6,wood.face);
  }
  fill(px(5),front-2,px(2),3,'#b29a78');
}
function sunlight(){
  for(const z of [2,7.5,13]){
    const y=py(z);
    for(let col=0;col<3;col++)for(let row=0;row<2;row++){
      const x=px(12)-97+col*12+row*5,top=y+row*11;
      poly([[x,top],[x+9,top],[x+14,top+8],[x+5,top+8]],'#faca7a35');
    }
  }
}
function grid(){
  ctx.beginPath();
  for(let x=0;x<=24;x++){ctx.moveTo(x*32+.5,py(0));ctx.lineTo(x*32+.5,py(HALL_D));}
  for(let z=0;z<36;z++){ctx.moveTo(0,py(z*TILE)+.5);ctx.lineTo(px(12),py(z*TILE)+.5);}
  ctx.strokeStyle='#fff0be61';ctx.lineWidth=1;ctx.stroke();
}
function avatar(){
  const x=px(player.x),y=py(player.z);
  fill(x-13,y-2,26,5,'#40352b48');fill(x-9,y+3,19,2,'#40352b32');
  const phase=player.moving?[0,1,0,2][Math.floor(player.stride*3.0)%4]:0;
  const scale=2;
  const w=serving?40:32;
  ctx.drawImage(walker,phase*w,player.facing*48,w,48,Math.round(x-w/2*scale),Math.round(y-45*scale),w*scale,48*scale);
}
function drawGuest(guest){
  const phase=guest.index!==0 || rise.progress<.12 ? 0 : (rise.progress<.55 ? 1 : 2);
  ctx.drawImage(diners,40*phase,guest.index*48,40,48,px(guest.x)-40,py(guest.z)-90,80,96);
}
function stepGuest(dt){
  const end=rise.wantsStand?1:0;
  rise.trayContact=Math.max(0,rise.trayContact-dt);
  if(rise.waiting&&player.x===rise.blockedX&&player.z===rise.blockedZ)return;
  rise.waiting=false;
  if(rise.progress===end)return;
  const step=dt/1.05;
  const progress=rise.wantsStand?Math.min(1,rise.progress+step):Math.max(0,rise.progress-step);
  const t=clamp((progress-.18)/.82,0,1);
  const special=guests[0],newX=2.72-.59*t*t*(3-2*t);
  const nearestX=clamp(player.x,Math.min(special.x,newX),Math.max(special.x,newX));
  if(touchGuest(player.x,player.z,{x:nearestX,z:special.z})){
    rise.blockedX=player.x;rise.blockedZ=player.z;rise.waiting=true;return;
  }
  special.x=newX;rise.progress=progress;
}
function updateGuestLabel(){
  let text;
  if(rise.waiting)text='客人停下，等你先过';
  else if(rise.trayContact>0)text='托盘碰到客人的占位';
  else if(rise.progress===0&&!rise.wantsStand)text='左前桌靠楼梯的客人坐着';
  else if(rise.progress===1&&rise.wantsStand)text='左前桌的客人站在过道里';
  else text=rise.wantsStand?'左前桌的客人正在起身':'左前桌的客人正在坐回去';
  if(guestStatus.textContent!==text) guestStatus.textContent=text;
  const waiting=String(rise.waiting || rise.trayContact>0);
  if(guestStatus.dataset.waiting!==waiting)guestStatus.dataset.waiting=waiting;
  const action=rise.wantsStand?'让客人坐下':'让客人起身';
  if(guestButton.textContent!==action)guestButton.textContent=action;
}
function footprint(x,z,r,color){
  ctx.beginPath();ctx.ellipse(px(x),py(z),r*X_SCALE,r*DEPTH_SCALE,0,0,2*Math.PI);
  ctx.lineWidth=1.5;ctx.strokeStyle=color;ctx.stroke();
}
function snappedCamera(){
  camera.x=Math.round(clamp(px(player.x)-canvas.width/2,-16,px(12)+16-canvas.width));
  camera.y=Math.round(clamp(py(player.z)-canvas.height*.64,-106,py(0)+30-canvas.height));
}
function draw(){
  snappedCamera();
  ctx.imageSmoothingEnabled=false;ctx.fillStyle='#35382e';ctx.fillRect(0,0,canvas.width,canvas.height);
  ctx.save();ctx.translate(-camera.x,-camera.y);
  ctx.drawImage(floorImage,0,0);
  fill(px(5),py(0)+1,px(2),34,'#756d58');
  for(let r=0;r<2;r++)for(let j=0;j<4;j++)sprite(32*((r+j)%8),0,32,20,px(5)+j*32,py(0)+r*20);
  sunlight();if(showGrid)grid();
  if(targets.length){
    const last=targets[targets.length-1],x=px(last.x),y=py(last.z);
    ctx.beginPath();ctx.ellipse(x,y,8,4,0,0,2*Math.PI);ctx.strokeStyle='#ffe4a0';ctx.lineWidth=1.5;ctx.stroke();
  }
  backWall();sides();
  const layers=[...furniture,{depth:player.z,paint:avatar}];
  if(serving&&rise.progress>=.7)layers.push({depth:guests[0].z,paint:()=>drawGuest(guests[0])});
  layers.sort((a,b)=>b.depth-a.depth).forEach(o=>o.paint());
  if(serving&&showGrid){
    for(const guest of guests)footprint(guest.x,guest.z,GUEST_RADIUS,'#f4b973');
    footprint(player.x,player.z,RADIUS,'#8de0cf');
  }
  ctx.restore();
  const atBar=player.x>=BAR.x1&&player.x<=BAR.x2&&player.z>=BAR.z1-RADIUS-.12&&player.z<BAR.z1;
  let place=player.z<2?'入口':player.z<13?'客席':'吧台区';
  if(atBar)place='已到柜前';
  else if(player.z>=BAR.z2)place='柜后';
  else if(player.x<BAR.x1&&player.z>=BAR.z1)place='员工通道';
  const label=place+' · 进深 '+player.z.toFixed(1)+' 米';
  if(label!==prevDepth){distanceLabel.textContent=label;prevDepth=label;}
  if(serving)updateGuestLabel();
}

// The swept foot circle meets a rectangular obstacle at an edge strip or a rounded corner.
function hitsBox(ax,az,dx,dz,x1,z1,x2,z2) {
  let enter=0,exit=1;
  if(Math.abs(dx)<1e-9){if(ax<x1||ax>x2)return false;}
  else {
    const a=(x1-ax)/dx,b=(x2-ax)/dx;
    enter=Math.max(enter,Math.min(a,b));exit=Math.min(exit,Math.max(a,b));
  }
  if(Math.abs(dz)<1e-9){if(az<z1||az>z2)return false;}
  else {
    const a=(z1-az)/dz,b=(z2-az)/dz;
    enter=Math.max(enter,Math.min(a,b));exit=Math.min(exit,Math.max(a,b));
  }
  return enter<=exit;
}
function clearSegment(a,b) {
  if(!circleFree(a.x,a.z)||!circleFree(b.x,b.z))return false;
  const dx=b.x-a.x,dz=b.z-a.z,len2=dx*dx+dz*dz;
  if(len2<1e-12)return true;
  if(Math.min(a.z,b.z)<RADIUS && Math.max(a.z,b.z)>=RADIUS){
    const jambX=a.x+dx*(RADIUS-a.z)/dz;
    if(jambX<5+RADIUS||jambX>7-RADIUS)return false;
  }
  const r=RADIUS-1e-7;
  for(const guest of guests){
    const t=clamp(((guest.x-a.x)*dx+(guest.z-a.z)*dz)/len2,0,1);
    if(touchGuest(a.x+t*dx,a.z+t*dz,guest))return false;
  }
  return !blockers.some(({x1,z1,x2,z2})=>{
    if(Math.max(a.x,b.x)<x1-r||Math.min(a.x,b.x)>x2+r||
       Math.max(a.z,b.z)<z1-r||Math.min(a.z,b.z)>z2+r)return false;
    if(hitsBox(a.x,a.z,dx,dz,x1-r,z1,x2+r,z2)||hitsBox(a.x,a.z,dx,dz,x1,z1-r,x2,z2+r))return true;
    for(const x of [x1,x2])for(const z of [z1,z2]){
      const t=clamp(((x-a.x)*dx+(z-a.z)*dz)/len2,0,1);
      const u=a.x+t*dx-x,v=a.z+t*dz-z;
      if(u*u+v*v<r*r)return true;
    }
    return false;
  });
}
// A quarter-metre navigation lattice lets the actor use the narrow clearance
// behind a bench; it does not alter the half-metre tiles or furniture dimensions.
function findRoute(goal) {
  if(!circleFree(goal.x,goal.z))return [];
  if(clearSegment(player,goal))return [goal];
  const step=.25,cols=49,rows=73;
  const nodes=[];
  for(let row=0;row<rows;row++)for(let col=0;col<cols;col++){
    const x=col*step,z=row*step;
    nodes.push({x,z,row,col,free:circleFree(x,z),parent:null,cost:Infinity,score:Infinity,closed:false});
  }
  const distance=(a,b)=>Math.hypot(a.x-b.x,a.z-b.z);
  const nearest=(pos)=>nodes.filter(n=>n.free&&distance(n,pos)<=.55&&clearSegment(pos,n)).sort((a,b)=>distance(a,pos)-distance(b,pos))[0];
  const start=nearest(player),end=nearest(goal);
  if(!start||!end)return [];
  start.cost=0;start.score=distance(start,end);
  const open=new Set([start]);
  while(open.size){
    let now;
    for(const n of open)if(!now||n.score<now.score)now=n;
    if(now===end){
      const raw=[goal];
      for(let n=now;n;n=n.parent)raw.unshift({x:n.x,z:n.z});
      const path=[];let from=player,i=0;
      while(i<raw.length){
        let last=i;while(last+1<raw.length&&clearSegment(from,raw[last+1]))last++;
        path.push(raw[last]);from=raw[last];i=last+1;
      }
      return path;
    }
    open.delete(now);now.closed=true;
    for(let dr=-1;dr<=1;dr++)for(let dc=-1;dc<=1;dc++){
      if(!dr&&!dc)continue;
      const nr=now.row+dr,nc=now.col+dc;
      if(nr<0||nr>=rows||nc<0||nc>=cols)continue;
      const next=nodes[nr*cols+nc];
      if(next.closed||!next.free)continue;
      const cost=now.cost+step*Math.hypot(dr,dc);
      if(cost>=next.cost||!clearSegment(now,next))continue;
      next.cost=cost;next.parent=now;next.score=cost+distance(next,end);open.add(next);
    }
  }
  return [];
}
function counterGoal(x){
  return {x:clamp(x,BAR.x1+.05,HALL_W-RADIUS-.012),z:BAR.z1-RADIUS-.012};
}
function screenGoal(x,y){
  const worldX=x+camera.x,worldY=y+camera.y;
  const overMain=worldX>=px(BAR.x1)&&worldX<=px(BAR.x2)&&worldY>=py(BAR.z1)-counter.naturalHeight&&worldY<=py(BAR.z1);
  const overWing=worldX>=px(BAR_WING.x1)&&worldX<=px(BAR_WING.x2)&&worldY>=py(BAR_WING.z1)-counterReturn.naturalHeight&&worldY<=py(BAR_WING.z1);
  if(overMain||overWing)return counterGoal(worldX/X_SCALE);
  return {x:clamp(worldX/X_SCALE,RADIUS,HALL_W-RADIUS),z:clamp(18-worldY/DEPTH_SCALE,0,HALL_D-RADIUS)};
}
function tick(dt) {
  if(serving)stepGuest(dt);
  let dx=Number(held.has('KeyD')||held.has('ArrowRight'))-Number(held.has('KeyA')||held.has('ArrowLeft'));
  let dz=Number(held.has('KeyW')||held.has('ArrowUp'))-Number(held.has('KeyS')||held.has('ArrowDown'));
  const driven=dx!==0||dz!==0;
  let delta=SPEED*dt;
  if(driven) targets=[];
  else if(targets.length){
    dx=targets[0].x-player.x;dz=targets[0].z-player.z;
    const d=Math.hypot(dx,dz);
    if(d<=delta){delta=d;targets.shift();}
  }
  player.moving=false;
  const magnitude=Math.hypot(dx,dz);
  if(magnitude<.000001||delta<=0)return;
  const nx=player.x+dx*delta/magnitude,nz=player.z+dz*delta/magnitude;
  let oldX=player.x,oldZ=player.z;
  if(circleFree(nx,nz)){player.x=nx;player.z=nz;}
  else if(driven){
    if(serving&&touchGuest(nx,nz,guests[0]))rise.trayContact=.30;
    if(circleFree(nx,player.z))player.x=nx;
    if(circleFree(player.x,nz))player.z=nz;
  }else {targets=[];}
  const moved=Math.hypot(oldX-player.x,oldZ-player.z);
  if(moved>.00001){player.stride+=moved;player.moving=true;}
  player.facing=Math.abs(dx)>Math.abs(dz)?(dx>0?1:3):(dz>0?0:2);
}
const movementKeys=new Set(['KeyW','KeyA','KeyS','KeyD','ArrowUp','ArrowLeft','ArrowDown','ArrowRight']);
window.addEventListener('keydown',e=>{
  if(serving&&e.code==='KeyR'&&!e.metaKey&&!e.ctrlKey&&!e.altKey){
    e.preventDefault();if(!e.repeat)resetWalk();return;
  }
  if(serving&&e.code==='KeyE'&&!e.metaKey&&!e.ctrlKey&&!e.altKey){
    e.preventDefault();if(!e.repeat)toggleGuest();return;
  }
  if(!movementKeys.has(e.code)||e.metaKey||e.ctrlKey||e.altKey)return;
  e.preventDefault();held.add(e.code);
});
window.addEventListener('keyup',e=>held.delete(e.code));
window.addEventListener('blur',()=>{held.clear();targets=[];});
document.addEventListener('visibilitychange',()=>{if(document.hidden){held.clear();targets=[];lastTime=undefined;}});
canvas.addEventListener('pointerdown',e=>{
  if(e.button!==0||!floorImage)return;
  const bounds=canvas.getBoundingClientRect();
  const x=(e.clientX-bounds.left)*canvas.width/bounds.width,y=(e.clientY-bounds.top)*canvas.height/bounds.height;
  targets=findRoute(screenGoal(x,y));canvas.focus({preventScroll:true});
});
gridButton.addEventListener('click',()=>{
  showGrid=!showGrid;gridButton.setAttribute('aria-pressed',String(showGrid));
  gridButton.textContent=serving?(showGrid?'隐藏占位':'查看占位'):(showGrid?'隐藏格线':'显示格线');
  canvas.focus({preventScroll:true});
});
function toggleGuest(){
  if(!guests.length)return;
  rise.wantsStand=!rise.wantsStand;rise.waiting=false;rise.trayContact=0;updateGuestLabel();
}
if(serving){
  function walkTo(goal){
    if(!floorImage)return;
    targets=findRoute(goal);
    canvas.focus({preventScroll:true});
  }
  document.querySelector('#go-counter').addEventListener('click',()=>walkTo(counterGoal((BAR.x1+BAR.x2)/2)));
  document.querySelector('#go-behind').addEventListener('click',()=>walkTo({x:6.78,z:16.50}));
  guestButton.addEventListener('click',()=>{toggleGuest();canvas.focus({preventScroll:true});});
  document.querySelectorAll('[data-direction]').forEach(button=>{
    const key=button.dataset.direction;
    button.addEventListener('pointerdown',e=>{
      e.preventDefault();button.setPointerCapture(e.pointerId);held.add(key);
    });
    for(const event of ['pointerup','pointercancel','lostpointercapture'])
      button.addEventListener(event,()=>held.delete(key));
  });
}
function resetWalk(){
  Object.assign(player,spawn,{moving:false,facing:0,stride:0});targets=[];held.clear();
  if(serving&&guests.length){
    Object.assign(rise,{progress:0,wantsStand:false,waiting:false,trayContact:0});
    guests[0].x=2.72;updateGuestLabel();
  }
  canvas.focus({preventScroll:true});
}
document.querySelector('#reset').addEventListener('click',resetWalk);
function resize(){
  const box=canvas.getBoundingClientRect();
  canvas.height=351;canvas.width=clamp(Math.round(351*box.width/box.height),330,740);
  if(floorImage)draw();
}
function frame(t){
  // Clamp time on wake. Short substeps keep collision independent of screen refresh.
  let elapsed=Math.min(.09,Math.max(0,(t-(lastTime??t))/1000));lastTime=t;
  while(elapsed>1e-8){const dt=Math.min(elapsed,1/60);tick(dt);elapsed-=dt;}
  draw();requestAnimationFrame(frame);
}
function loadImage(img,file){
  return new Promise((resolve,reject)=>{img.onload=resolve;img.onerror=reject;img.src=file;});
}
const images=[loadImage(atlas,'../../../Assets/Art/FerryTavern/Studies/FerryHall/atlas.png'),loadImage(furnitureSheet,'../../../Assets/Art/FerryTavern/Studies/FerryHall/furnishings.png'),
  loadImage(counter,'../../../Assets/Art/FerryTavern/Studies/FerryHall/trade-counter.png'),
  loadImage(counterReturn,'../../../Assets/Art/FerryTavern/Studies/FerryHall/trade-counter-return.png'),
  loadImage(counterFrame,'../../../Assets/Art/FerryTavern/Studies/FerryHall/counter-hanging-rail.png'),
  loadImage(counterBanners,'../../../Assets/Art/FerryTavern/Studies/FerryHall/counter-banner-swags.png'),
  loadImage(walker,serving?'../../../Assets/Art/FerryTavern/Studies/FerryHall/serving-owner.png':'../../../Assets/Art/FerryTavern/Characters/innkeeper-walk.png')];
if(serving)images.push(loadImage(diners,'../../../Assets/Art/FerryTavern/Studies/FerryHall/occupied-guests.png'),
  loadImage(counterSamples,'../../../Assets/Art/FerryTavern/Studies/FerryHall/trade-counter-samples.png'));
Promise.all(images)
  .then(()=>{furnish();paintFloor();resize();new ResizeObserver(resize).observe(canvas);loading.hidden=true;if(serving)guestButton.disabled=false;requestAnimationFrame(frame);})
  .catch(()=>{loading.textContent='未能加载图集。请从项目中的 tilemap-study 文件夹打开这份试走样张。';});
