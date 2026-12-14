'use strict';
const $=selector=>document.querySelector(selector);
const canvas=$('canvas'),ctx=canvas.getContext('2d'),stage=$('main');
const art=Object.create(null);
const floor=document.createElement('canvas');
floor.width=canvas.width;floor.height=canvas.height;
const map=window.isoHall;
const query=new URLSearchParams(location.search);
const threeD=query.get('arthur')==='3d';
// One board edge projects to (±50,25). Undo the 2:1 foreshortening before
// matching travel distance to the rendered footfall spacing, independent of zoom.
const groundEdge=map.tileStep*map.ppu*Math.SQRT2;
const studyEdgePx=groundEdge/(84/112);
const reduced=matchMedia('(prefers-reduced-motion: reduce)');
const eyes=idleEyes(draw);
const idle=threeD?[eyes,idleEyes(draw),idleEyes(draw)]:[eyes];
const names=['亚瑟','猎人','守卫'];
const looks=names.map((_,person)=>arthurStudy.original(person));
let controlled=0,refreshWardrobe;
const key=(x,y)=>x+','+y;
const project=(u,v)=>[590+(u-v)*50,144+(u+v)*25];
const centre=({x,y})=>project(x+.5,y+.5);
const place={bar:[[4,3],[3,3],[5,2]],kitchen:[[6,0]],store:[[8,0]],stairs:[[11,1],[12,1]],gate:[[1,10],[2,10]]};
const directions=['左下','左上','右上','右下','正下','正左','正上','正右'];
const steps=[[0,1],[-1,0],[0,-1],[1,0],[1,1],[-1,1],[-1,-1],[1,-1]];
const hotkeys={KeyW:2,KeyA:1,KeyS:0,KeyD:3,ArrowUp:2,ArrowLeft:1,ArrowDown:0,ArrowRight:3};
const held=new Set();
let tables=true,grid=false,actors,props,blocked,hover,trip,frame=0,request=0,report='';
let diagonal=true,outfit=false,hair=false,pendingKeys=0;
let running=false;
let zoom=1,scale=1,offsetX=0,offsetY=0,drag;

async function load(){
  const assets=new Set(['foundation','carpets','trim','light','walls0','walls1','walls2','walls3','shadow',
    'grid','target','selected']);
  if(threeD){
    $('.title small').textContent='一楼 · 按住 Shift 奔跑';
    $('#hint').textContent='点地面或 WASD 移动　·　按住 Shift 奔跑　·　滚轮缩放　·　拖动查看';
    canvas.setAttribute('aria-label',$('#hint').textContent);
    $('.tools a').href='trio.html';
    $('.tools a').textContent='三人对照 ↗';
    document.body.classList.add('party');
    $('#cycle').hidden=false;
    await arthurStudy.load(art,true);
  }else for(const name of ['arthur-body','arthur-outfit','arthur-hair','cast'])assets.add(name);
  for(const tile of map.stones)assets.add('stone'+tile);
  for(const p of map.props){assets.add(p.name);assets.add('shadow-'+p.name)}
  await Promise.all([...assets].map(async name=>{
    const image=new Image();
    image.src='../../../../Assets/Art/FerryTavern/Isometric/'+name+'.png';
    try{await image.decode()}catch{throw Error('缺少素材 '+name+'.png')}
    art[name]=image;
  }));
  const g=floor.getContext('2d');
  g.drawImage(art.foundation,0,0);
  for(let j=0;j<map.stoneRows;j++)for(let i=0;i<map.stoneCols;i++){
    const index=map.stones[j*map.stoneCols+i];
    g.drawImage(art['stone'+index],590+(i-j)*20-20,144+(i+j)*10);
  }
  g.drawImage(art.carpets,0,0);g.drawImage(art.light,0,0);
  $('#loading').hidden=true;
  if(threeD){
    refreshWardrobe=arthurStudy.bindWardrobe(()=>looks[controlled],
      ()=>{looks[controlled]=arthurStudy.original(controlled)},draw);
  }
  reset();bind();
  // The frame viewer can send a trial look. Never persist it to game data.
  if(threeD&&/^[012]$/.test(query.get('person'))){
    controlled=Number(query.get('person'));
    for(const [id,slot] of Object.entries(arthurStudy.slots)){
      const value=Number(query.get(id));
      if(query.has(id)&&Number.isInteger(value)&&slot.labels[value])looks[controlled][id]=value;
    }
    if(/^[0-7]$/.test(query.get('dir'))){
      actors[controlled].dir=Number(query.get('dir'));
      idle[controlled].stand(actors[controlled].dir);
    }
    // Keep all three actors visible on the rug even on a portrait screen.
    // A direct room visit and the Reset button retain the full hall view.
    zoom=Math.max(1,Math.min(4,2/scale,stage.clientWidth/(400*scale),stage.clientHeight/(320*scale)));
    refreshWardrobe();obstacles();resize();draw();
  }
}

