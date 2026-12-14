// 以舆图左上角为原点。同一批棱线、岸线和田界贯穿全景、城郊和近景。
// 不取相机状态或系统随机数。拖动、缩放、重新进菜单时地物仍在同一地点。
function buildTerrain({inputMeters,cover,ridges,zones,surfaces,towns,stair,fringe,iceLake}){
 const bands=[]
 const band=(start,end,opacity=1,fade=0,stop=0,above=false)=>{
   const b={start,end,opacity,fade,stop,above,icons:[],paths:[]}
   bands.push(b);return b
 }
 let seed=3141592
 const rnd=()=>((seed=(Math.imul(1664525,seed)+1013904223)>>>0)/4294967296)
 const rand=(lo,hi)=>lo+(hi-lo)*rnd()
 const pick=list=>list[Math.floor(rnd()*list.length)]
 const q=x=>Math.round(x*1e5)/1e5
 const stamp=(b,id,x,y,w,mirror=true)=>{
   if(x>=0&&x<=1000&&y>=0&&y<=680)b.icons.push([id,q(x),q(y),q(w*(mirror&&rnd()<.36?-1:1))])
 }
 const draw=(b,points,rgb,width,alpha,minPx=0,maxPx=0)=>{
   b.paths.push({rgb,width,alpha,closed:width===0,minPx,maxPx,points:points.map(q)})
 }
 const length=Math.hypot
 const wet=t=>'~=|*'.includes(t)
 const biome=(x,y)=>cover[Math.floor(y*.4)]?.[Math.floor(x*.4)]??'~'
 const samples=new Map()
 // 近城时，投点查询使用实际城图的水陆修形及街区遮挡图。越出城郊继续读取大地貌。
 for(const [id,x,y,r,n,pixels] of towns)samples.set(id,(u,v)=>{
    const i=Math.floor((u+r)*n/(2*r)),j=Math.floor((v+r)*n/(2*r))
    return (i>=0&&j>=0&&i<n&&j<n)?pixels[j*n+i]:biome(x+u,y+v)
 })
 function distance(x,y,points){
   let d=Infinity
   for(let i=2;i<points.length;i+=2){
     const a=points[i-2],b=points[i-1],dx=points[i]-a,dy=points[i+1]-b
     const t=Math.min(1,Math.max(0,((x-a)*dx+(y-b)*dy)/(dx*dx+dy*dy||1)))
     d=Math.min(d,(x-a-dx*t)**2+(y-b-dy*t)**2)
   }
   return Math.sqrt(d)
 }
 // 地区层在河网之下，城郊层在街坊之下，石阶及石灯在原有道路之上。
 const slopes=[],woodlandRoads=new Map()
 /* 山系 */
 // 沿冰湖东岸的分水岭收向圣堂山肩。两条小支线顺谷口折回，止于原稿雪檐。
 paintRanges([
   [1,[862,30,866,42,864,52,861,58,859,66,856,71,853.5,74.6,850,78.2,847.32,80.1,845.75,82.04],.232],
   [1,[864,52,868,60,866,64,865,68,862.2,72.6,858,75,857,77,854,79,852,80.5,849,81.25,846,82.36],.131],
   [1,[862.2,72.6,860.4,76.7,858,79,854,81,851,81.75,849.1,81.99,846.31,82.89],.081]
 ])
 seed=3141592
 paintRanges(ridges)
 for(const layer of bands)layer.underWater=true
 const survey=band(8,28)
 /* 田野 */
 function axisOf(p){
   let x=0,y=0,xx=0,yy=0,xy=0
   for(let i=0;i<p.length;i+=2){
     const u=p[i]-p[0],v=p[i+1]-p[1]
     x+=u;y+=v;xx+=u*u;xy+=u*v;yy+=v*v
   }
   const n=p.length/2
   return .5*Math.atan2(2*(xy-x*y/n),xx-yy+(y*y-x*x)/n)
 }
 function localSeed(key){
   seed=Array.from(key).reduce((v,c)=>Math.imul(v^c.charCodeAt(0),16777619),2166136261)
 }
 const woodland=[],banks=[]
 function woods(p,climate,city){
   const {w,h}=frameOf(p,0)
   woodland.push([p,climate,city?Math.min(5.9,Math.max(w,h)):Math.max(6.1,w,h),city])
 }
 for(const [kind,p] of zones){
   localSeed(kind+p[0]+'/'+p[1])
   if(kind==='oak'||kind==='pine')woods(p,kind)
   else if(kind==='field')field(p,'central',axisOf(p),true)
   else landform(p,kind,'',axisOf(p),true)
 }
 const soil={ground:0xdac798,high:0xb0af76,rock:0xa48970,chalk:0xe1d2ac,
   wet:0x93ac79,field:0xceae68,sand:0xe6c17a,snow:0xe6edf0,lava:0xb66f51}
 const water={water:0x86adae,sea:0xa9baad,ice:0xc5d9d5}
 const foliage={central:'oak',crown:'snow',crags:'pine',gorge:'dry',tide:'willow',
    isles:'dry',mesa:'dry',lakes:'willow',green:'oak'}
 for(const [id,x,y] of towns){
   localSeed(id)
   const realm=id.split('-')[0],climate=foliage[realm]
   const world=pts=>pts.map((a,i)=>a+(i%2?y:x))
   // 保留原单城测绘的地块和港池。等高线通向岩壁，条田随冲积平原转向。
   for(const [kind,relative] of surfaces[id]||[]){
     const p=world(relative.map(a=>a/inputMeters))
     if(kind in water){banks.push([p,kind]);continue}
     if(kind!=='forest')draw(survey,p,realm==='crown'?0xcddad7:soil[kind],0,kind==='ground'?.88:.53)
     const angle=axisOf(p)
     if(kind==='forest')woods(p,climate,id)
     else if(kind==='field')field(p,realm,angle)
     else if(kind!=='ground')landform(p,kind==='lava'?'red':kind==='snow'?'ice':kind,realm,angle)
   }
   if(id==='crown-c2'){
     // 西坡避开冰湖和城墙，东坡松林顺雪舌向河谷展开，石阶上方留出通道。
     const swaths=[
       [2.18,-.35,2.79,-.82,3.15,-.71,3.62,-.86,4.45,-.61,4.92,-.64,5.73,-.37,6.42,-.62,7.48,-.27,8.47,-.4,9.6,.17,10.2,.81,8.61,.62,7.47,.84,6.38,.62,5.23,.85,4.6,.47,4,.6,3.79,.36,3.15,.42,2.7,.22,2.35,.15],
       [-3.42,3.14,-3.37,2.05,-2.8,1.68,-1.8,1.15,-1.46,1.22,-.56,1,-.09,1.34,.65,1.12,1.43,.85,2.53,.51,3.2,.64,4.23,.46,5.57,1.15,6.5,1.13,6.8,1.58,6.1,1.72,4.81,1.33,3.42,1.66,2.75,1.47,2.32,1.93,1.51,1.95,.92,2.46,.44,2.14,-.91,2.75,-1.34,2.65,-3.24,3.32,-3.37,3.23],
       [.12,-1.09,.21,-1.19,.31,-1.11,.34,-.98,.28,-.92,.29,-.79,.19,-.76,.14,-.85,.09,-.91],
       [.30,.16,.48,.079,.63,.068,.8,-.025,.98,.004,1.27,-.07,1.54,-.21,1.91,-.35,2.13,-.52,2.33,-.64,2.27,-.32,2.37,-.18,2.08,.04,1.64,.11,1.55,.21,1.34,.2,1.16,.33,.97,.29,.82,.46,.56,.35,.49,.28,.32,.26],
       [.26,.47,.41,.39,.56,.46,.83,.55,1.15,.4,1.36,.41,1.68,.19,2.05,.14,2.2,.26,2.42,.18,2.68,.25,2.51,.39,2.27,.43,2.11,.58,1.85,.72,1.53,.68,1.3,.93,1.06,.85,.68,1.04,.36,.85,.12,.76],
       [-2.24,.95,-1.66,.51,-1.29,.53,-1.11,.41,-.81,.55,-.66,.75,-.28,.8,-.11,1.13,-.52,1.31,-.73,1.25,-1.26,1.46,-1.48,1.39,-1.95,1.77,-2.54,1.5]
     ]
     for(const p of swaths)woods(world(p),'snow',id)
     continue
   }
   for(const [kind,relative] of fringe[id]){
     const p=world(relative),a=axisOf(p)
     if(kind==='field')field(p,realm,a)
     else if(kind==='forest')woods(p,climate,id)
     else landform(p,kind,realm,a)
   }
 }
 /* 雪山 */
 const [lohi,lx,ly]=towns.find(([id])=>id==='crown-c2')
 drawPass(lx,ly,samples.get(lohi))
 /* 林冠 */
 for(const [p,climate,scale,city] of woodland){
   localSeed(climate+p[0]+'/'+p[1])
   paintForest(p,climate,scale,city)
 }
 // 让水沿同一岸线覆盖坡脚，港池与外海的接缝处不补画封闭的岸线。
 const basins=band(8,28)
 for(const [p,kind] of banks)draw(basins,p,water[kind],0,1)
 // 蓝湖东岸原岸线旁的冰沿与裂纹。近看时湖面也由视口重绘，避免超大 SVG 在浏览器分块处断开。
 function paintIce(p){
   const ice=band(5,19),shelf=band(21,64),rime=band(94,213),frost=band(208,478)
   draw(ice,p,0xb7d1d2,0,1)
   localSeed('crown-c2/ice')
   for(let i=0;i<p.length;i+=2){
     const x=p[i],y=p[i+1],dx=p[(i+2)%p.length]-x,dy=p[(i+3)%p.length]-y
     const len=length(dx,dy),count=Math.ceil(len/.16)
     const point=(t,d)=>[x+t*dx-d*dy/len,y+t*dy+d*dx/len]
     const edge=[x,y],inside=[]
     for(let j=1;j<count;j++){
       const t=j/count,w=Math.sin(t*Math.PI)*Math.min(.14,len*.13)
       const d=w*(rand(.78,1.44)+.35*Math.sin(t*12))
       edge.push(...point(t,d))
       inside.push(...point(t,d*rand(1.38,1.89)))
       if(j%3===0&&d>.03){
         const line=[...point(t,d*.22),...point(t+.015/len,d*.72),...point(t+.009/len,d*.77),...point(t+rand(.034,.072)/len,d*1.63)]
         draw(rime,line,0x71979f,.004,.55,.46,1.8)
         draw(frost,line.map((v,k)=>v+(k%2?.002:-.001)),0xf5fff8,.002,.89,.45,1.5)
       }
     }
     edge.push(x+dx,y+dy)
     if(edge.length>4)draw(shelf,edge,0xe2eee8,0,.74)
     if(inside.length>4)draw(rime,inside,0xe6f3ee,.006,.71,.55,2.1)
   }
   draw(shelf,closedPath(p),0x668d95,.007,.87,.76,2.7)
 }
 paintIce(iceLake)
 const byway=band(33,74,.98),trail=band(112,200,.98)
 for(const [id,x,y,,,,streets] of towns){
   // 每座城的取样单独固定。改动一座城的轮廓不会重新排列其他城镇的林木。
   seed=Array.from(id).reduce((v,c)=>Math.imul(v^c.charCodeAt(0),16777619),2166136261)
   const mask=samples.get(id)
   const tracks=[]
   woodlandRoads.set(id,tracks)
   const toWorld=pts=>pts.map((v,i)=>v+(i%2?y:x))
   const clear=t=>t!=='#'&&!wet(t)
   // 从城图中已经存在的城外路口顺势续画。遇到水面、城坊和山口就收笔。
   for(const [u,v,a,b] of streets){
     if(tracks.length>=3||tracks.some(p=>distance(u,v,p)<.35))continue
     let angle=Math.atan2(b,a),cx=u,cy=v
     const pts=[cx,cy]
     for(let j=0;j<22;j++){
       const span=j===0?.135:rand(.10,.21)
       angle+=rand(-.32,.32)
       const nx=cx+Math.cos(angle)*span,ny=cy+Math.sin(angle)*span
       if(!clear(mask(nx,ny))||wet(mask((cx+nx)/2,(cy+ny)/2))||length(nx,ny)<length(cx,cy)-.02)break
       if(tracks.some(p=>distance(nx,ny,p)<.13))break
       pts.push(nx,ny);cx=nx;cy=ny
     }
     if(pts.length<12)continue
     tracks.push(pts)
     const route=toWorld(pts)
     draw(byway,route,0x875835,.022,.9,1.8,10)
     draw(byway,route,0xf7d593,.014,.98,.96,6.2)
     for(let k=4;k<route.length;k+=4){
       draw(trail,route.slice(k-2,k+2),0xb28350,.002,.81,.65,1.7)
     }
     const dx=pts[4]-pts[2],dy=pts[5]-pts[3],s=.064/length(dx,dy)
     const px=pts[4]+dy*s,py=pts[5]-dx*s
     if(clear(mask(px,py)))stamp(trail,28,x+px,y+py,.086)
   }
 }
 woodlandRoads.get(lohi).push(stair)
 for(const b of bands)b.icons=b.icons.sort((a,b)=>a[2]-b[2]||a[1]-b[1]).flat()
 return {bands:bands.filter(b=>b.icons.length||b.paths.length||b.plots?.length),groveSources}
}
