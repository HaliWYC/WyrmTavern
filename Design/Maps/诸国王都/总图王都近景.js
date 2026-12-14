/* 城区与远郊均以地理底稿中的城点为锚，北向与九国底图相同。 */
const seatPlans=JSON.parse(await inflateMap('__SEAT_PLANS__'));
const seatsByPlace=new Map(), seatsByFeature=new Map(), cityLayers=new Map();
const visibleSeatPlans=[];
let selectedCityFeature='';
for(const p of seatPlans){
 const kingdom=geo.kingdoms.find(k=>k.name===p.realm);
 const [left,top]=seatPoint(p,[0,0]);
 p.frame={left,top,right:left+1000*p.worldScale,bottom:top+660*p.worldScale};
 p.maxZoom=seatZoom(p)*(p.styleKey?Math.max(6,Math.min(32,p.kmWidth/.65)):6);
 p.cityPlace='c:'+kingdom.key+':'+p.oldLabel;
 seatsByPlace.set(p.cityPlace,p);
 const head=p.sites.findIndex(s=>s.seat);
 if(head>=0)seatsByPlace.set('s:'+kingdom.key,p);
 p.head=head;
 p.features=[...p.wards.map((w,i)=>({id:'ward'+i,pt:w.label,name:w.name,note:w.note,ward:true})),
             ...p.sites.map((s,i)=>({id:'site'+i,pt:[s.x,s.y],name:s.name,note:s.note,seat:s.seat,featured:s.featured||s.kind==='palace'})),
             ...vacantCityPlots(p).map(s=>({id:'plot-'+s.id,pt:s.label,name:s.name,note:s.note,plot:true})),
             ...(p.mapLabels||[]).map(l=>({id:'map-'+l.id,pt:l.label,name:l.name,note:l.note,landmark:l.kind}))];
 for(const f of p.features){ f.id='seat:'+p.cityId+':'+f.id;seatsByFeature.set(f.id,{p,f}); }
}
function seatPoint(p,xy){return xy.map((n,i)=>p.worldPoint[i]+(n-p.anchor[i])*p.worldScale);}
function seatZoom(p){return Math.min(W/1000,H/660)/p.worldScale;}
function seatView(p,feature,factor=1){
 const [x,y,w,h]=p.focusBox||[0,0,1000,660];
 const xy=seatPoint(p,feature?feature.pt:[x+w/2,y+h/2]);
 const z=feature?seatZoom(p)*factor*(p.styleKey?Math.max(1,p.kmWidth/5):1):Math.min(W/w,H/h)/p.worldScale;
 return {cx:xy[0],cy:xy[1],z};
}
function seatMaxAt(x,y){
 let max=0;
 for(const p of seatPlans){
  const f=p.frame;
  const dx=Math.max(0,f.left-x,x-f.right),dy=Math.max(0,f.top-y,y-f.bottom);
  const off=Math.max(dx,dy*W/H);
  max=Math.max(max,off?Math.min(p.maxZoom,W/(1.6*off)):p.maxZoom);
 }
 return max;
}
function seatSpan(p){return 1000*p.worldScale*worldPixels();}
function seatLabelOpacity(p,f){return seatLabelInk(seatSpan(p),f);}
function drawSeatAt(v){
 visibleSeatPlans.length=0;
 const right=v.x+v.w,bottom=v.y+v.h;
 for(const p of seatPlans){
  const f=p.frame,span=seatSpan(p);
  // 山脚和林缘会越过独立城图的纸边。
  const edge=150*p.worldScale;
  const visible=span>7&&f.right+edge>v.x&&f.bottom+edge>v.y&&f.left-edge<right&&f.top-edge<bottom;
  let layer=cityLayers.get(p);
  if(!visible){
   if(layer&&layer.visible){layer.group.setAttribute('display','none');layer.visible=false;}
   continue;
  }
  if(!layer){
   const group=sEl('g',{'data-royal-plan':p.realm,'data-city-plan':p.cityId,'pointer-events':'none',
     transform:'translate('+f.left+' '+f.top+') scale('+p.worldScale+')',opacity:1},base);
   const plate=sEl('svg',{width:1000,height:660,viewBox:'0 0 1000 660',overflow:'visible'},group);
   const outline=drawSeatOutline(plate,p);
   layer={group,plate,outline,detail:null,visible:true};cityLayers.set(p,layer);
  }else if(!layer.visible){layer.group.setAttribute('display','inline');layer.visible=true;}
  // 远处的城只需一个真实轮廓；第一次能分辨主街时才建立详细图层。
  if(span>seatInkRanges.arteries[0]&&!layer.detail){
   layer.detail=sEl('g',{'data-seat-detail':''},layer.plate);
   drawRoyalSeat(layer.detail,p,'world-'+p.cityId,true);
  }
  setSeatInkScale(layer.group,span);
  if(span<=125)continue;
  visibleSeatPlans.push(p);
 }
}
function openSeatFeature(id){
 const entry=seatsByFeature.get(id);if(!entry)return;
 const {p,f}=entry;
 openPlace(places.get(p.cityPlace),false);
 selectedCityFeature=id;
 fly(seatView(p,f,f.ward?2.25:3.5));detail();schedule();queueSave();
}
function seatHit(world){
 for(const [p,layer] of cityLayers){
  if(!layer.visible)continue;
  const f=p.frame;
  if(world[0]<f.left||world[0]>f.right||world[1]<f.top||world[1]>f.bottom)continue;
  const [x,y]=world.map((v,i)=>(v-p.worldPoint[i])/p.worldScale+p.anchor[i]);
  const span=seatSpan(p),xy=new DOMPoint(x,y),detail=layer.detail;
  if(span<=125){
   if(layer.outline.isPointInFill(xy)||layer.outline.isPointInStroke(xy))return p.cityPlace;
   continue;
  }
  for(let i=0;i<p.sites.length;i++){
   const s=p.sites[i],feature=p.features[p.wards.length+i];
   const range=s.seat||feature.featured?seatInkRanges.landmarks:seatInkRanges.buildings;
   if(zoomFade(span,...range)<.35)continue;
   const a=(s.angle||0)*Math.PI/180,dx=x-s.x,dy=y-s.y;
   if(Math.abs(dx*Math.cos(a)+dy*Math.sin(a))<=s.w*.5&&Math.abs(dy*Math.cos(a)-dx*Math.sin(a))<=s.h*.5)return feature.id;
  }
  if(zoomFade(span,...seatInkRanges.plots)>.35){
   for(const g of detail.querySelectorAll('[data-plot]'))if(g.firstElementChild.isPointInFill(xy))return 'seat:'+p.cityId+':plot-'+g.dataset.plot;
  }
  for(const g of detail.querySelectorAll('[data-ward]'))if(g.firstElementChild.isPointInFill(xy))return p.features[+g.dataset.ward].id;
 }
 return '';
}