// Coordinates follow the room. The 2:1 projection never changes distances or collision.
function obstacles(){
  props=map.props.filter(p=>tables||!p.optional);
  blocked=new Set(actors.filter((_,i)=>i!==controlled).map(a=>key(a.x,a.y)));
  for(const p of props)if(p.optional){
    for(const i of [-1,0])for(const j of [-1,0])blocked.add(key(p.u+i,p.v+j));
  }
}
function clear(x,y){return map.walk[y]?.[x]==='.'&&!blocked.has(key(x,y))}
function allowed(x,y,dx,dy){
  return clear(x+dx,y+dy)&&(!dx||!dy||diagonal&&clear(x+dx,y)&&clear(x,y+dy));
}
function neighbour(x,y,dx,dy,points){
  return {x:x+dx,y:y+dy,points:points+(dx&&dy?map.diagonal:map.straight)};
}
function route(tx,ty){
  if(!clear(tx,ty))return null;
  const {x,y}=actors[controlled];
  const queue=[{x,y,points:0}],seen=new Set();
  while(queue.length){
    queue.sort((a,b)=>a.points-b.points);
    const here=queue.shift(),id=key(here.x,here.y);
    if(seen.has(id))continue;
    if(here.x===tx&&here.y===ty){
      const path=[];
      for(let n=here;n;n=n.prev)path.push(n);
      return {path:path.reverse(),points:here.points};
    }
    seen.add(id);
    for(const [dx,dy] of steps)if(allowed(here.x,here.y,dx,dy)&&!seen.has(key(here.x+dx,here.y+dy))){
      queue.push({...neighbour(here.x,here.y,dx,dy,here.points),prev:here});
    }
  }
  return null;
}
function diamond(x,y,name){
  const [cx,cy]=centre({x,y});
  ctx.drawImage(art[name],cx-50,cy-25);
}
function guide(){
  if(grid)for(let y=0;y<map.rows;y++)for(let x=0;x<map.cols;x++){
    if(clear(x,y))diamond(x,y,'grid');
  }
  if(grid&&!trip)diamond(actors[controlled].x,actors[controlled].y,'selected');
  const path=trip?.path||hover?.path;
  if(!path||path.length<2)return;
  const end=path.at(-1);
  diamond(end.x,end.y,'target');
  const pts=[actors[controlled],...path.slice(trip?.next||1)].map(centre);
  ctx.beginPath();ctx.moveTo(...pts[0]);
  for(const p of pts.slice(1))ctx.lineTo(...p);
  for(const [color,width] of [['#452520',4],['#ffe1a2',2]]){
    ctx.strokeStyle=color;ctx.lineWidth=width;ctx.stroke();
  }
  ctx.fillStyle='#fff3cf';
  for(const [x,y] of pts.slice(1))ctx.fillRect(x-2,y-2,5,5);
}
function draw(){
  const player=actors[controlled];
  $('#tables').disabled=Boolean(trip);
  $('#axes').disabled=Boolean(trip);
  ctx.imageSmoothingEnabled=false;
  ctx.clearRect(0,0,canvas.width,canvas.height);
  ctx.drawImage(floor,0,0);
  let wall=0;
  for(const actor of actors){
    if(actor.y>=.45)continue;
    if(Math.abs(actor.x-6)<.5)wall|=1;
    if(Math.abs(actor.x-8)<.5)wall|=2;
  }
  ctx.drawImage(art['walls'+wall],0,0);
  guide();
  const layers=[];
  for(const {name,u,v} of props){
    const [x,y]=project(u,v).map(Math.round);
    ctx.drawImage(art['shadow-'+name],x-200,y-245);
    layers.push({depth:u+v,draw:()=>ctx.drawImage(art[name],x-200,y-245)});
  }
  actors.forEach((a,i)=>{
    const [x,y]=centre(a).map(Math.round);
    ctx.drawImage(art.shadow,x-32,y-78);
    if(i===controlled){
      ctx.beginPath();ctx.ellipse(x,y,18,8.5,0,0,Math.PI*2);
      ctx.strokeStyle='#523424';ctx.lineWidth=4;ctx.stroke();
      ctx.strokeStyle='#9ee7c7';ctx.lineWidth=2;ctx.stroke();
    }
    layers.push({depth:a.x+a.y+1,draw:()=>{
      const pose=[144*a.dir,112,144,x-42,y-99,84,108];
      if(threeD){
        const step=i===controlled?frame:0;
        const sprint=running&&step>0;
        const column=arthurStudy.column(step,idle[i].column,sprint);
        for(const layer of arthurStudy.layers(art,looks[i],sprint)){
          ctx.drawImage(layer,112*column,...pose);
        }
      }else if(i){
        ctx.drawImage(art.cast,0,(i*4+a.dir)*88,64,88,x-32,y-78,64,88);
      }else{
        const column=frame||eyes.column,layer=wardrobeColumn(column);
        ctx.drawImage(art['arthur-body'],112*column,...pose);
        if(outfit)ctx.drawImage(art['arthur-outfit'],112*layer,...pose);
        if(hair)ctx.drawImage(art['arthur-hair'],112*layer,...pose);
      }
    }});
  });
  layers.sort((a,b)=>a.depth-b.depth).forEach(layer=>layer.draw());
  ctx.drawImage(art.trim,0,0);
  const status=trip?(running?'奔跑中':'行走中')+' · '+trip.points+' 点':hover?.points?'路线 · '+hover.points+' 点':report;
  if($('#status').textContent!==status)$('#status').textContent=status;
  $('#cycle').disabled=Boolean(trip);
  const title=names[controlled]+(trip?' · 走向':' · 面朝')+directions[player.dir];
  if($('#facing').textContent!==title)$('#facing').textContent=title;
}
function reset(){
  cancelAnimationFrame(request);clearKeys();
  actors=map.actors.map(a=>({...a}));trip=hover=null;frame=0;report='';
  controlled=0;refreshWardrobe?.();
  if(threeD)actors[2].dir=3;
  idle.forEach((clock,i)=>clock.stand(actors[i].dir,i*1200));
  obstacles();zoom=1;offsetX=offsetY=0;resize();draw();
}
function travel(plan,start=performance.now()){
  if(trip)return;
  hover=null;
  if(!plan||plan.path.length<2){
    report=plan?'已在此处':'无法通行';draw();return;
  }
  idle[controlled].stop();
  trip={...plan,next:1,phase:0,last:start,fraction:0};
  request=requestAnimationFrame(tick);
}
function setRunning(value){
  if(running===value)return;
  // Integrate up to the input event at the old speed. Future animation
  // frames consume only the remaining distance of the current edge.
  if(trip){
    cancelAnimationFrame(request);
    tick(performance.now());
  }
  running=value;
  if(trip){
    trip.phase=arthurStudy.switchPhase(trip.phase,running);
    frame=reduced.matches?0:arthurStudy.frameAt(trip.phase);
    draw();
  }
}
function tick(now){
  const player=actors[controlled];
  const gait=arthurStudy.gait(running);
  let remaining=Math.max(0,now-trip.last);
  trip.last+=remaining;
  while(trip.next<trip.path.length){
    const a=trip.path[trip.next-1],b=trip.path[trip.next];
    const dx=b.x-a.x,dy=b.y-a.y;
    const length=Math.hypot(dx,dy);
    const cycles=threeD ? length*studyEdgePx/gait.stridePx : dx&&dy?map.diagonalCycles:map.straightCycles;
    const duration=reduced.matches?75:threeD?cycles*gait.cycleMs:1000*map.stepSeconds*length;
    const timeLeft=(1-trip.fraction)*duration;
    const advance=Math.min(1-trip.fraction,remaining/duration);
    trip.phase=(trip.phase+advance*cycles)%1;
    // The last traversed edge selects the atlas row even on a skipped frame.
    player.dir=steps.findIndex(([x,y])=>x===dx&&y===dy);
    if(remaining<timeLeft){
      trip.fraction+=advance;
      player.x=a.x+dx*trip.fraction;player.y=a.y+dy*trip.fraction;
      frame=reduced.matches?0:threeD?arthurStudy.frameAt(trip.phase):
        1+Math.floor(trip.phase*8)%8;
      follow();draw();request=requestAnimationFrame(tick);return;
    }
    player.x=b.x;player.y=b.y;remaining-=timeLeft;trip.fraction=0;trip.next++;
    if(trip.next===trip.path.length&&held.size){
      // Cross the next cell boundary within this same animation frame.
      // Keep the gait phase and sub-frame time, even when changing direction.
      const next=keyboardPlan();
      if(next){
        trip.path=next.path;trip.points=next.points;trip.next=1;
        remaining=Math.min(50,remaining);
      }
    }
  }
  const {points}=trip;
  trip=null;frame=0;follow();
  idle[controlled].stand(player.dir);
  report='已到达 · '+points+' 点';draw();
}
function keyboardPlan(){
  let dx=0,dy=0;
  for(const k of held){dx+=steps[hotkeys[k]][0];dy+=steps[hotkeys[k]][1]}
  dx=Math.sign(dx);dy=Math.sign(dy);
  if(!dx&&!dy)return;
  if(!diagonal&&dx&&dy){
    if(steps[actors[controlled].dir][1]===0)dy=0;
    else dx=0;
  }
  const {x,y}=actors[controlled];
  return allowed(x,y,dx,dy)?route(x+dx,y+dy):null;
}
// Read both keys together as in Unity's Update. Releasing a quick tap before
// the next frame still commits one step.
function readKeys(){
  cancelAnimationFrame(pendingKeys);pendingKeys=0;
  if(trip)return;
  const plan=keyboardPlan();
  if(plan!==undefined)travel(plan);
}
function clearKeys(){
  cancelAnimationFrame(pendingKeys);pendingKeys=0;held.clear();
}
function toggleAxes(){
  if(trip)return;
  diagonal=!diagonal;hover=null;report='';
  $('#axes').setAttribute('aria-pressed',!diagonal);
  $('#cost').textContent=diagonal?'直行 1 点 · 斜行 1.5 点':'只走相邻直格 · 每格 1 点';
  draw();
}
function cyclePlayer(){
  if(!threeD||trip)return;
  clearKeys();
  controlled=(controlled+1)%actors.length;
  refreshWardrobe();
  hover=null;report='';
  obstacles();follow();draw();
}
function toggleOutfit(){
  if(controlled!==0)return;
  outfit=!outfit;
  $('#vest').setAttribute('aria-pressed',outfit);
  draw();
}
function toggleHair(){
  if(controlled!==0)return;
  hair=!hair;
  $('#hair').setAttribute('aria-pressed',hair);
  draw();
}
function toggleGrid(){
  grid=!grid;$('#grid').setAttribute('aria-pressed',grid);draw();
}
function toggleTables(){
  if(trip)return;
  tables=!tables;obstacles();hover=null;report='';
  if(tables&&props.some(p=>p.optional&&actors.some(a=>
    (a.x===p.u||a.x===p.u-1)&&(a.y===p.v||a.y===p.v-1)))){
    tables=false;obstacles();report='请先让所有人离开桌椅范围';
  }
  $('#tables').setAttribute('aria-pressed',tables);draw();
}

