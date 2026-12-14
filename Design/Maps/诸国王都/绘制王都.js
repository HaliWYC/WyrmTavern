/* 地形、里坊、交通和具名建筑共用一套北向局部坐标。屋群纹理只表示用地。 */
function vacantCityPlots(plan) {
  return (plan.plots || []).filter(p => !plan.sites.some(s => s.plotId === p.id));
}
// 整幅城图投影的 CSS 像素宽；区间重叠，拖曳、滚轮、手势共用同一笔墨浓度。
const seatInkRanges = {
  arteries:[28,145], terrain:[56,295], districts:[64,228], lanes:[130,345],
  landmarks:[150,360], texture:[185,430], buildings:[230,590], plots:[250,535], roofs:[290,790]
};
function zoomFade(value, lo, hi) {
  const t=Math.max(0,Math.min(1,(value-lo)/(hi-lo)));
  return t*t*(3-2*t);
}
function seatLabelInk(span,feature) {
  if(feature.ward)return zoomFade(span,125,245);
  if(feature.landmark)return zoomFade(span,152,292);
  if(feature.seat||feature.featured)return zoomFade(span,163,315);
  if(feature.plot)return zoomFade(span,270,465);
  return zoomFade(span,330,610);
}
function setSeatInkScale(group, span) {
  if(group.seatInkSpan===span)return;
  group.seatInkSpan=span;
  const style=group.style;
  style.setProperty('--seat-outline',zoomFade(span,7,32)*(1-zoomFade(span,94,245)));
  for(const [name,[lo,hi]] of Object.entries(seatInkRanges)){
    style.setProperty('--seat-'+name,zoomFade(span,lo,hi));
  }
}
function drawSeatOutline(parent,plan) {
  // 沿用真实街区边线；水道、坡地与聚落之间的空隙留在远景轮廓中。
  const path=document.createElementNS('http://www.w3.org/2000/svg','path');
  path.setAttribute('data-seat-layer','outline');
  path.style.opacity='var(--seat-outline,1)';
  path.setAttribute('d',plan.wards.map(w=>w.d).join(' '));
  path.setAttribute('fill','#92765d');
  path.setAttribute('stroke','#655441');
  path.setAttribute('stroke-width','5');
  path.setAttribute('stroke-linejoin','round');
  parent.append(path);
  return path;
}
function drawRoyalSeat(svg, plan, prefix, progressive=false) {
  const ns = 'http://www.w3.org/2000/svg';
  const make = (tag, attrs, parent) => {
    const node = document.createElementNS(ns, tag);
    for (const [key, value] of Object.entries(attrs)) node.setAttribute(key, value);
    parent.append(node);
    return node;
  };
  const paint = (parent,d,fill,stroke='none',width=1,other={}) =>
    make('path',{d,fill,stroke,'stroke-width':width,'stroke-linejoin':'round','stroke-linecap':'round',...other},parent);
  const rect = (parent,x,y,w,h,fill,stroke='none',width=.7) =>
    make('rect',{x,y,width:w,height:h,fill,stroke,'stroke-width':width},parent);
  const circle = (parent,cx,cy,r,fill) => make('circle',{cx,cy,r,fill},parent);
  const palette = {sea:'#a9baad',ground:'#e6dfc8',high:'#cec0a1',rock:'#b99e86',chalk:'#eee8d4',lava:'#937f76',ice:'#d7e7e7',snow:'#eef3ef',forest:'#a8bd98',wet:'#bec8a6',water:'#a3cbd1',sand:'#e4c9a0',field:'#ccd0a4'};
  const wards = {royal:'#d9b98b',civic:'#d4c4ad',church:'#c4b8ca',market:'#e5c39a',home:'#d7cbb3',craft:'#cfb59e',port:'#c5bfad',garden:'#adbd90'};
  const style = {
    '波赫洛亚':['#957c68','#d0d8cd',-13,'hall'], '阿拉塔':['#9f7957','#dbc59b',-21,'terrace'],
    '玛舒拉':['#a47660','#ddbd97',-12,'terrace'], '斯刻里亚':['#98725b','#d4a687',-8,'port'],
    '克瑞提亚':['#9a765f','#e5c9a2',16,'court'], '霍沙兰':['#997556','#e4c493',3,'court'],
    '阿瓦利恩':['#937d61','#c1b089',-17,'round'], '阿卡缇亚':['#797953','#b8ae86',-22,'wood'],
    bridge:['#726c62','#c6ab91',12,'terrace'], grain:['#947448','#d6b87c',-8,'court'],
    dike:['#846b57','#c3a085',-27,'port']
  }[plan.styleKey || plan.realm];
  const ink='#665f4e', paper='#ede2c8', masonry='#bba88d';
  const defs=make('defs',{},svg);
  // 交互地图分层显影，缩略图与印图直接画完整图形。
  const layer=(name,parent=svg)=>progressive
    ? make('g',{'data-seat-layer':name,style:'opacity:var(--seat-'+name+',1)'},parent) : parent;
  function pattern(id,w,h,angle=0) {
    return make('pattern',{id:prefix+'-'+id,width:w,height:h,patternUnits:'userSpaceOnUse',patternTransform:'rotate('+angle+')'},defs);
  }
  const tiled=name=>'url(#'+prefix+'-'+name+')';
  const patterns = {
    water: [36,21, 'M2 8q5 -2 11 0t9 0 M24 18q4 -1.2 8 0','#72a3af'],
    rock: [44,39, 'M-3 29l11 -9 5 3 13 -14 8 3 M13 31l8 -9 M31 24l7 -8','#9f8877'],
    chalk: [48,29,'M-2 20l12 -4 10 1 11 -4 8 1 M6 23l10 -3 7 1 M27 7l11 -3 8 2','#c2bca9'],
    lava: [49,34,'M-2 23l12 -6 9 1 12 -7 11 2 M6 26l12 -5 6 1 M23 22l3 -5 M34 12l-2 5','#736261'],
    snow: [52,38, 'M2 27l13 -15 8 7 5 -2 12 11 M12 17l3 -5 8 7','#b8cace'],
    ice: [48,27, 'M1 15l10 -2 8 3 11 -6 M19 16l5 6 9 1','#a3c5cd'],
    high: [48,41, 'M-3 28q15 2 21 -9t33 -6 M10 37q11 -6 14 -13','#b4a78d'],
    field:[36,30,'M2 4l18 -4 M0 10l26 -5 M4 15l24 -5 M6 20l24 -5 M32 1l3 17','#a7ae7c'],
    sand:[47,34,'M1 19q11 -7 25 -4 M22 27q11 -5 21 -3','#cfb18a'],
    wet:[33,23,'M4 17l-2 -5m2 5 1 -8m0 8 3 -5 M19 7l1 -5m0 6 3 -3 M14 20h11','#94a484']
  };
  for(const [id,[w,h,line,color]] of Object.entries(patterns))paint(pattern(id,w,h),line,'none',color,1);
  const wood=pattern('forest',28,23);
  for(const [x,y,r] of [[5,9,3.9],[14,15,4.3],[24,5,3.5]]){
    circle(wood,x+1,y+1,r,'#819b76');circle(wood,x,y-1,r,'#93ad85');
    paint(wood,'M'+x+' '+(y-1)+'v4','none','#7c926d',.6);
  }
  function cluster(parent,x,y){
    const g=make('g',{transform:'translate('+x+' '+y+')'},parent);
    if(style[3]==='round'){make('ellipse',{cx:0,cy:0,rx:4.3,ry:3.5,fill:style[1],stroke:style[0],'stroke-width':.8},g);circle(g,0,0,.8,style[0]);}
    else if(style[3]==='court'){paint(g,'M-5 -4h10v8h-10z M-2 -1v3h4v-3Z',style[1],style[0],.8,{'fill-rule':'evenodd'});}
    else if(style[3]==='hall'){paint(g,'M-6 -2l2 -2h8l2 2v4l-2 2h-8l-2 -2Z',style[1],style[0],.8);paint(g,'M-4 0h8','none',style[0],.8);}
    else{rect(g,-4.6,-2.7,9.2,5.4,style[1],style[0],.8);paint(g,'M-4 0h8','none',style[0],.6);}
  }
  const measured=Array.isArray(plan.roofs)&&typeof stampRoof==='function';
  if(!measured){
    const streets=pattern('houses',33,26,style[2]);cluster(streets,6,6);cluster(streets,20,7);cluster(streets,11,20);
    if(style[3]!=='wood'&&style[3]!=='round')cluster(streets,26,20);
  }
  const terrain=layer('terrain');
  // 独立城图的首层铺满纸面。大陆上的城直接沿用身下的地表。
  for(const land of (progressive?plan.land.slice(1):plan.land)){
    const texture=land.material in palette?land.material:land.type;
    paint(terrain,land.d,progressive&&texture==='water'?'#86adae':palette[texture]);
    if(texture in patterns||texture==='forest')paint(layer('texture',terrain),land.d,tiled(texture));
  }
  const districts=layer('districts');
  for(const [i,w] of plan.wards.entries()){
    const g=make('g',{'data-ward':i},districts);
    if(measured)paint(g,w.d,streetPattern(w.paper,plan.streets),'#9d886b',.44);
    else paint(g,w.d,wards[w.type]||wards.home,'#9f9888',1.05);
    if(!measured&&['home','craft','port','market'].includes(w.type))paint(layer('roofs',g),w.d,tiled('houses'),'none',0,{opacity:w.type==='home'?'.97':'.62'});
    else if(w.type==='garden')paint(layer('texture',g),w.d,tiled('forest'),'none',0,{opacity:'.9'});
  }
  // 与 Unity 使用相同的筛选结果。落位已排除河岸、巷道和地标，不在街区边缘截断房屋。
  if(measured){
    const blocks=layer('roofs'),row=make('g',{transform:'rotate('+style[2]+')'},blocks);
    const corners=[[6,6],[20,7],[11,20],[26,20]];
    let index=0;
    for(let j=0;j<plan.roofs.length;j+=2){
      index+=plan.roofs[j];
      const [dx,dy]=corners[index%4];
      const x=Math.floor(index/208)*33-330+dx,y=Math.floor(index/4)%52*26-330+dy;
      stampRoof(row,plan.roofs[j+1],x-4.6,y-2.7,9.2,5.4);
    }
  }
  const lots=layer('plots');
  for(const plot of vacantCityPlots(plan)){
    const g=make('g',{'data-plot':plot.id},lots);
    if(measured)paint(g,plot.d,streetPattern(1,plan.streets),'#968b67',.53);
    else paint(g,plot.d,'#e6e5c6','#377769',1.9,{'stroke-dasharray':'5 3'});
  }
  // Rivers, paths and roads are drawn before bridges so that every crossing remains visible.
  const order={water:0,ridge:1,wall:2,lane:3,road:4,tunnel:5,aqueduct:6,stair:7,bridge:8};
  let previousLevel='',network=svg;
  for(const line of [...plan.lines].sort((a,b)=>order[a.type]-order[b.type])){
    const type=line.type, w=line.width||({road:6,lane:3,wall:4.8,bridge:6,stair:5.5,water:7,tunnel:4,ridge:2.2,aqueduct:3.8}[type]);
    const level=type==='ridge'?'terrain':line.season==='low'||['lane','tunnel','stair','aqueduct'].includes(type)?'lanes':'arteries';
    if(level!==previousLevel){network=layer(level);previousLevel=level;}
    if(line.season==='low'){
      paint(network,line.d,'none','#786f56',w+1,{'stroke-dasharray':'4.5 3.5'});
      paint(network,line.d,'none','#ece1bf',Math.max(1,w-1),{'stroke-dasharray':'4.5 3.5'});continue;
    }
    if(type==='water'){paint(network,line.d,'none','#80acb7',w+1);paint(network,line.d,'none',palette.water,w);continue;}
    if(type==='ridge'){paint(network,line.d,'none','#967e6a',w,{opacity:'.72'});continue;}
    if(type==='wall'){paint(network,line.d,'none','#726c5a',w+1);paint(network,line.d,'none','#bcae90',w*.62);paint(network,line.d,'none','#756d58',w,{'stroke-dasharray':'2 13'});continue;}
    if(type==='tunnel'){paint(network,line.d,'none','#6d6063',w,{'stroke-dasharray':'5 4'});continue;}
    if(type==='aqueduct'){paint(network,line.d,'none','#7c8175',w+1.6);paint(network,line.d,'none','#a7cbd1',w*.7);continue;}
    const edge=type==='bridge'?'#695b46':'#b3a283', fill=type==='bridge'?'#d9bc8c':'#f6edda';
    paint(network,line.d,'none',edge,w+1.7);paint(network,line.d,'none',fill,w);
    if(type==='stair'||type==='bridge')paint(network,line.d,'none',edge,w*.84,{'stroke-dasharray':'1 3.5',opacity:'.68'});
  }
  if(measured){
    const streets=layer('arteries');
    layRoads({6:streets,7:streets,8:layer('arteries')},plan.streets);
    layBlocks(layer('roofs'),plan.streets);
  }
  const plotGates=layer('plots'),buildings=layer('buildings'),landmarks=layer('landmarks');
  function landmark(site,i) {
    const {x,y,w,h,kind}=site;
    const parent=site.seat||site.featured||kind==='palace'?landmarks:buildings;
    const g=make('g',{'data-site':i,transform:'translate('+x+' '+y+') rotate('+(site.angle||0)+') scale('+w/24+' '+h/18+')'},parent);
    if(site.roof&&typeof stampRoof==='function'){
      stampRoof(g,site.roof,-12,-9,24,18);return;
    }
    if(site.form==='beacon'){
      paint(g,'M-7 -6l7 -2 7 2 2 7 -3 6h-12l-3 -6Z',masonry,ink,.9);
      circle(g,0,0,5.3,'#e8deba');circle(g,0,0,2.8,'#b4813b');
      paint(g,'M-5 0h2m6 0h2M0 -5v2m0 6v2','none',ink,.7);return;
    }
    if(site.form==='slipway'){
      paint(g,'M-10 -6l19 1 2 11 -21 -2Z','#c5a987',ink,.85);
      for(const x of [-7,-3,1,5])paint(g,'M'+x+' -5l2 10','none',ink,.7);
      paint(g,'M-10 -3l20 2 M-10 2l20 2','none','#e8d3aa',.8);return;
    }
    if(site.form==='saltern'||site.form==='nursery'){
      rect(g,-11,-8,22,16,paper,ink,.8);
      const beds=site.form==='saltern'?['#c4d5cc','#dadac6','#e8e2cc']:['#8ca77c','#afb982','#839e77'];
      for(let i=0;i<3;i++)for(const y of [-6,1])rect(g,-9+i*6.3,y,5.2,5,beds[i],ink,.45);
      return;
    }
    if(site.form==='memorial-gallery'){
      paint(g,'M-11 -6H11V-2H-7V7H-11Z','#ada4a0',ink,.85);
      for(const x of [-5,-1,3,7])rect(g,x,0,2.1,4.8,'#c2bdb0',ink,.5);return;
    }
    if(site.form==='heat-court'){
      paint(g,'M-12 -4l7 -4 13 2 3 6 -4 7 -15 1Z','#c4a58e',ink,1);
      paint(g,'M-7 5l-1 -6 5 -4 8 1 2 3 M-4 0l3 2 -2 3 5 -2','none','#845e4c',1.3);return;
    }
    if(site.form==='sluice-court'||site.form==='water-divider'){
      rect(g,-11,-8,22,16,masonry,ink,.85);
      const channel=site.form==='sluice-court'?'M-10 2h20 M-2 -7v14 M2 -7v14':'M-10 0h8l11 -5 M-2 0l11 5';
      paint(g,channel,'none','#618d96',2);rect(g,-10,-7,6,4,'#b49773',ink,.6);return;
    }
    if(site.form==='pack-yard'){
      rect(g,-11,-8,22,16,paper,ink,.8);rect(g,-10,-7,20,3.8,style[1],ink,.65);
      for(const x of [-8,8])paint(g,'M'+x+' -1v7m-1.5 -2h3','none',ink,1.2);return;
    }
    if(site.form==='stone-bridge'){
      for(const u of [-8,-3,2,7])paint(g,'M'+u+' -5l1 -4 1 4v10l-1 2 -1 -2Z',masonry,ink,.45);
      rect(g,-12,-4.4,24,8.8,'#d2c5ab',ink,.7);
      paint(g,'M-12 -3h24 M-12 3h24','none',ink,.55);return;
    }
    if(site.form==='grain-pits'){
      rect(g,-12,-8,24,16,'#d9ccaa',ink,.65);
      for(const v of [-3.8,3.8])for(const u of [-7,0,7]){
        make('ellipse',{cx:u,cy:v,rx:2.5,ry:2.1,fill:'#bf9b62',stroke:ink,'stroke-width':.55},g);
        paint(g,'M'+(u-1.3)+' '+v+'h2.6','none',ink,.55);
      }return;
    }
    if(site.form==='granary'){
      rect(g,-11.5,-7,23,14,style[1],ink,.85);
      paint(g,'M-11 0h22 M-6 -6v12 M0 -6v12 M6 -6v12','none',style[0],.65);return;
    }
    if(site.form==='weigh-house'){
      rect(g,-11,-8,22,16,paper,ink,.8);rect(g,-10,-7,20,5.5,style[1],ink,.65);
      rect(g,-8,0,4,6,style[1],ink,.65);paint(g,'M0 3h8 M4 0v6','none',ink,.9);return;
    }
    if(site.form==='sluice'){
      rect(g,-11,-8,4.7,16,masonry,ink);rect(g,6.3,-8,4.7,16,masonry,ink);
      paint(g,'M-7 -2H7 M-7 1H7','none','#6b5740',1.7);return;
    }
    if(site.form==='gauge'){
      rect(g,-9,-5,18,10,masonry,ink);paint(g,'M-7 3h14 M-6 0v3 M-2 1v2 M2 0v3 M6 1v2','none',ink,1);return;
    }
    if(site.form==='timber-yard'){
      rect(g,-11,-8,22,16,paper,ink,.65);
      for(const y of [-5,-2,1])rect(g,-8,y,13,1.5,'#a27d57',ink,.45);
      rect(g,6,-2,3.5,8,style[1],ink,.6);return;
    }
    if(kind==='cistern'){rect(g,-11,-8,22,16,masonry,ink);rect(g,-9,-6,18,12,'#9abfc3',ink,.6);paint(g,'M-7 2q4 -2 9 -1','none','#d6ebea',.7);return;}
    if(kind==='dock'||kind==='bridge'){rect(g,-11,-4,22,8,'#c3a886',ink,1);for(let j=-9;j<10;j+=4)paint(g,'M'+j+' -3v6','none','#746550',.7);if(kind==='dock'){rect(g,-10,-8,4,15,'#aa987b',ink,.5);rect(g,6,-8,4,15,'#aa987b',ink,.5);}return;}
    if(kind==='tower'){make('ellipse',{cx:0,cy:0,rx:9,ry:8,fill:masonry,stroke:ink,'stroke-width':1.2},g);make('ellipse',{cx:0,cy:-.6,rx:5.3,ry:4.4,fill:style[1],stroke:style[0]},g);return;}
    if(kind==='gate'){rect(g,-12,-6,8,12,masonry,ink,1);rect(g,4,-6,8,12,masonry,ink,1);paint(g,'M-4 -4h8M-4 4h8','none',ink,.9);return;}
    if(kind==='stage'){paint(g,'M-11 1Q0 -15 11 1l-4 6q-7 -7 -14 0Z',paper,ink,1);paint(g,'M-8 1q8 -8 16 0M-6 3q6 -6 12 0','none',style[0],.7);rect(g,-5,6,10,2,style[0]);return;}
    if(kind==='market'){rect(g,-12,-8,24,16,paper,ink,.8);for(const a of [-8,-2,4])for(const b of [-6,2])rect(g,a,b,4.5,4,'#c99b71',ink,.6);return;}
    if(kind==='court'){rect(g,-11,-8,22,16,paper,ink);rect(g,-9,-6,18,12,'none','#b9a68d',.6);return;}
    if(kind==='palace'){
      const roof='#ab865f';
      const hall=(x,y,w,h)=>{rect(g,x,y,w,h,roof,ink,.8);paint(g,'M'+(x+1.2)+' '+(y+h/2)+'h'+(w-2.4),'none',paper,.75);};
      const court=(x,y,w,h)=>rect(g,x,y,w,h,paper,masonry,1);
      switch(plan.realm){
        case '波赫洛亚': // 议场一侧的长厅与两翼风障
          paint(g,'M-12 -4l2 -3h18l3 3v5l-3 3h-18l-2 -3Z',roof,ink,1);
          paint(g,'M-10 -1h19 M-10 3v5h6 M9 3v4','none',ink,1);break;
        case '阿拉塔': court(-11,-8,20,16);hall(-10,-7,16,6);hall(-9,1,5,6);rect(g,6,-7,5,6,masonry,ink);break;
        case '玛舒拉': // 沿同一层岩阶横向展开
          court(-11,-5,22,12);hall(-11,-7,21,5);paint(g,'M-11 2h18 M-7 5H8','none',masonry,1.3);break;
        case '斯刻里亚': court(-10,-8,20,16);hall(-9,-7,18,5);hall(-9,-1,4,8);hall(6,0,4,7);break;
        case '克瑞提亚': court(-11,-7,15,14);hall(-11,-8,14,5);hall(4,-5,7,12);hall(-10,5,11,3);break;
        case '霍沙兰':
          court(-11,-8,22,16);hall(-7,-6,14,9);
          for(const x of [-7,-2,3,8])circle(g,x,5.5,.85,ink);break;
        case '阿瓦利恩': court(-11,-7,22,14);hall(-10,-6,14,6);hall(4,0,6,5);
          paint(g,'M-10 5h9','none',ink,1.1);break;
        case '阿卡缇亚': hall(-10,-7,8,5);hall(0,-4,10,5);hall(-5,3,11,5);
          paint(g,'M-9 1l7 -2 4 3','none',masonry,1.6);break;
      }
      return;
    }
    if(site.seat&&plan.realm==='玛舒拉'){
      paint(g,'M-12 -5l6 -2 6 1 8 -2 4 1v10l-7 1 -8 -1 -9 2Z',masonry,ink,1);
      paint(g,'M-10 2l8 -1 7 1 6 -2','none','#695d70',2.1);return;
    }
    if(site.seat&&plan.realm==='阿拉塔'){
      paint(g,'M-11 -8l14 1 8 3 -1 11 -10 1 -10 -4Z',paper,ink,1);
      paint(g,'M-8 2v-7h10l5 3 M-5 3v-5h8','none','#947e91',1.7);return;
    }
    if(kind==='temple'||kind==='school'){
      rect(g,-11.5,-8.5,23,17,paper,ink,.85);
      const roof=kind==='temple'?'#9b879f':style[0];
      rect(g,-8.5,-6,17,4.6,roof,ink,.75);rect(g,-9,-.7,4.5,6.5,style[1],ink,.7);rect(g,4.5,-.7,4.5,6.5,style[1],ink,.7);
      paint(g,'M-6 -4h12 M-3 6h6','none',ink,.8);return;
    }
    if(kind==='workshop'){rect(g,-10,-7,15,14,style[1],ink);circle(g,7,3,4,style[0]);paint(g,'M-8 -1h11','none',style[0],.8);return;}
    rect(g,-11,-6.5,22,13,style[1],ink,1);paint(g,'M-11 -6.5l4 6.5 -4 6.5 M-7 0h14l4 -6.5 M7 0l4 6.5','none',style[0],.8);
  }
  if(!measured)for(const plot of vacantCityPlots(plan)){
    const g=make('g',{'data-plot-gate':plot.id},plotGates),[x,y]=plot.access;
    circle(g,x,y,3.1,'#327366');circle(g,x,y,1.4,paper);
  }
  plan.sites.forEach(landmark);
}
