// 九国随身地图共用地表。与独立研究图分开，避免再在院地上重复散布旧的建筑花纹。
const streetTiles=new Map();
function streetPattern(k,page,angle=0){
 const pitch=buildingArt.pitches[k]*page.unit;
 const key=[k,pitch,angle].join('-');
 if(!streetTiles.has(key)){
  const id='street-paper-'+streetTiles.size;
  const p=sEl('pattern',{id,patternUnits:'userSpaceOnUse',width:pitch,height:pitch,
   viewBox:'0 0 128 128',patternTransform:'rotate('+angle+')'},base.querySelector('defs'));
  sEl('use',{href:'#street-tile-'+k},p);
  streetTiles.set(key,'url(#'+id+')');
 }
 return streetTiles.get(key);
}
function layBlocks(parent,page){
 const list=page.blocks;
 const group=sEl('g',{transform:'rotate('+page.angle+') translate('+page.x+' '+page.y+') scale('+page.unit+')'},parent);
 let x=0,y=0;
 for(let i=0;i<list.length;i+=5){
  x+=list[i];y+=list[i+1];
  const [w,h]=buildingArt.sizes[list[i+3]];
  stampRoof(group,list[i+2],-w/2,-h/2,w,h,'translate('+x/2+' '+y/2+') rotate('+list[i+4]+')');
 }
}
function layRoads(layers,page){
 const edge=[],paved=[],crossings=[];
 for(const [k,width,...pts] of page.roads){
  const d='M'+pts.join(' '),angle=k===8?Math.round(Math.atan2(pts.at(-1)-pts[1],pts.at(-2)-pts[0])*180/Math.PI):0;
  const ink={d,fill:'none','stroke-linecap':'round','stroke-linejoin':'round'};
  (k===8?crossings:edge).push([layers[k],{...ink,stroke:k===8?'#7c5a42':'#99785a','stroke-width':width*1.08}]);
  (k===8?crossings:paved).push([layers[k],{...ink,stroke:streetPattern(k,page,angle),'stroke-width':width*.94}]);
 }
 for(const [parent,attrs] of [...edge,...paved,...crossings])sEl('path',attrs,parent);
}
function dressLakeStreets(pilot){
 const page=buildingArt.lohi;
 const wards=pilot.querySelector('[data-blue-lod="wards"]');
 for(const p of pilot.querySelectorAll('[data-blue-lod="wards"] path')){
  const k=p.classList.contains('garden')?1:p.classList.contains('square')?4:2;
  p.style.fill=streetPattern(k,page,-36.87);
  p.style.fillOpacity=1;p.style.stroke='#8a725838';p.style.strokeWidth='.35';
 }
 const fills=[];
 for(const el of pilot.querySelectorAll('use.lane-edge,use.lane-fill')){
  const k=el.getAttribute('href').includes('main12')?6:7;
  const fill=el.classList.contains('lane-fill');
  el.style.stroke=fill?streetPattern(k,page,-36.87):'#9b8266';
  if(fill)fills.push(el);
  else el.style.strokeWidth=(Number(el.getAttribute('stroke-width'))-1.55)*1.075;
 }
 const streets=wards.parentNode;
 const finish=sEl('g',{'data-blue-lod':'lanes','stroke-linejoin':'round','stroke-linecap':'round',fill:'none'},streets);
 for(const el of fills)finish.append(el.cloneNode(false));
 // 保留朝圣石阶与山路。城内路线由铺地本身表达。
 for(const line of pilot.querySelectorAll('[data-blue-lod="itinerary"],.route-over,[data-blue-lod="paving"]'))line.remove();
 const blocks=sEl('g',{'data-blue-lod':'roofs'},streets);
 layBlocks(blocks,page);
}
function drawImperialSurvey(parent,map,surveyRoofs){
 const local=parent.querySelector('[data-lr-local]'),page=buildingArt.capital;
 for(const [id,node] of map){
  const k=node.dataset.lrKind;
  if(['road','street','bridge','footpath'].includes(k)){
   node.replaceChildren();continue;
  }
  const paper=buildingArt.grounds[id],cells=buildingArt.imperial[id];
  const shape=node.querySelector('path');
  if(cells&&shape)surveyRoofs(node,shape,id,cells);
  else if(cells&&k==='gate'){
   const r=node.querySelector('rect');
   if(r){stampRoof(node,cells[0],...['x','y','width','height'].map(key=>r.getAttribute(key)));r.remove();}
  }else if(paper&&shape){
   shape.setAttribute('fill',streetPattern(paper,page));
   shape.setAttribute('stroke','#86654e55');shape.setAttribute('stroke-width','.42');
  }
 }
 const before=local.querySelector('[data-lr-kind="building"]');
 const stage=(key,kind)=>{
  const g=sEl('g',{'data-lr-kind':kind,'data-lr-shape':key},local);local.insertBefore(g,before);return g;
 };
 const roads=stage('paper-road','road');
 layRoads({6:roads,7:roads,8:stage('paper-bridge','bridge')},page);
 layBlocks(stage('paper-blocks','building'),page);
 sEl('g',{'data-icon-layer':''},parent);
 return ()=>{};
}
