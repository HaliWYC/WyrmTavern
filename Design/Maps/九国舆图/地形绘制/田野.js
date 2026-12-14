// 将同一片田庄放在顺坡的局部坐标里切分。相邻地块共享地头，田埂和犁沟止于实测田界。
const fieldLayers=[0,1,2].map(i=>{
 const z=[.58,9,36][i]
 const layers=[band(z,z*2.2),band(z*1.8,z*3.4),band(z*3.2,z*6.4),band(z*6.2,z*12)]
 if(!i)for(const l of layers){
   l.underWater=true
   l.opacity=.58
 }
 return layers
})
function frameOf(p,angle){
 const a=Math.cos(angle),b=Math.sin(angle)
 const vs=[],us=[],loop=[]
 for(let i=0;i<p.length;i+=2){
   const u=a*p[i]+b*p[i+1],v=a*p[i+1]-b*p[i]
   us.push(u);vs.push(v);loop.push(u,v)
 }
 const left=Math.min(...us),right=Math.max(...us),top=Math.min(...vs),bottom=Math.max(...vs)
 return {left,top,right,bottom,w:right-left,h:bottom-top,loop,xy:(u,v)=>[a*u-b*v,b*u+a*v]}
}
// 裁出田畴截面。河曲和坡道可能让同一直线上出现几段互不相连的耕地。
function spans(p,x){
 const yy=[]
 for(let i=0,j=p.length-2;i<p.length;j=i,i+=2)
   if((p[i]>x)!==(p[j]>x))yy.push(p[i+1]+(x-p[i])*(p[j+1]-p[i+1])/(p[j]-p[i]))
 return yy.sort((a,b)=>a-b)
}
function closedPath(p){return p.concat(p.slice(0,2))}
function field(p,realm,angle,region=false){
 const f=frameOf(p,angle)
 const {left,right,w,h,top,bottom,loop,xy}=f
 const size=Math.min(w,h)
 if(size<.026)return
 const plains=realm==='central'||realm==='tide'
 const [face,tracks,furrows,grain]=fieldLayers[region?0:Math.min(2,Math.max(w,h)>2?1:2)]
 const colors=realm==='mesa'?[0xac884d,0xcaaa5e,0xe1b870,0x968c4f,0xd5a656]:
   plains?[0xcfa458,0xd9b566,0xe1c379,0xb1aa59,0xb9b564,0xc9944e]:
   [0xa6a25c,0xc3ad6b,0xd6bd73,0x9a9d61,0xb8b76e]
 const earth=0x80653d,hay=0xffe6a0
 // 按长轴分布不同宽度的条田，再沿水渠分出上下两畦。绘制边界时保留原折点。
 const count=region?Math.min(14,Math.ceil(w/8)):Math.max(3,Math.min(10,Math.ceil(w/.21)))
 const divs=[left]
 for(let i=1;i<count;i++)divs.push(left+w*(i+rand(-.27,.27))/count)
 divs.push(right)
 const base=pick(colors),alpha=region?.58:.97
 draw(face,p,base,0,alpha)
 const edge=Math.min(.011,size*.024)*(region?11:1)
 const split=top+rand(.39,.62)*h
 const rows=h>(region?9:.52)?[top,split,bottom]:[top,bottom]
 // 在所有顶点的截线上换面，凹形地块两侧的颜色也能完整接续。
 for(let i=0;i<count;i++){
   const lo=divs[i],hi=divs[i+1],ds=[lo,hi]
   for(let j=0;j<loop.length;j+=2)if(loop[j]>lo&&loop[j]<hi)ds.push(loop[j])
   ds.sort((a,b)=>a-b)
   const hues=rows.map(()=>pick(colors)),clean=rand(.02,.16)
   for(let j=1;j<ds.length;j++){
     const l=ds[j-1],r=ds[j]
     if(r-l<.0001)continue
     const aa=spans(loop,l+1e-7),bb=spans(loop,r-1e-7)
     for(let k=0;k<Math.min(aa.length,bb.length);k+=2){
       for(let m=1;m<rows.length;m++){
         const v=t=>Math.min(rows[m],Math.max(rows[m-1],t))
         const a=v(aa[k]),b=v(aa[k+1]),c=v(bb[k]),d=v(bb[k+1])
         if(b-a+d-c<.0005)continue
         const poly=[...xy(l,a),...xy(r,c)]
         if(d-c>.00008)poly.push(...xy(r,d))
         if(b-a>.00008)poly.push(...xy(l,b))
         if(poly.length>4)draw(face,poly,hues[m-1],0,alpha)
       }
     }
   }
   function rulings(b,u,d,light,depth,opacity){
     const z=spans(loop,u)
     for(let j=0;j<z.length;j+=2){
       const l=z[j]+edge*.55,r=z[j+1]-edge*.55
       if(r-l<edge*.5)continue
       const track=[...xy(u,l),...xy(u,r)]
       draw(b,track,d,depth,opacity,.47,2.2)
       if(light)draw(b,[...xy(u+depth*.45,l),...xy(u+depth*.45,r)],light,depth*.35,.82,.42,1.5)
     }
   }
   const density=region?6:Math.max(4,Math.min(10,Math.round((hi-lo)/.023)))
   for(let j=1;j<density;j++){
     const u=lo+(hi-lo)*j/density
     rulings(j%2?grain:furrows,u,j%3?earth:hay,j%3&&j%2?hay:0,edge*.36,.31+clean)
   }
   if(i>0)rulings(tracks,lo,0x76603a,0xfbe4a0,edge,.84)
 }
 if(rows.length>2){
   const q=[]
   for(let j=0;j<loop.length;j+=2)q.push(loop[j+1],loop[j])
   const across=spans(q,split)
   for(let i=0;i<across.length;i+=2){
     const line=[...xy(across[i],split),...xy(across[i+1],split)]
     draw(tracks,line,0x72623d,edge*1.9,.96,1.1,5.3)
     draw(tracks,line,realm==='lakes'?0x87b9b5:0xf6db9d,edge*1.03,.94,.6,2.8)
   }
 }
 // 沿整片外缘画回车道，纵向犁沟收在内侧。田边有时留一段低矮的篱垄。
 const rim=closedPath(p)
 if(!region){
   draw(tracks,rim,0x806541,edge*1.8,.76,1,4.8)
   draw(furrows,rim,0xf0d598,edge*1.03,.98,.65,3)
   for(let i=0;i<p.length;i+=2){
     const dx=rim[i+2]-p[i],dy=rim[i+3]-p[i+1]
     if(length(dx,dy)<.088||i%8===4)continue
     const offset=edge*.45
     const line=[p[i]+dx*.08,p[i+1]+dy*.08,p[i]+dx*.62,p[i+1]+dy*.62,p[i]+dx*.9,p[i+1]+dy*.9]
     draw(grain,line,0x67743f,edge*.81,.84,.6,2.5)
     draw(grain,line.map((v,j)=>j%2?v-offset:v),0xc6cb70,edge*.37,.82,.42,1.75)
   }
 }else draw(tracks,rim,0x766945,edge*.91,.78,.7,1.9)
}
// 滩涂、沙丘和坡地沿整片地貌的长轴起伏，绘制相互平行的弯曲脊线。
function landform(p,kind,climate,angle,region=false){
 const [wash,edge,lines,detail]=fieldLayers[region?0:1]
 const f=frameOf(p,angle),{w,h,top,left,xy,loop}=f
 const [light,mid,dark,deep]={
   wet:[0xd8db9a,0x98ad77,0x65958a,0x467e76],
   sand:[0xf8d792,0xdeab6a,0xba744c,0x8e503b],
   rock:[0xd9c59d,0xab9076,0x806856,0x675545],
   chalk:[0xf6e9c1,0xd2c5a7,0xa7a18c,0x757b73],
   red:[0xf4bc7c,0xc18966,0x99574a,0x743e30],
   ice:[0xf8faf0,0xcadbd8,0x97afba,0x5b6e83],
   high:[0xded29c,0xb0b17e,0x838963,0x5d705a]
 }[climate==='crown'&&kind!=='wet'?'ice':kind==='rock'&&['mesa','gorge'].includes(climate)?'red':kind]
 if(Math.min(w,h)<.04)return
 const cliff=kind==='rock'||kind==='chalk'
 const marsh=kind==='wet'
 const strips=region?11:cliff?3:4
 draw(wash,p,mid,0,region?.32:.63)
 for(let j=0;j<strips;j++){
   const ub=rand(.01,.22)*w,ue=rand(.77,.995)*w
   const phase=rand(0,6.28),ridge=[],rim=[],bank=[]
   const frac=(j+rand(.23,.71))/strips,height=h/strips
   const cuts=region?40:18
   for(let k=0;k<=cuts;k++){
     const u=left+ub+(ue-ub)*k/cuts,lim=spans(loop,u)
     if(!lim.length)break
     let idx=0
     for(let e=2;e<lim.length;e+=2)if(lim[e+1]-lim[e]>lim[idx+1]-lim[idx])idx=e
     const v0=lim[idx],v1=lim[idx+1]
     const v=v0+(v1-v0)*(frac+(.12*Math.sin(k*.44+phase)+rand(-.035,.035))/strips)
     const drop=Math.min(v1-v,height*rand(.24,.65))*(cliff?1:.62)*Math.sin(k/cuts*Math.PI)
     const a=xy(u,v),b=xy(u,v+drop)
     if(ridge.length&&length(a[0]-ridge.at(-2),a[1]-ridge.at(-1))>Math.max(h*.36,w*.24))break
     ridge.push(...a)
     if(drop>1e-5){bank.unshift(...b);rim.unshift(...xy(u,v-Math.min(.32*drop,v-v0)))}
     if(k%2&&drop>height*.05)draw(detail,[...a,...xy(u+drop*.14,v+drop*.81)],deep,.002,.48,.5,1.7)
   }
   if(ridge.length<8||bank.length<2)continue
   draw(edge,ridge.concat(bank),dark,0,cliff?.68:.47)
   draw(edge,ridge.concat(rim),light,0,.75)
   draw(lines,ridge,marsh?light:deep,.004,.69,.66,2.5)
   if(bank.length>=4)draw(detail,bank,dark,.003,.76,.56,1.6)
 }
}