// Resize the already composited pixel canvas. Sprites and input share one transform.
function resize(){
  const w=stage.clientWidth,h=stage.clientHeight;
  scale=zoom*Math.min(w/canvas.width,h/canvas.height);
  const cw=scale*canvas.width,ch=scale*canvas.height;
  const clamp=(v,r)=>Math.max(-r,Math.min(r,v));
  offsetX=clamp(offsetX,Math.max(0,(cw-w)/2));
  offsetY=clamp(offsetY,Math.max(0,(ch-h)/2));
  Object.assign(canvas.style,{width:cw+'px',height:ch+'px',left:((w-cw)/2+offsetX)+'px',top:((h-ch)/2+offsetY)+'px'});
  $('#hint').hidden=zoom>1;
}
function magnify(factor,x,y){
  const b=stage.getBoundingClientRect(),next=Math.min(4,Math.max(1,zoom*factor));
  const k=next/zoom;
  offsetX=k*offsetX+(1-k)*(x-b.left-b.width/2);
  offsetY=k*offsetY+(1-k)*(y-b.top-b.height/2);
  zoom=next;resize();
}
function follow(){
  if(zoom<=1||drag)return;
  const [x,y]=centre(actors[controlled]);
  const shift=(position,bound)=>Math.max(-bound,Math.min(bound,position))-position;
  offsetX+=shift((x-640)*scale+offsetX,stage.clientWidth*.34);
  offsetY+=shift((y-432)*scale+offsetY,stage.clientHeight*.32);
  resize();
}
function at(event){
  const b=canvas.getBoundingClientRect();
  const i=((event.clientX-b.left)*1280/b.width-590)/100;
  const j=((event.clientY-b.top)*800/b.height-144)/50;
  return [Math.floor(i+j),Math.floor(j-i)];
}
function bind(){
  $('#cycle').onclick=cyclePlayer;
  $('#axes').onclick=toggleAxes;
  if(!threeD){
    $('#vest').onclick=toggleOutfit;
    $('#hair').onclick=toggleHair;
  }
  $('#reset').onclick=reset;
  $('#tables').onclick=toggleTables;
  $('#grid').onclick=toggleGrid;
  for(const button of document.querySelectorAll('[data-place]'))button.onclick=()=>{
    if(trip)return;
    const options=place[button.dataset.place].map(([x,y])=>route(x,y)).filter(Boolean);
    travel(options.find(p=>p.points)||options[0]);
  };
  window.addEventListener('resize',resize);
  window.addEventListener('keydown',e=>{
    if(e.metaKey||e.altKey||e.ctrlKey)return;
    if(e.code in hotkeys){
      e.preventDefault();held.add(e.code);
      if(!trip&&!pendingKeys&&!e.repeat)pendingKeys=requestAnimationFrame(readKeys);
    }else if(!e.repeat){
      if(e.code==='KeyR')reset();
      if(e.code==='KeyP')cyclePlayer();
      if(e.code==='KeyT')toggleTables();
      if(e.code==='KeyG')toggleGrid();
      if(e.code==='KeyB')toggleAxes();
      if(!threeD&&e.code==='KeyV')toggleOutfit();
      if(!threeD&&e.code==='KeyH')toggleHair();
    }
  });
  window.addEventListener('keyup',e=>{
    if(pendingKeys&&held.has(e.code))readKeys();
    held.delete(e.code);
  });
  window.addEventListener('blur',clearKeys);
  if(threeD){
    arthurStudy.bindShift(setRunning);
    document.addEventListener('visibilitychange',()=>{
      if(document.hidden){
        clearKeys();
        cancelAnimationFrame(request);
      }else if(trip){
        // Time spent on a hidden tab must not skip the rest of the route.
        trip.last=performance.now();
        request=requestAnimationFrame(tick);
      }
    });
  }
  stage.addEventListener('wheel',e=>{
    e.preventDefault();
    magnify(Math.exp(-e.deltaY*(e.deltaMode===0 ? .0015 : .042)),e.clientX,e.clientY);
    hover=null;draw();
  },{passive:false});
  const touches=new Map();
  const pinch=()=>{
    const [a,b]=touches.values();
    return Math.hypot(a.x-b.x,a.y-b.y);
  };
  stage.onpointerdown=e=>{
    if(e.button!==0)return;
    stage.setPointerCapture(e.pointerId);
    touches.set(e.pointerId,{x:e.clientX,y:e.clientY});
    if(!drag)drag={x:e.clientX,y:e.clientY,l:offsetX,t:offsetY,moved:false};
    if(touches.size>1)drag.moved=true;
  };
  stage.onpointermove=e=>{
    if(drag&&touches.has(e.pointerId)){
      const span=touches.size===2?pinch():0;
      touches.set(e.pointerId,{x:e.clientX,y:e.clientY});
      if(span>0){
        const [a,b]=touches.values();
        magnify(pinch()/span,(a.x+b.x)/2,(a.y+b.y)/2);
      }else{
        const dx=e.clientX-drag.x,dy=e.clientY-drag.y;
        if(Math.hypot(dx,dy)>5)drag.moved=true;
        if(drag.moved){offsetX=drag.l+dx;offsetY=drag.t+dy;resize()}
      }
      if(drag.moved&&hover){hover=null;draw()}
    }else if(!trip){
      const [x,y]=at(e),end=hover?.path.at(-1);
      if(end?.x===x&&end?.y===y)return;
      hover=route(x,y);
      canvas.style.cursor=hover?.points?'pointer':zoom>1?'grab':'default';
      draw();
    }
  };
  function release(e){
    touches.delete(e.pointerId);
    if(!drag)return;
    if(touches.size){
      const p=touches.values().next().value;
      drag={...p,l:offsetX,t:offsetY,moved:true};return;
    }
    const tap=e.type==='pointerup'&&!drag.moved&&!trip;
    drag=null;
    if(tap)travel(route(...at(e)));
  }
  stage.onpointerup=stage.onpointercancel=release;
  stage.onpointerleave=()=>{if(hover){hover=null;draw()}};
}
load().catch(err=>{
  $('#loading').hidden=false;
  $('#loading').textContent='大厅载入失败 · '+err.message;
  console.error(err);
});
