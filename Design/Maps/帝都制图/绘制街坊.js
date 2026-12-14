/* Draw the streets and small-scale architectural detail in the registered city coordinates.
   Each district keeps its surveyed outline and named buildings from the JSON plan. */
function illustrateLogres(parent) {
  const ns = 'http://www.w3.org/2000/svg';
  const color = name => 'var(--lc-' + name + ')';
  function element(type, attrs, into) {
    const e = document.createElementNS(ns, type);
    for (const [key, value] of Object.entries(attrs)) e.setAttribute(key, value);
    into.append(e);
    return e;
  }
  function path(into, d, fill, stroke, width, more = {}) {
    return element('path', { d, fill: fill ? color(fill) : 'none',
      stroke: stroke ? color(stroke) : 'none', 'stroke-width': width || 0,
      'stroke-linecap': 'round', 'stroke-linejoin': 'round', ...more }, into);
  }
  function group(into, attrs) { return element('g', attrs || {}, into); }
  function ellipse(into, x, y, rx, ry, fill, stroke, width) {
    return element('ellipse', {cx:x, cy:y, rx, ry, fill:fill ? color(fill) : 'none',stroke:stroke ? color(stroke) : 'none','stroke-width':width||0},into);
  }
  const defs = parent.querySelector('defs');
  // 帝都独立分图没有大地图图集，仍可单独打开。
  const art = typeof stampRoof==='function'&&typeof buildingArt!=='undefined'?buildingArt:null;
  const map = new Map(Array.from(parent.querySelectorAll('[data-lr-shape]'), node=>[node.dataset.lrShape,node]));
  if(art)return drawImperialSurvey(parent,map,surveyRoofs);
  const dim = path => path.getBBox();
  function randomizer(key) {
    let state = 2166136261;
    for (const ch of key) state = Math.imul(state ^ ch.charCodeAt(0), 16777619);
    return () => { state = (Math.imul(1664525,state) + 1013904223) >>> 0; return state/4294967296; };
  }
  function use(into, id, x, y, scale=1, rotation=0) {
    return element('use',{href:'#lr-art-'+id,transform:'translate('+x.toFixed(1)+' '+y.toFixed(1)+') rotate('+rotation.toFixed(1)+') scale('+scale.toFixed(2)+')'},into);
  }
  function design(id, draw) { const g=group(defs,{id:'lr-art-'+id});draw(g); }
  // Oblique eaves, roof ridges and courtyards describe the character of a block at city scale.
  function pitchedRoof(into, x, y, w, h, material) {
    const cell=art?.row?.[material];
    if(cell){stampRoof(into,cell,0,0,1,1,'matrix('+[w,-1,0,h,x,y].join(' ')+')');return;}
    const wallHeight=Math.min(2.6, h*.22);
    path(into,'M'+x+' '+(y+h)+'l'+w+' -1v'+wallHeight+'l-'+w+' 1z','facade','masonry',.34);
    path(into,'M'+x+' '+y+'l'+w+' -1v'+h+'l-'+w+' 1z',material,'masonry',.38);
    const ridge=Math.min(w*.48,h*.23+1);
    path(into,'M'+(x+w)+' '+(y-1)+'l-'+ridge+' '+(h*.48)+'h-'+(w-2*ridge)+'l-'+ridge+' '+(h*.52)+'l'+w+' -1z','shadow',null,0,{opacity:'.23'});
    path(into,'M'+x+' '+y+'l'+ridge+' '+(h*.45)+'l'+(w-2*ridge)+' -1l'+ridge+' -'+(h*.45)+'M'+(x+ridge)+' '+(y+h*.45)+'L'+x+' '+(y+h)+'M'+(x+w-ridge)+' '+(y+h*.45-1)+'L'+(x+w)+' '+(y+h-1),null,'masonry',.45);
  }
  design('house',g=>{pitchedRoof(g,0,0,9,5.9,'roof');pitchedRoof(g,6.2,4.8,3.4,3.8,'slate');});
  design('shop',g=>{if(art){stampRoof(g,7,0,0,12,10);return;}pitchedRoof(g,0,0,12,6.7,'brick');path(g,'M.2 7.8l11.7-1 1.6 2.5L.5 10.3Z','awning','masonry',.28);});
  design('hall',g=>{pitchedRoof(g,0,0,16,7,'slate');pitchedRoof(g,9,5.3,7,4.5,'roof');});
  design('yard',g=>{pitchedRoof(g,0,0,15,4.1,'roof');pitchedRoof(g,0,4.3,4.4,8,'brick');pitchedRoof(g,8.1,9.4,7.1,3.7,'roof');ellipse(g,7.6,7.1,1.1,.8,'water','masonry',.32);});
  design('cloister',g=>{pitchedRoof(g,0,0,17,4.2,'slate');pitchedRoof(g,0,4,4.8,8,'slate');pitchedRoof(g,12.6,4.2,4.3,7,'slate');pitchedRoof(g,4,10.8,9,3.5,'slate');});
  design('crown',g=>{ellipse(g,.9,1.7,2.9,2.2,'shadow');path(g,'M-3 .8q-1.1-2.2.9-3 1.9-2.7 3.6-.7 2.5-.4 2.2 2 .9 2.6-1.4 2.9-3.1 1.2-5.3-1.2Z','leaf','leaf-dark',.35);path(g,'M-2.1-.6q.1-2 1.7-2.1',null,'leaf-sun',.7);});
  design('tower',g=>{if(art){stampRoof(g,102,-4,-4,8,8);return;}path(g,'M-3.5-2h6.4v6l-2.2 1.5h-4.2z','facade','masonry',.65);path(g,'M-4-1.6l2.1-4.9 4.9-.2L4 .1 1.4 1.3z','slate','masonry',.6);path(g,'M-1 .5v2.1M1 .1v2',null,'masonry',.4);});
  design('granary',g=>{if(art){stampRoof(g,4,-4,-3,8,6);return;}ellipse(g,0,.6,3.3,2.6,'facade','masonry',.35);path(g,'M-3.7-.2L-.4-3.9l4.1 3.1Q.3 1.9-3.7-.2Z','roof','masonry',.35);});
  design('boat',g=>{path(g,'M-1.4-.1Q-.5-3.6 1.4-5.4q2.5 5.5-1.7 10C-.9 2.3-1.3.7-1.4-.1Z','hull','masonry',.4);path(g,'M-.2 2.2L.8-2.6M-.8-.8l2 .3',null,'paper',.55);});
  for(let variant=0;variant<6;variant++)design('row-'+variant,g=>{
    const rng=randomizer('terraced-row-'+variant);
    // Shared party walls enclose short rear yards; gable heights, back lanes and side sheds vary by block.
    const d=variant%2;path(g,'M-17-10L16-11 17 9-16 10Z','yard-floor',null,0);
    let x=-17;for(let i=0;i<5;i++){const w=5.2+rng()*2.1;pitchedRoof(g,x,-10+(i>2?-.7:0),w,5+rng()*1.7,i%3===d?'brick':'roof');x+=w-.25;}
    x=-16;for(let i=0;i<4;i++){const w=6.5+rng()*2.2;pitchedRoof(g,x,4.4+(i%2)*.5,w,4.3+rng()*1.6,i===variant%4?'slate':'roof');x+=w-.2;}
    if(variant%3!==1)pitchedRoof(g,-16,-3.9,4.7,8,'roof');
    if(variant%3!==2)pitchedRoof(g,11,-4.8,4,7.8,'brick');
    if(variant%2===1){ellipse(g,4,.6,.94,.7,'water','masonry',.25);use(g,'crown',-1,.2,.53);}
  });
  // Building sections are distinct even on a monochrome print: arcades, stair streets,
  // walled courtyard lanes and elongated canal-side plots have different footprints.
  for (let v=0;v<3;v++) {
    design('forum-block-'+v,g=>{
      path(g,'M-15 -8L11 -11 15 6 -10 11Z','stone','masonry',.5);
      pitchedRoof(g,-14,-8,21,4.2,'brick'); pitchedRoof(g,-13,-4,5.4,13,'roof');
      pitchedRoof(g,7,-7,4.7,15,'brick'); pitchedRoof(g,-6,5,14,4,'slate');
      for(let i=0;i<6;i++)ellipse(g,-7+i*2.6,-2.4,.55,.55,'facade','masonry',.22);
      if(v===1)ellipse(g,2,1.6,1.8,1.3,'water','masonry',.26);
    });
    design('harbour-block-'+v,g=>{
      path(g,'M-14 6L14 2 15 6 -13 10Z','stone','masonry',.42);
      pitchedRoof(g,-14,-5,8,9,'slate');pitchedRoof(g,-4,-8,11,6.3,'roof');pitchedRoof(g,4,-2,10,6,'brick');
      for(let i=0;i<4;i++)path(g,'M-5 '+(2.2+i*1.15)+'l7 -1',null,'masonry',.32);
      if(v!==1){ellipse(g,1,-5,3,2,'facade','masonry',.4);path(g,'M-2.2 -5.9q2-5.4 5.1-.6q-2.1 2-5.1.6Z','metal','masonry',.43);}
    });
    design('terrace-block-'+v,g=>{
      path(g,'M-16 -8L14 -8 15 10-15 10Z','garden-ground','line',.46);
      pitchedRoof(g,-13,-7.7,19,5,'slate');pitchedRoof(g,-11,0,5.2,6.4,'roof');pitchedRoof(g,5,0,5.1,6.4,'slate');
      path(g,'M-6 4H5m-4 -6v10',null,'paper',1.12);
      use(g,'crown',12,-5,.9);if(v===1)use(g,'crown',-3,6,.65);
    });
    design('canal-block-'+v,g=>{
      for(let i=0;i<5;i++){const x=-14+i*5.5,y=(i%3)*.8-8;pitchedRoof(g,x,y,4.65,11+(i+v)%3,'roof');
        if((i+v)%2===0)path(g,'M'+x+' '+(y+11)+'l4.4-.5 1.3 2-5 .5Z','awning','masonry',.28);}
      path(g,'M-15 8q13 -2 30 .1',null,'masonry',.55);
    });
  }
  const hasPoint = (poly,x,y) => poly.isPointInFill(new DOMPoint(x,y));
  function clipped(node, poly, stem) {
    const id='lr-decoration-'+stem, clip=element('clipPath',{id},defs);
    element('path',{d:poly.getAttribute('d')},clip);
    return group(node,{'clip-path':'url(#'+id+')'});
  }
  function materials(id,role) {
    if(/noble|royal|garden|park|palace/i.test(id+' '+role))return ['garden-ground','cloister'];
    if(/dock|port|wharf|boat|warehouse/i.test(id+' '+role))return ['quay-floor','hall'];
    if(/market|trade|guild|craft/i.test(id+' '+role))return ['market-ground','shop'];
    if(/church|clergy|civic/i.test(id+' '+role))return ['civic-ground','cloister'];
    return ['home-ground','house'];
  }
  function drawWard(node,id,shape) {
    const {x,y,width,height}=dim(shape); if(!width||!height)return;
    const rng=randomizer(id),role=node.dataset.lrRole||'',exclusive=node.dataset.lrExclusive==='1',paint=materials(id,role);
    shape.setAttribute('fill',color(paint[0]));
    shape.setAttribute('fill-opacity','1');
    const ink=clipped(node,shape,id+'-blocks');
    if(exclusive) return;
    const old=/old|west-house|west-works|artisan/i.test(id), port=paint[0]==='quay-floor';
    const borough=node.dataset.lrBorough||'',angle=borough==='forum-city'?-21+30*rng():borough==='harbour-city'?-25+rng()*25:borough==='canal-city'?16+rng()*15:borough==='terrace-city'?-7+rng()*6:port?9:(rng()-.5)*(old?55:24), rad=angle*Math.PI/180, cos=Math.cos(rad), sin=Math.sin(rad);
    const mid=[x+width/2,y+height/2],radius=Math.hypot(width,height)*.52;
    const mapped=(xx,yy)=>[mid[0]+xx*cos-yy*sin,mid[1]+xx*sin+yy*cos];
    // Groups of three to ten roofs face a local lane, with a rear yard and scattered trees.
    const pitchX=port?42:old?32:37,pitchY=port?29:old?25:25;
    // Face rows toward the longest side of each surveyed parcel, with a right-angle
    // turn in occasional alleys. The continuous canal bank defines the plot before its houses.
    const parcels=(shape.getAttribute('d').match(/M[^M]*/gi)||[]).map((ring,index)=>{
      const numbers=(ring.match(/-?[\d.]+/g)||[]).map(Number),pts=[];
      for(let i=0;i+1<numbers.length;i+=2)pts.push([numbers[i],numbers[i+1]]);
      if(pts.length<3)return null;
      let longest=0,bearing=angle,minX=Infinity,minY=Infinity,maxX=-Infinity,maxY=-Infinity;
      for(let i=0;i<pts.length;i++){const [x,y]=pts[i],[u,v]=pts[(i+1)%pts.length],len=Math.hypot(u-x,v-y);
        if(len>longest){longest=len;bearing=Math.atan2(v-y,u-x)*180/Math.PI;}
        minX=Math.min(minX,x);maxX=Math.max(maxX,x);minY=Math.min(minY,y);maxY=Math.max(maxY,y);
      }
      bearing=((bearing+180)%180)-90;
      if((index+(id.length%4))%3===1)bearing+=90;
      return {minX,minY,maxX,maxY,bearing};
    }).filter(Boolean);
    let row=0;
    for(let yy=-radius; yy<=radius; yy+=pitchY,row++) {
      let col=0;const off=(row%2)*pitchX*.41;
      for(let xx=-radius+off;xx<=radius;xx+=pitchX,col++) {
        const bend=(old?3.8:1.5)*Math.sin(xx*.032+row*.8), tx=xx+(rng()-.5)*4,ty=yy+bend+(rng()-.5)*3,pt=mapped(tx,ty);
        if(!hasPoint(shape,pt[0],pt[1]))continue;
        // 避免把装饰性背景屋排沿坊界裁成半栋。原有勘测房屋独立绘制。
        if(art&&(!hasPoint(shape,pt[0]-15,pt[1]-10)||!hasPoint(shape,pt[0]+15,pt[1]-10)||
          !hasPoint(shape,pt[0]-15,pt[1]+10)||!hasPoint(shape,pt[0]+15,pt[1]+10)))continue;
        const parcel=parcels.length>1?parcels.find(b=>pt[0]>=b.minX&&pt[0]<=b.maxX&&pt[1]>=b.minY&&pt[1]<=b.maxY):null;
        const bearing=parcel&&borough&&borough!=='grid-capital'?parcel.bearing:angle;
        const lane=group(ink,{transform:'translate('+pt[0].toFixed(1)+' '+pt[1].toFixed(1)+') rotate('+(bearing+(old?12:5)*Math.sin(row*.7+col)*rng()).toFixed(1)+')'});
        const stamp={'forum-city':'forum-block-','harbour-city':'harbour-block-','terrace-city':'terrace-block-','canal-city':'canal-block-'}[borough];
        if(stamp && (!port || borough==='harbour-city'||borough==='canal-city')){use(lane,stamp+Math.floor(rng()*3),0,0,.93+rng()*.14);}
        else if(port) {use(lane,'hall',-9,-5,1.25);use(lane,'hall',5,4,.65);}
        else if(paint[1]==='house'||id==='city-body'){use(lane,'row-'+Math.floor(rng()*6),0,0,old?.85:.96);}
        else {
          use(lane,paint[1],-15,-7,.90+rng()*.25);use(lane,paint[1],-2,-7,.84+rng()*.26);
          use(lane,rng()<.5?'yard':'hall',-10,3,.72+rng()*.18);if(rng()>.58)use(lane,'crown',10,6,.83);

        }
      }
    }
  }
  function dressRiver(node,id,shape) {
    const b=dim(shape);const ink=clipped(node,shape,id+'-water');const rng=randomizer(id),s=id==='sacred-lake'?.42:1;
    const count=Math.min(230,Math.round(b.width*b.height/(370*s*s)));
    for(let i=0;i<count;i++){const x=b.x+rng()*b.width,y=b.y+rng()*b.height;if(!hasPoint(shape,x,y))continue;const len=(3+12*rng())*s;path(ink,'M'+x.toFixed(1)+' '+y.toFixed(1)+'q'+(len*.7).toFixed(1)+' '+(-s*.7).toFixed(1)+' '+len.toFixed(1)+' '+(s*.1).toFixed(1),null,'water-light',s*.51,{opacity:'.83'});}
  }
  function riverTraffic(node,shape) {
    const rng=randomizer('south-quays'),ink=clipped(node,shape,'quay-traffic');
    for(const center of [[392,961],[855,1017],[939,1042],[617,1012]]){
      let count=0;for(let i=0;i<110&&count<6;i++){
        const x=center[0]+(rng()-.5)*95,y=center[1]+(rng()-.5)*37;if(!hasPoint(shape,x,y))continue;
        use(ink,'boat',x,y,1.0+rng()*.73,70+rng()*48);count++;
      }
    }
  }
  function surveyRoofs(node,shape,id,cells) {
    const parts=shape.getAttribute('d').match(/M[^M]+/g)||[];
    if(parts.length!==cells.length)throw Error('赫罗恩建筑轮廓与图集索引数量不符 '+id);
    // 只替换原图的屋面与屋脊线，平台、钟楼、柱廊等仍在各自原来的层级。
    const hatching=node.nextElementSibling;
    if(hatching?.getAttribute('clip-path')==='url(#lrClip'+id+')')hatching.remove();
    const tiles=group(node);
    shape.after(tiles);
    parts.forEach((part,i)=>{
      const cell=cells[i];
      if(!cell)return;
      const coords=part.match(/-?[\d.]+/g).map(Number);
      function mask(outline,suffix=''){
        const key='lr-roof-'+id+'-'+i+suffix;
        element('path',{d:outline},element('clipPath',{id:key},defs));
        return group(tiles,{'clip-path':'url(#'+key+')'});
      }
      if(coords.length!==8){
        const xs=coords.filter((_,j)=>!(j%2)),ys=coords.filter((_,j)=>j%2);
        const x=Math.min(...xs),y=Math.min(...ys);
        stampRoof(mask(part),cell,x,y,Math.max(...xs)-x,Math.max(...ys)-y);
        return;
      }
      // 第一条边为屋脊方向。梯形地块沿与 Unity 相同的对角线拆成两个仿射三角形。
      function quad(target,[x,y,u,v,a,b,c,d]){
        stampRoof(target,cell,0,0,1,1,'matrix('+[u-x,v-y,c-x,d-y,x,y].join(' ')+')');
      }
      const [x,y,u,v,a,b,c,d]=coords;
      if(Math.hypot(x+a-u-c,y+b-v-d)<.03){quad(tiles,coords);return;}
      const corners=[[x,y],[u,v],[a,b],[c,d]];
      for(const missing of (u-x)*(d-y)>(v-y)*(c-x)?[1,3]:[0,2]){
        const triangle='M'+corners.filter((_,j)=>j!==missing).join(' ')+'Z';
        const fitted=corners.slice();
        fitted[missing]=[0,1].map(k=>corners[(missing+1)%4][k]+corners[(missing+3)%4][k]-corners[(missing+2)%4][k]);
        quad(mask(triangle,'-'+missing),fitted.flat());
      }
    });
    shape.setAttribute('visibility','hidden');
  }
  function planRoof(node,shape) {
    const d=shape.getAttribute('d');if(!d)return;
    for(const part of d.match(/M[^M]+/gi)||[]) {
      const n=(part.match(/[-+]?[\d]*\.?[\d]+/g)||[]).map(Number);
      if(n.length<8||n.length>20)continue;
      const p=[];for(let i=0;i+1<n.length;i+=2)p.push([n[i],n[i+1]]);
      const mid=(a,b)=>[(a[0]+b[0])/2,(a[1]+b[1])/2],n1=mid(p[0],p[3]),n2=mid(p[1],p[2]);
      const a=[n1[0]+(n2[0]-n1[0])*.14,n1[1]+(n2[1]-n1[1])*.14],b=[n2[0]+(n1[0]-n2[0])*.14,n2[1]+(n1[1]-n2[1])*.14];
      const xy=t=>t.map(x=>Number(x.toFixed(2))).join(' ');
      path(node,'M'+xy(a)+'L'+xy(b)+' '+xy(p[2])+' '+xy(p[3])+'Z','shadow',null,0,{opacity:'.20'});
      path(node,'M'+xy(p[0])+'L'+xy(a)+' '+xy(p[3])+'M'+xy(a)+'L'+xy(b)+' '+xy(p[1])+'M'+xy(b)+'L'+xy(p[2]),null,'masonry',.36);
    }
  }
  function foliage(node,id,shape) {
    const b=dim(shape),ink=clipped(node,shape,id+'-plants'),rng=randomizer(id);
    const formal=/palace|royal|noble|orchard/i.test(id);
    const spacing=formal?9.2:9.5;let row=0;
    for(let y=b.y+3;y<b.y+b.height;y+=spacing,row++)for(let x=b.x+3;x<b.x+b.width;x+=spacing){
      const xx=x+(formal?(row%2)*3:(rng()-.5)*7),yy=y+(formal?0:(rng()-.5)*7);
      if(!hasPoint(shape,xx,yy)||rng()<(formal?.32:.12))continue;use(ink,'crown',xx,yy,.77+rng()*.67);
    }
  }
  function rampart(node,id,shape){
    const length=shape.getTotalLength();if(length<45)return;
    const roof=id==='city-wall'||node.dataset.lrRole==='outer';
    const period=roof?48:38,count=Math.floor(length/period);if(!count)return;
    path(node,shape.getAttribute('d'),null,'paper',.78,{'stroke-dasharray':roof?'2.6 3.3':'1.4 2.8'});
    for(let i=0;i<count;i++){const p=shape.getPointAtLength((i+.45)*length/count);use(node,'tower',p.x,p.y,roof?1.25:.66);}
  }
  // Garden plots and wet meadows around the walls continue the kingdom's alluvial landscape.
  const body=map.get('city-body'),cityBoundary=body?.querySelector('path');
  if(cityBoundary) {
    const landscape=group(body.parentNode,{'data-lr-landscape':''});
    body.parentNode.insertBefore(landscape,body.parentNode.firstElementChild);
    const rng=randomizer('alluvial-farms'),occupied=Array.from(map.values()).filter(n=>n.dataset.lrKind==='district').map(n=>n.querySelector('path')).filter(Boolean);
    let drawn=0;for(let i=0;i<1250&&drawn<210;i++){
      const x=-790+rng()*2790,y=-340+rng()*1770,w=12+rng()*55,h=6+rng()*21;
      const reach=Math.min(Math.abs(x-17),Math.abs(x-1190),Math.abs(y+22),Math.abs(y-807));
      if(reach>298||hasPoint(cityBoundary,x,y)||occupied.some(n=>hasPoint(n,x,y)))continue;
      const river=910+x*.155;if(Math.abs(y-river)<48||Math.abs((x-936)-(y-1058)*1.38)<53&&y>975)continue;
      if(x>115&&x<1040&&y>812&&y<river+65&&rng()<.7)continue;
      const field=group(landscape,{transform:'translate('+x.toFixed(1)+' '+y.toFixed(1)+') rotate('+(-19+28*Math.sin(x*.006)+rng()*9).toFixed(1)+')',opacity:(.35+rng()*.28).toFixed(2)});
      path(field,'M0 2L'+(w*.46).toFixed(1)+' 0 '+w.toFixed(1)+' 1l-2 '+h.toFixed(1)+'-'.concat((w*.54).toFixed(1),' 1-',(w*.46-2).toFixed(1),' -2Z'),i%4?'crop':'field','field-edge',.55);
      for(let j=2;j<h-1;j+=3.5)path(field,'M1 '+(j+1).toFixed(1)+'q'+(w*.5).toFixed(1)+' -2 '+(w-3).toFixed(1)+' 0',null,'field-edge',.5);
      if(i%5===0){for(let t=0;t<4;t++)use(field,'crown',w*(t+1)/5,h+1.4+(t%2),.8+rng()*.4);}
      drawn++;
    }
  }
  const boroughNodes=Array.from(map.values()).filter(n=>n.dataset.lrKind==='borough');
  for(const [id,node] of map) {
    const shape=node.querySelector('path'),kind=node.dataset.lrKind||'',role=node.dataset.lrRole||'';
    const cells=art?.imperial?.[id];
    if(!shape&&kind==='gate'&&cells){
      const r=node.querySelector('rect');
      if(r){
        stampRoof(node,cells[0],...['x','y','width','height'].map(k=>r.getAttribute(k)));
        r.remove();
      }
    }
    if(!shape)continue;
    if(kind==='district'||(kind==='city'&&!boroughNodes.length))drawWard(node,id,shape);
    if(role==='ceremonial'){shape.setAttribute('fill',color(id==='northern-palace-enclosure'?'imperial-ground':'office-ground'));shape.setAttribute('stroke',color('wall-red'));shape.setAttribute('stroke-width','2.2');}
    if(kind==='borough') {
      const key=id==='grid-capital'?'row-1':{'forum-city':'forum-block-1','harbour-city':'harbour-block-0','terrace-city':'terrace-block-2','canal-city':'canal-block-1'}[id];
      if(key){
        const civic=id==='forum-city',bay=id==='harbour-city',east=id==='canal-city',north=id==='terrace-city';
        const width=east?125:154,height=north?123:112;
        const pat=element('pattern',{id:'lr-borough-'+id,width,height,patternUnits:'userSpaceOnUse',patternTransform:'rotate('+({'grid-capital':0,'forum-city':-17,'harbour-city':-27,'terrace-city':-5,'canal-city':18}[id])+')'},defs);
        const rng=randomizer(id+'-background');
        for(let row=0;row<4;row++)for(let col=0;col<5;col++){
          const x=width*(col+.48)/5+(rng()-.5)*5, y=height*(row+.5)/4+(rng()-.5)*5;
          const place=group(pat,{transform:'translate('+x.toFixed(2)+' '+y.toFixed(2)+') rotate('+((civic?15:bay?12:3)*(rng()-.5)).toFixed(2)+')'});
          if((row===0&&col===3||col===0&&row===2)&&!east){use(place,'crown',-4,1,1.5);use(place,'crown',4,-2,1.3);}
          else {use(place,key.replace(/\d$/,String(Math.floor(rng()*3))),0,0,.81+rng()*.22);if(east&&row%2===0)use(place,'shop',-6,5,.58);}
        }
        const lanes=north?['M0 56H154','M95 0V123']:east?['M0 30q40 -4 71 2T125 35','M50 0q-3 40 8 76l-2 36']:bay?['M-3 24q51 9 86 1t73 6','M46 0l8 39 -9 39 14 33']:civic?['M-2 12L36 32 72 38 98 72l58 6','M35 -5l8 27 -8 62 12 28']:['M0 54H154','M83 0V112'];
        for(const lane of lanes){path(pat,lane,null,'line',2.7,{opacity:'.6'});path(pat,lane,null,'paper',2.2);}
        path(node,shape.getAttribute('d'),'none',null,0,{fill:'url(#lr-borough-'+id+')',opacity:'.76'});
      }
    }
    if(kind==='lake'||kind==='river')dressRiver(node,id,shape);
    if(['great-front-avenue','front-court-avenue','palace-centerway'].includes(id)){
      const length=shape.getTotalLength(),avenue=node.querySelectorAll('path')[1];
      if(avenue)avenue.setAttribute('stroke',color('axis-paving'));
      if(id!=='palace-centerway')for(let pos=11;pos<length-6;pos+=11){const p=shape.getPointAtLength(pos);use(node,'crown',p.x-7.9,p.y,.6);use(node,'crown',p.x+7.9,p.y,.6);}
    }
    if(/^axial-hall-/.test(id)||id==='terrace-office-palace'){
      shape.setAttribute('fill',color('palace-tile'));shape.setAttribute('stroke',color('wall-red'));shape.setAttribute('stroke-width','1.15');
      const box=dim(shape),cx=box.x+box.width*.5,cy=box.y+box.height*.5;
      // A low stone platform, column line and downturned ridge make the central halls legible above their forecourts.
      const platform=element('rect',{x:box.x-1.5,y:box.y-.4,width:box.width+3,height:box.height+2.1,fill:color('stone'),stroke:color('masonry'),'stroke-width':'.5'},node);node.insertBefore(platform,shape);
      if(!cells?.[0]){
        path(node,'M'+(box.x-1.1)+' '+(box.y+.3)+'q2.5 .6 3.8 .1l'+(box.width-6.3)+' -.3q2.6 .2 3.8 -.8L'+(box.x+box.width-1)+' '+cy+'h-'+(box.width-2)+'Z','palace-tile','masonry',.43);
        path(node,'M'+(box.x+box.width*.15)+' '+cy+'h'+(box.width*.70),null,'wall-red',.8);
      }
      for(let x=box.x+2;x<box.x+box.width-1;x+=Math.max(2.7,box.width/9)){path(node,'M'+x+' '+(box.y+box.height)+'v1.4',null,'wall-red',.55);}
      for(let j=0;j<3;j++)path(node,'M'+(cx-box.width*.28-j*.6)+' '+(box.y+box.height+1.2+j*.65)+'h'+(box.width*.56+1.2*j),null,'masonry',.35);
    }
    if (/^(palace-ward-|gov-wing-)/.test(id)){
      const box=dim(shape),pad=.75,grounds=element('rect',{x:box.x-pad,y:box.y-pad,width:box.width+2*pad,height:box.height+2*pad,fill:color('office-ground'),stroke:color('wall-red'),'stroke-width':'.5'},node);
      node.insertBefore(grounds,shape);shape.setAttribute('fill',color(id.startsWith('gov-wing')?'slate':'palace-tile'));
      for (let j=0;j<3;j++){
        const x=box.x+(j+1)*box.width*.26,y=box.y+box.height*.51;
        if(!hasPoint(shape,x,y))use(node,'crown',x,y,.43);
      }
    }
    if (!cells?.[0]&&(id==='harbour-great-hall'||id==='harbour-drum')){
      const b=dim(shape),cx=b.x+b.width*.5,cy=b.y+b.height*.47,r=Math.min(b.width,b.height)*.32;
      ellipse(node,cx,cy,r,r*.82,'metal','masonry',.6);
      path(node,'M'+(cx-r)+' '+cy+'Q'+cx+' '+(cy-r*1.4)+' '+(cx+r)+' '+cy+'Q'+cx+' '+(cy+r*.38)+' '+(cx-r)+' '+cy+'Z','slate','masonry',.45);
      ellipse(node,cx,cy-r*.2,r*.2,r*.13,'gold','masonry',.32);
    }
    if(id==='forum-bath-pool'){shape.setAttribute('fill',color('water'));shape.setAttribute('stroke',color('water-ink'));}
    if(id==='forum-basilica')shape.setAttribute('fill',color('brick'));
    if(id==='forum-square'){
      const b=dim(shape);for(let x=b.x+2.5;x<b.x+b.width-1;x+=3.4){ellipse(node,x,b.y+1.8,.66,.66,'paper','masonry',.26);ellipse(node,x,b.y+b.height-1.8,.66,.66,'paper','masonry',.26);}
    }
    if (role==='pool')shape.setAttribute('fill',color('water'));
    if(kind==='pond'||kind==='well'){
      shape.setAttribute('fill',color('water'));shape.setAttribute('stroke',color('water-ink'));
    }
    if(role==='park'&&kind==='district')foliage(node,id,shape);
    if(!cells?.[0]&&role==='church'&&kind==='building'&&id.startsWith('church-')){
      const b=dim(shape),mark=group(node,{transform:'translate('+(b.x+b.width*.5)+' '+(b.y+b.height*.53)+') scale('+Math.min(b.width/24,b.height/14).toFixed(4)+')'});
      use(mark,'temple-'+id.slice(7),0,0);
    }
    if(!cells?.[0]&&((role==='arena'&&id==='great-arena')||id==='harbour-track')){node.querySelectorAll('g').forEach(g=>g.remove());
      const b=dim(shape),cx=b.x+b.width*.5,cy=b.y+b.height*.5;
      shape.setAttribute('fill',color('facade'));
      const d=shape.getAttribute('d');
      for(let n=0;n<4;n++){
        const sc=1-.039*n;
        path(node,d,null,n%2?'masonry':'brick',.75,{transform:'translate('+cx+' '+cy+') scale('+sc+' '+(1-.068*n)+') translate('+(-cx)+' '+(-cy)+')'});
      }
      const count=Math.round(shape.getTotalLength()/3.7);
      for(let i=0;i<count;i++){const q=shape.getPointAtLength(i*shape.getTotalLength()/count),x=cx+(q.x-cx)*.93,y=cy+(q.y-cy)*.83;
        path(node,'M'+q.x.toFixed(1)+' '+q.y.toFixed(1)+'L'+x.toFixed(1)+' '+y.toFixed(1),null,'masonry',.4);}
    }
    if(role==='arenaFloor'){node.querySelectorAll('g').forEach(g=>g.remove());shape.setAttribute('fill',color('arena-floor'));const b=dim(shape);path(node,'M'+(b.x+b.width*.2)+' '+(b.y+b.height*.5)+'l'+b.width*.6+' 0',null,'arena-mark',.55);}
    if(!cells?.[0]&&role==='theatre'){node.querySelectorAll('g').forEach(g=>g.remove());
      const b=dim(shape),g=clipped(node,shape,id+'-theatre');
      shape.setAttribute('fill',color('stone'));
      for(let i=0;i<6;i++){
       const x=b.x+2+i*2.1,y=b.y+b.height*.67,r=b.width-4-i*3.9;
       path(g,'M'+x+' '+y+'q'+(r*.50)+' '+(-r*.95)+' '+r+' '+(-r*.05),null,i%2?'masonry':'brick',.8);
      }
    }
    if(id==='main-water')riverTraffic(node,shape);
    if(kind==='wall'){if(id==='palace-enclosure-wall'||id==='office-enclosure-wall'){shape.setAttribute('stroke',color('wall-red'));shape.setAttribute('stroke-width','3.85');}rampart(node,id,shape);}
    if(kind==='garden'&&!/low|garden$/.test(id))foliage(node,id,shape);
    if(cells?.some(Boolean))surveyRoofs(node,shape,id,cells);
    else if(kind==='building'&&role==='roofRows')planRoof(node,shape);
  }
  function temple(into,school) {
    const form={frost:'spires',metal:'towers',shadow:'arcade',light:'lantern',death:'arcade',fire:'lantern',corrosion:'towers',life:'domes'}[school]||'spires';
    const shade={frost:'slate',metal:'metal',shadow:'violet',light:'gold',death:'slate',fire:'brick',corrosion:'metal',life:'leaf-dark'}[school]||'slate';
    path(into,'M-14 2l5-3 2 1 10-6 4 1 4-2 3 2 2 5-10 7-9 1-6-4-5 1Z','facade','masonry',.72);
    path(into,'M-12 0l7-4 4 2 9-6 5 2 2 5-12 8-8-1-6-4Z',shade,'masonry',.72);
    path(into,'M-10-.5l9 2L10-6M-.9 1.4l2.8 5.2M-3 6l.2 2.7M1 7.1v2m3-3.2v2.4m3-4.2v2.5',null,'masonry',.65);
    function steeple(x,y,height,spire) {
      path(into,'M'+(x-2.5)+' '+y+'v-'+height+'l2.8-1.3 2.8 1.1v'+height+'l-2.7 1.3Z','facade','masonry',.7);
      path(into,'M'+(x-3.5)+' '+(y-height)+'l3.2-'+(spire?8:2.9)+' 3.6 '+(spire?7.5:2.7)+'-3 1.3Z',shade,'masonry',.64);
      path(into,'M'+x+' '+(y-height+1)+'v2.2',null,'masonry',.6);
    }
    if(form==='lantern'||form==='domes') {
      ellipse(into,2,-5.3,4.2,1.7,'gold','masonry',.6);
      path(into,'M-2.5-5.4Q-2-9 1.8-10.7Q6.8-9.1 6.4-6.1L3-4.4Z',shade,'masonry',.65);path(into,'M2-10.5v-2.3',null,'masonry',.7);
      if(form==='lantern')steeple(-7.6,1,3,false);
    } else if(form==='towers'){steeple(-8,1,5,false);steeple(8,-3,6,false);}
    else if(form==='spires'){steeple(-7.1,1.7,5.3,true);steeple(4,-5.4,3.8,true);}
    else {for(let i=0;i<4;i++)path(into,'M'+(-5+i*2.8)+' '+(5-i*.95)+'v-1.3q.9-1.7 1.7-.5v1.5',null,'masonry',.6);}
  }
  ['frost','metal','shadow','light','death','fire','corrosion','life'].forEach(s=>design('temple-'+s,g=>temple(g,s)));
  design('theatre',g=>{
    path(g,'M-14 3Q-7-13 8-10l7 9L0 10Z','brick','masonry',.75);
    path(g,'M-10 2Q-3-7 6-7m-12 11Q-1-3 9-4m-11 10Q3 1 10 0',null,'paper',1.05);
    path(g,'M-9 6L1 9 13 2 13 5 2 12-10 8Z','facade','masonry',.6);
    path(g,'M-8 7l5-2 5 2-2 1Z','slate','masonry',.5);
  });
  design('arena',g=>{
    path(g,'M-18 0C-21-4-15-8-9-9L9-12C19-14 23-10 22-5C21-2 17 1 12 3L-7 8C-14 9-18 5-18 0Z','facade','masonry',.8);
    path(g,'M-18-1C-20-5-16-9-10-11l18-4c9-2 16 2 14 7-1 3-5 6-11 8L-6 5C-13 7-18 3-18-1Z','brick','masonry',.73);
    path(g,'M-12-1q-2-3 5-5l16-4q8-2 8 1 .1 2.2-6 4L-5-.2Q-11 1.7-12-1Z','garden-ground','masonry',.65);
    path(g,'M-14.6-1.4q-1-4 7-6.4l16.2-4.1q9-2.3 10.5 2.6',null,'paper',.7);
    for(let i=0;i<7;i++)path(g,'M'+(-9+i*4)+' '+(5.4-i*.86)+'v-1.3q.9-2 1.7-.6v1.5',null,'masonry',.45);
  });
  design('courtyard-palace',g=>{
    path(g,'M-18 4l25-12 14 5-25 15Z','garden-ground','masonry',.64);
    pitchedRoof(g,-13,0,10,4,'palace-top');pitchedRoof(g,-6,-5.5,17,6,'palace-top');pitchedRoof(g,5,.2,9,4.1,'palace-top');
    path(g,'M-9 1l4-1.8 3 1.4L-6 3Z','paper','masonry',.45);path(g,'M-5.5-6l6-3.8 9 3.2 1.8 1.7-10-2.6Z','gold','masonry',.55);
  });
  design('estate',g=>{use(g,'crown',-10,-4,1.4);use(g,'crown',10,-6.4,1.25);pitchedRoof(g,-10,-.4,14,5.5,'slate');pitchedRoof(g,3,3.3,7,4.2,'roof');});
  design('market-east',g=>{
    pitchedRoof(g,-14,-4,15,5,'slate');pitchedRoof(g,3,-7,13,5,'brick');
    for(let i=0;i<4;i++){const x=-10+i*5,y=3-i*.6;path(g,'M'+x+' '+y+'l3.9-.5 1.5 2.8-4.9.4Z',i%2?'awning':'gold','masonry',.5);}
  });
  design('market-west',g=>{pitchedRoof(g,-11,-5,21,6,'brick');pitchedRoof(g,-13,3,14,4.6,'roof');use(g,'granary',9,3,.97);use(g,'granary',12,-1.9,.81);});
  design('quay',g=>{pitchedRoof(g,-9,-4,17,5,'slate');path(g,'M-14 5l27-3 .8 2.5-27 3Z','roof','masonry',.45);use(g,'boat',2,7,.73,75);});
  design('gatehouse',g=>{path(g,'M-6-.6l11-1.2.2 7-2.5.5-.4-2q-.8-2.6-2.7 0l-.1 2.6-4.4.5Z','facade','masonry',.7);pitchedRoof(g,-7,-4,13.2,4.4,'slate');use(g,'tower',-6.5,0,.74);use(g,'tower',6,-1,.74);});
  design('forum-portico',g=>{
    path(g,'M-16 6l22-7 9 4-22 8Z','stone','masonry',.64);
    path(g,'M-13 1l15-7 10 3-14 8Z','brick','masonry',.64);
    path(g,'M-13 1l4-5 7-.8 4 1.4-12 6.1Z','facade','masonry',.65);
    for(let i=0;i<6;i++){const x=-10+i*3.5,y=1.3-i*1.51;path(g,'M'+x+' '+y+'v4.5',null,'masonry',1.45);path(g,'M'+(x+.16)+' '+y+'v4.25',null,'paper',.53);}
    path(g,'M-13 7l18-8m-18.4 9.2l19-8.3',null,'masonry',.5);
  });
  design('harbour-dome',g=>{
    path(g,'M-14 2l15-7 13 3-.1 6-15 7-12.7-3Z','facade','masonry',.68);
    path(g,'M-14 2l15-6 13 2-15 7Z','slate','masonry',.68);
    ellipse(g,-1,-2.2,6.2,2.35,'facade','masonry',.58);
    path(g,'M-7 -3q.4-6.7 6.2-10.3Q5.1-9.9 5.8-4.3Q1-.7-7-3Z','metal','masonry',.72);
    path(g,'M-1-13.1v-2.6m-3 12q0-5.5 3-9M-8 5v2m4-3.1v2m8-5v2m2-3v2',null,'masonry',.63);
    pitchedRoof(g,-16,1,6,4,'brick');
  });
  design('terrace-gate',g=>{
    path(g,'M-16 6l16-6 16 4-15 8Z','stone','masonry',.7);
    path(g,'M-9-.5l12-4 9 2v7l-11 5-10-3Z','facade','masonry',.7);
    path(g,'M-13-.5q4 .1 6-3.4l7-4 9 2q2.8 3.3 7 3.2l-13 6Z','slate','masonry',.75);
    path(g,'M-5-5.4v-3.5l8-2 4 1.3V-6Z','facade','masonry',.56);
    path(g,'M-9-7.6q4-.5 6-3.6l4.8-2.2 5.5 1q2.3 2.4 6.1 2.6L1-5.6Z','metal','masonry',.67);
    path(g,'M-1.5 7.1v-3.7q1.8-3.5 3.7-1.7v3.6',null,'masonry',1.2);
  });
  design('canal-bridge',g=>{
    path(g,'M-18 7q14-14 30-12l4 2.4Q-.5-3-13.5 11Z','roof','masonry',.75);
    path(g,'M-14.2 9.7Q1.4-5 16-2.4v4.2Q7.6-.6 3.5 2.4q-1.6 4-3 3.9Q-1.8 4-5 7q-3 4.1-5 5.3l-4.3-.8Z','facade','masonry',.63);
    for(let i=0;i<5;i++){const x=-13+i*5,y=3-i*2.2;pitchedRoof(g,x-1.5,y-3.2,4.4,2.4,i%2?'brick':'slate');}
    path(g,'M-14 14q9-2 14-5m4-1.5 7-2.8',null,'water-ink',.6);
  });
  function specialFor(id,kind,role){
    const civic={'forum-square':'forum-portico','harbour-great-hall':'harbour-dome','terrace-office-palace':'terrace-gate','canal-fair-bridge':'canal-bridge','axial-hall-1':'courtyard-palace'}[id];
    if(civic)return civic;
    const church=id.match(/^church-(frost|metal|shadow|light|death|fire|corrosion|life)(?:-hall)?$/);
    if(church)return 'temple-'+church[1];
    if(id==='great-arena')return 'arena';
    if(/theatre|theater/.test(id)&&!/road|quarter|court|plaza/.test(id))return 'theatre';
    if(id==='music-yard')return 'theatre';
    if(id==='palace')return 'courtyard-palace';
    if(id==='west-market'||id==='east-market')return id==='west-market'?'market-west':'market-east';
    if(id==='royal-residences'||id==='noble-estates')return 'estate';
    if(['grain-port','east-port','west-landing','east-landing'].includes(id))return 'quay';
    if(/^(north|east|south|west)-gate$/.test(id)||id==='official-frontgate'||id==='palatial-frontgate'||id==='ceremonial-landgate')return 'gatehouse';
    return '';
  }
  const overlay=group(parent,{'data-icon-layer':'','pointer-events':'none'});const stamps=[];
  const routes=group(overlay,{'data-borough-routes':'','pointer-events':'none'});
  for (const node of map.values()) {
    if(node.dataset.lrRoute!=='1')continue;
    const trace=node.querySelector('path'); if(!trace)continue;
    const d=trace.getAttribute('d');
    path(routes,d,null,'paper',6.7,{opacity:'.9'});
    path(routes,d,null,'old-boundary',3.1,{'stroke-dasharray':'12 3',opacity:'.95'});
  }
  for(const [id,node] of map){
    const kind=node.dataset.lrKind,role=node.dataset.lrRole||'',designKey=specialFor(id,kind,role);
    if(!designKey)continue;
    let xy=node.dataset.lrPoint?.split(',').map(Number);if(!xy){const b=dim(node);xy=[b.x+b.width/2,b.y+b.height/2];}
    const icon=group(overlay,{'transform':'translate('+xy[0]+' '+xy[1]+')'});
    const mark=use(icon,designKey,0,0,1);stamps.push({mark,designKey,container:icon});
  }
  const borders=element('g',{'data-borough-borders':'','pointer-events':'none'},overlay);
  for(const node of boroughNodes){const shape=node.querySelector('path');if(!shape)continue;
    const edge=path(borders,shape.getAttribute('d'),null,'borough-ink',2.8,{'data-lr-borough':node.dataset.lrShape,'stroke-dasharray':'11 5',opacity:'.88'});
    edge.setAttribute('fill','none');
  }
  return function scaleLandmarks(pxPerUnit,frameWidth) {
    const pixelSize=frameWidth<440?.47:.72;
    borders.style.opacity=String(Math.min(1,.95/Math.max(.2,pxPerUnit))); 
    for(const {mark,designKey,container} of stamps){
      // Overview symbols use a cartographic minimum size. At close range only measured plans remain.
      const symbolScale=pixelSize/Math.max(.08,pxPerUnit);
      const peak=designKey==='arena'?.93:1,opacity=Math.max(0,Math.min(1,(1.45-pxPerUnit)/.5));
      container.setAttribute('opacity',String(opacity));mark.setAttribute('transform','scale('+(symbolScale*peak).toFixed(3)+')');
    }
  };
}
