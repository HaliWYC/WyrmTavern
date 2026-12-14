 // 同一林地的概览和近景共用林缘、林窗与每一株冠顶的位置。水岸和城图在林地之上。
 const groveSources=[]
 const woodsLayers=new Map()
 function paintForest(p,climate,scale,city){
   const {left,top,w,h}=frameOf(p,0)
   if(w<=0||h<=0)return
   const region=scale>6,span=Math.max(w,h)
   // 原生网格按范围分档。狭长的河岸和雪松林保留足够厚度，避免过早损失细小枝条。
   const narrow=Math.min(w,h)<span*.32
   const cap=region?624:span<2.65?600:climate==='snow'&&narrow?Math.min(1496,Math.ceil(span*149)):narrow?600:404
   const density=Math.min(region?16:430,cap/span)
   const width=4*Math.ceil(w*density/4),height=4*Math.ceil(h*density/4)
   const id=groveSources.length
   const pixels=p.map((v,i)=>i%2?(v-top)*height/h:(v-left)*width/w)
   // 仅在整片林地首次绘制时采样，此时出城小径和朝圣石阶都已落位。
   const [,cx,cy]=towns.find(t=>t[0]===city)||[0,0,0]
   const mask=samples.get(city)
   const nearby=region?towns.filter(([,x,y])=>x>left-10&&x<left+w+10&&y>top-10&&y<top+h+10):[]
   function habitat(i,j){
     const x=left+i*w/width,y=top+j*h/height
     const u=x-cx,v=y-cy
     const land=mask?mask(u,v):biome(x,y)
     if(!region&&(wet(land)||land==='#'||land==='f'))return -1
     let grade=0
     for(const elevation of slopes)grade=Math.max(grade,elevation(x,y))
     if(region){
       // 大区的采样格约为城郊的四十倍。按相邻格插值，避免在山脚和河弯露出方格。
       const a=x*.4-.5,b=y*.4-.5,i=Math.floor(a),j=Math.floor(b),s=a-i,t=b-j
       function soil(x,y){
         const place=cover[y]?.[x]??'~'
         return wet(place)?0:place==='f'?.24:place==='s'?.32:1
       }
       const land=(1-t)*((1-s)*soil(i,j)+s*soil(i+1,j))+t*((1-s)*soil(i,j+1)+s*soil(i+1,j+1))
       let margin=1
       for(const [,x0,y0] of nearby)margin=Math.min(margin,(length(x-x0,y-y0)-5.1)/4.2)
       return margin<=0||land<.26?-1:Math.max(.01,margin*land-grade*.97)
     }
     let path=Infinity
     for(const points of woodlandRoads.get(city))path=Math.min(path,distance(u,v,points))
     if(path<.022)return -1
     // 洛希冰斗下方朝西南开口，林线随山脚向东北升高。
     if(city===lohi){
       // 湖边西侧是台阶下的背风处，东侧迎风坡逐渐过渡到冰雪。
       const shelter=Math.max(0,Math.min(1,(.55-u)*4))
       grade=Math.max(grade,Math.min(1,(-v-.27*u+.14)*.93))*(1-.65*shelter)
     }
     const margin=Math.min(1,(path-.022)/.10)
     const clearing=land==='w'?1:Math.min(1,.58+length(u,v)*.21)
     return margin*clearing*Math.max(.03,1-grade*1.06)
   }
   groveSources.push({x:left,y:top,w,h,width,height,pixels,climate,region,density,seed,axis:axisOf(p),habitat})
   const step=region?0:density<150?1:2
   if(!woodsLayers.has(step)){
     const [a,b,c,d]=[[0,0,3,10],[5,14,30,95],[9,24,72,183]][step]
     const far=band(a,b,region?.64:.91,d,d*1.32),near=band(c,d,region?.82:.91)
     for(const layer of [far,near]){
       layer.underWater=region
       layer.plots=[]
       layer.level=layer===near?1:0
     }
     woodsLayers.set(step,[far,near])
   }
   for(const layer of woodsLayers.get(step))layer.plots.push(id)
 }
