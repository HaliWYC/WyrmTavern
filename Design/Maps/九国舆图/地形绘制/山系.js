// 从分水线向两侧展开一整面山坡。坡脚、雪线、岩缝共享同一组横断面。
// 主脊沿东西方向采样，南北走向的支脉交换坐标轴，西北坡受光。
function paintRanges(ridges){
 // 先绘支脉再绘主脊，交汇处不把支脉上的岩纹叠到山顶。
 const layers=()=>[band(0,0),band(0,0),band(1.5,5),band(4,12),band(9,25)]
 const arms=layers(),mains=layers()
 const {min,max,abs,floor}=Math
 const palettes=[
   [0x807954,0xb8b679,0x76794e,0x5b684a,0x47563f,0xe0d48b,0xffefae,0x514f3e],
   [0x90785e,0xcab791,0xa1907e,0x7b7067,0x524c50,0xead6ad,0xfff1cd,0x56464a],
   [0x8b9ba3,0xd4e2db,0x9eb7c3,0x7f94a9,0x546176,0xecf3eb,0xfffcef,0x566274]
 ]
 // 山势有长波、沟谷和断裂三层起伏，叠加到同一条脊线上。
 function noise(period){
   const keys=Array.from({length:1002/period+3},()=>rand(-1,1))
   return x=>{const i=floor(x/period);return keys[i]+(keys[i+1]-keys[i])*(x/period-i)}
 }
 const blend=(c,d,t)=>{
   let rgb=0
   for(const shift of [0,8,16])rgb|=Math.round((1-t)*((c>>shift)&255)+t*((d>>shift)&255))<<shift
   return rgb
 }
 for(const [north,p,width] of ridges.slice().reverse()){
   const cross=abs(p.at(-1)-p[1])>abs(p.at(-2)-p[0]),u=+cross,v=1-u
   // 蓝湖边的斜行支脉按山脊本身的走向取法线，弯道处两侧山坡不会被横向拉长。
   const a=width?Math.atan2(p[1]-p.at(-1),p[0]-p.at(-2)):0
   const c=Math.cos(a),s=Math.sin(a),nx=width?-s:v,ny=width?c:u
   const stations=[]
   for(let i=0;i<p.length;i+=2)stations.push(width?
     [c*p[i]+s*p[i+1],-s*p[i]+c*p[i+1]]:[p[i+u],p[i+v]])
   if(stations[0][0]>stations.at(-1)[0])stations.reverse()
   const start=stations[0][0],span=stations.at(-1)[0]-start
   const [base,rock,folds,etch,clefts]=span<120?arms:mains
   const scale=width||(span<120?.51:north?1:.65)
   const [mass,crest,edge,ravine,spur,vein]=[25,9,3.3,11,4.5,1.7].map(k=>noise(k*scale))
   const samples=[],n=Math.ceil(span/(.84*scale))
   const pos=(t,h)=>width?[c*t-s*h,s*t+c*h]:cross?[h,t]:[t,h]
   for(let i=1;i<stations.length;i++)
     if(stations[i][0]<=stations[i-1][0])throw Error('山脊横断面发生倒序 '+stations[i])
   let j=1
   for(let i=0;i<=n;i++){
     const d=span*i/n,t=start+d
     while(j<stations.length-1&&t>stations[j][0])j++
     const [l,a]=stations[j-1],[r,b]=stations[j]
     const h=a+(b-a)*(t-l)/(r-l)
     const [x,y]=pos(t,h),ice=north?min(1,max(0,(x-678)/40)):0
     const taper=width?.12+.88*min(1,d/(scale*54),(span-d)/(scale*23)):
       .08+.92*min(1,d/(scale*13),(span-d)/(scale*14))
     const strength=scale*taper*(1+.13*ice)*(.97+.25*mass(d))
     const core=max(1.4,h+strength*(3.4*crest(d)+1.65*edge(d)+rand(-.55,.55)))
     // 近湖一侧逐渐变窄，湖面按实测岸线盖住入水的山脚。
     const reach=sign=>{
       const w=strength*(sign>0?24:18)
       for(let e=1;e<w;e+=2)if(wet(biome(...pos(t,core+sign*e))))return e
       return w
     }
     const depth=min(reach(1),strength*(14+4*ravine(d)+3.4*spur(d)+1.7*vein(d)+rand(-.8,.8)))
     const light=min(core*.79,reach(-1),strength*(10+3.5*spur(d+20)+1.4*vein(d)))
     const fall=.55+.22*spur(d)+rand(-.13,.13)
     const snow=.35+.25*vein(d)+rand(-.085,.085)
     samples.push({t,core,depth,light,fall,snow,ice,colors:!north?palettes[0]:ice===0?palettes[1]:ice===1?palettes[2]:palettes[1].map((c,k)=>blend(c,palettes[2][k],ice))})
   }
   // 投回绘制时的横断面。谷底能蓄水，脊顶和陡峭岩壁只容得下少量矮木。
   slopes.push((x,y)=>{
     const t=(width?c*x+s*y:cross?y:x)-start
     if(t<0||t>span)return 0
     const z=t*n/span,i=min(n-1,floor(z)),k=z-i
     const a=samples[i],b=samples[i+1]
     const v=(width?-s*x+c*y:cross?x:y)-a.core-(b.core-a.core)*k
     const depth=v>0?a.depth*(1-k)+b.depth*k:a.light*(1-k)+b.light*k
     return max(0,1-abs(v)/max(.001,depth*1.16))
   })
   function point(i,k){
     const s=samples[i],v=typeof k==='number'?k:k(s,i)
     return pos(s.t,s.core+v*(v>0?s.depth:s.light))
   }
   function strip(b,i,j,top,bottom,color,alpha){
     const path=[]
     for(let a=i;a<=j;a++)path.push(...point(a,top))
     for(let a=j;a>=i;a--)path.push(...point(a,bottom))
     draw(b,path,color,0,alpha)
   }
   function stroke(b,i,j,k,color,width,alpha){
     const path=[]
     for(let a=i;a<=j;a++)path.push(...point(a,k))
     draw(b,path,color,width,alpha,.42,1.7)
   }
   // 每块底色只沿同一条横断面分段，避免长距离凹面三角化后露出裂缝。
   for(let i=0;i<n;){
     let end=min(i+39,n)
     while(end>i+2&&abs(samples[end].ice-samples[i].ice)>.065)end--
     const [foot,sun,shade,wall,dark,lime,snow,ink]=samples[i].colors
     // 两侧缓坡分开落色，保留原分水线和峰顶。坡脚的浅色随各自沟谷向林缘散开。
     strip(base,i,end,(s,k)=>-1.36-.12*Math.sin(k*.57),(s,k)=>1.44+.17*Math.sin(k*.67),foot,.12)
     strip(base,i,end,-1.18,1.24,foot,.18)
     strip(base,i,end,-1,0,sun,.77)
     strip(base,i,end,0,1,shade,.85)
     strip(rock,i,end,s=>-.32-s.snow*.57,0,lime,.72)
     strip(rock,i,end,0,s=>s.fall,wall,.92)
     strip(rock,i,end,s=>-.04-.41*s.snow,s=>s.snow*.37,snow,.98)
     stroke(rock,i,end,s=>s.snow*.37,ink,.29,.77)
     stroke(rock,i,end,-.04,snow,.3,.88)
     stroke(folds,i,end,s=>s.fall,ink,.11,.56)
     stroke(etch,i,end,s=>s.fall+.02,lime,.09,.82)
     for(let k=i;k<end-2;k+=5){
       const j=min(k+2+k%3,end)
       stroke(etch,k,j,1,ink,.072,.34)
       stroke(etch,k+1,j,-1,ink,.082,.28)
       stroke(clefts,k,j,1.09,ink,.035,.27)
       stroke(clefts,k+1,j,-.91,lime,.045,.58)
     }
     i=end
   }
   // 从山肩到谷底，折面的两条侧边合成楔形。山脊反向处留下狭长的亮坡。
   for(let i=0;i<n-3;){
     const end=min(n,i+floor(rand(4,11)))
     const [foot,sun,shade,wall,dark,lime,snow,ink]=samples[i].colors
     const tip=floor(rand(i+1,end)),f=(k)=>k<tip?(k-i)/(tip-i):(end-k)/(end-tip)
     const left=rnd()>.45
     const hollow=rand(.27,.49),apron=rand(.36,.6)
     strip(rock,i,end,s=>s.snow*.4,(s,k)=>s.snow*.4+hollow*f(k)+.018,dark,.55)
     strip(rock,i,end,(s,k)=>-.21-apron*f(k)-.03,-.21,snow,.77)
     strip(folds,i,end,s=>s.fall,(s,k)=>s.fall+.05+.27*f(k),wall,.67)
     const upper=left?i:tip,lower=left?tip:end
     strip(folds,upper,lower,s=>s.snow*.42,(s,k)=>s.snow*.42+.017+hollow*f(k),shade,.67)
     strip(folds,upper,lower,(s,k)=>-.21-apron*f(k)-.022,-.21,sun,.64)
     stroke(etch,i,end,(s,k)=>s.fall+.04+.32*f(k),ink,.08,.47)
     stroke(etch,upper,lower,(s,k)=>-.21-apron*f(k),snow,.18,.85)
     // 断续的细排线顺坡落到碎石带，和林下东南侧的树影共用光向。
     for(let k=i+1;k<end;k++){
       if(k%5===2)continue
       const edge=1.04+.106*Math.sin(k*2.72)
       const a=point(k,.80+f(k)*.13),b=point(k,edge),d=point(k-1,edge+.06)
       const w=.36+.3*f(k)
       const m=[b[0]*(1-w)+d[0]*w,b[1]*(1-w)+d[1]*w]
       draw(folds,[...a,...m],ink,.14*scale,.19,.44,1.41)
       if(k%3)draw(etch,[...m,...d],lime,.14*scale,.45,.48,1.78)
     }
     // 倾斜的岩层、积雪沟和褶皱。每一笔沿自己的坡向细化，避免等距横排线。
     function cut(k,from,to,back){
       const a=point(k,from),b=point(k+1,to),dx=b[0]-a[0],dy=b[1]-a[1]
       const t=rand(.28,.74),width=min(length(dx,dy)*.16,.56*scale),drift=rand(-.7,.7)*width
       const mid=[a[0]+t*dx+nx*drift,a[1]+t*dy+ny*drift]
       const c=[a[0]+t*dx-nx*width,a[1]+t*dy-ny*width]
       // 小反折断开长直线，沿着积雪融水沟向坡底延伸。
       const along=(r,d)=>[a[0]+r*dx+nx*d,a[1]+r*dy+ny*d]
       const line=[...a,...along(t*.75,drift*.2),...mid,...along(t*.9+.10,drift*.7),...along(t*.6+.4,-.19*width),...b]
       draw(clefts,[...a,...mid,...b,...c],back?foot:dark,0,rand(.26,.62))
       draw(clefts,line,back?lime:ink,.069,rand(.42,.76),.58,1.84)
     }
     for(let k=i;k<end-1;k++){
       if(rnd()<.27)continue
       cut(k,rand(.085,.41),rand(.66,1.06),false)
       if(rnd()>.55)cut(k,rand(-.19,-.37),rand(-.43,-1.05),true)
     }
     i=end
   }
 }
}
