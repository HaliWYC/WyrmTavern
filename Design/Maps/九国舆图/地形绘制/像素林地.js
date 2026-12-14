// 整片树林的像素原稿。图层使用完整地块绘制，林下色、投影、树冠和轮廓都在同一网格落笔。
// 桌面导出和网页按需绘制使用相同的整数画笔，不依赖浏览器的抗锯齿、外部图案或随机数。
function woodcut({width:w,height:h,pixels,climate,region,density,seed,axis,habitat}){
 const {min,max,round,floor,ceil,abs,sqrt,sin,cos}=Math
 const rnd=()=>((seed=(Math.imul(1664525,seed)+1013904223)>>>0)/4294967296)
 const rand=(a,b)=>a+(b-a)*rnd()
 const rgba=c=>(0xff000000|(c&255)<<16|c&0xff00|c>>>16)>>>0
 const im=new Uint32Array(w*h)
 function dot(x,y,c){
   x=round(x);y=round(y)
   if(x>=0&&x<w&&y>=0&&y<h)im[x+y*w]=rgba(c)
 }
 function line(x,y,u,v,c){
   x=round(x);y=round(y);u=round(u);v=round(v)
   const dx=abs(u-x),dy=-abs(v-y),a=u>x?1:-1,b=v>y?1:-1,col=rgba(c)
   let err=dx+dy
   for(;;){
     if(x>=0&&x<w&&y>=0&&y<h)im[x+y*w]=col
     if(x===u&&y===v)break
     const test=err*2
     if(test>=dy){err+=dy;x+=a}
     if(test<=dx){err+=dx;y+=b}
   }
 }
 function rect(x,y,width,height,c){
   const l=max(0,round(x)),r=min(w,round(x+width)),b=min(h,round(y+height)),col=rgba(c)
   if(l>=r)return
   for(let j=max(0,round(y));j<b;j++)im.fill(col,j*w+l,j*w+r)
 }
 function oval(x,y,rx,ry,c){
   x=round(x);y=round(y);rx=max(0,round(rx));ry=max(0,round(ry))
   const col=rgba(c)
   for(let i=max(-ry,-y);i<=min(ry,h-y-1);i++){
     const u=round(rx*sqrt(1-i*i/(ry*ry||1)))
     const l=max(0,x-u),r=min(w,x+u+1)
     if(l<r)im.fill(col,(y+i)*w+l,(y+i)*w+r)
   }
 }
 function poly(p,c){
   let t=h,b=-1
   const xs=[],n=p.length,col=rgba(c)
   for(let j=1;j<n;j+=2){t=min(t,p[j]);b=max(b,p[j])}
   for(let y=max(0,ceil(t));y<=min(h-1,b);y++){
     xs.length=0
     for(let i=0,k=n-2;i<n;k=i,i+=2){
       const a=p[k+1],z=p[i+1]
       if((a>y)!==(z>y))xs.push(p[k]+(y-a)*(p[i]-p[k])/(z-a))
     }
     xs.sort((a,b)=>a-b)
     for(let j=1;j<xs.length;j+=2){
       const l=max(0,round(xs[j-1])),r=min(w,round(xs[j])+1)
       if(l<r)im.fill(col,y*w+l,y*w+r)
     }
   }
 }
 /* 阔叶 */
 /* 松冠 */
 const conifer=climate==='snow'||climate==='pine'
 const [rim,deep,moss,leaf,sun]={
   oak:[0x575b3e,0x67774a,0x83915a,0xa0aa6e,0xc4c883],
   dry:[0x805c3b,0x9f804f,0xb3965c,0xcbaa72,0xe1c78a],
   willow:[0x506252,0x60765d,0x799069,0x97ab78,0xbcc388],
   pine:[0x465e52,0x587464,0x748c69,0x95a473,0xb9bd89],
   snow:[0x617483,0x79909b,0x95abad,0xb5c6c3,0xe0eae4]
 }[climate]
 // 保留原有林地的最大范围。林内的城坊、田垄、水面和道路同时参与林缘内距计算。
 poly(pixels,deep)
 const depth=new Uint16Array(w*h),suit=new Uint8Array(w*h)
 const step=region?4:max(1,min(4,floor(density*.017)))
 for(let j=0;j<h;j+=step)for(let i=0;i<w;i+=step){
   const x=i+floor(step*.5),y=j+floor(step*.5)
   if(x>=w||y>=h)continue
   const s=habitat(x,y)
   if(s<0)continue
   for(let v=j;v<min(j+step,h);v++)suit.fill(1+round(s*220),v*w+i,v*w+min(w,i+step))
 }
 for(let j=0;j<h;j++)for(let i=0,k=j*w;i<w;i++,k++){
   if(im[k]&&suit[k])depth[k]=min(i?depth[k-1]:0,j?depth[k-w]:0)+1
 }
 let core=0
 for(let j=h-1;j>=0;j--)for(let i=w-1,k=j*w+i;i>=0;i--,k--){
   if(depth[k])depth[k]=min(depth[k],i+1<w?depth[k+1]+1:1,j+1<h?depth[k+w]+1:1)
   if(depth[k]*suit[k]>depth[core]*suit[core])core=k
 }
 // 以株丛为尺度取样。长轴顺着谷地或林地延伸，短轴让支沟和草甸穿过林带。
 const radius=max(4,min(region?5.6:density*(conifer?.027:.031),min(w,h)*.14,15))
 const ca=cos(axis),sa=sin(axis),phase=rand(-11,11)
 const noiseSeed=seed
 function hash(i,j){
   let t=Math.imul(i,0x1f1f1f1f)^Math.imul(j,0x6c8e9cf5)^noiseSeed
   t=Math.imul(t^(t>>>16),0x7feb352d);t=Math.imul(t^(t>>>15),0x846ca68b)
   return ((t^(t>>>16))>>>0)/2147483648-1
 }
 function noise(x,y){
   const u=floor(x),v=floor(y),a=x-u,b=y-v
   const s=a*a*(3-2*a),t=b*b*(3-2*b)
   return (1-t)*((1-s)*hash(u,v)+s*hash(u+1,v))+t*((1-s)*hash(u,v+1)+s*hash(u+1,v+1))
 }
 const snow=climate==='snow',arid=climate==='dry'
 const cover=new Float32Array(w*h)
 const trees=[]
 const span=radius*1.5
 // 每一块林地共用疏密场。沟底保留蜿蜒开口，邻近遮挡的边缘先由灌木接到草坡。
 const gw=ceil(w/span)+1,gh=ceil(h/span)+1,field=new Float32Array(gw*gh)
 for(let j=0;j<gh;j++)for(let i=0;i<gw;i++){
   const a=(ca*i+sa*j)*1.5,b=(ca*j-sa*i)*1.5
   const u=a+noise(a/7,b/5)*3.4,v=b+noise(b/8,a/6)*2.7
   const channel=abs(noise(u/13+phase,v/5.3))
   field[i+j*gw]=.51*noise(u/10,v/6)+.30*noise(u/5+3,v/3)+.18*noise(a*.53,b*.51)
                  -.53*max(0,1-channel*5.4)+.09
 }
 im.fill(0)
 const exposure=arid?.09:snow?.05:0
 const turf=snow?[0xb4c5c6,0xc5d2d0,0xd5dfd9,0xe0e7dd]:
   arid?[0xb49762,0xc4a16c,0xcfb480,0xe0c692]:
   conifer?[0x83926f,0x94a27d,0xaab188,0xb6b68d]:
   [0x8f9f70,0x9caa77,0xa7b17c,0xb3b584]
 for(let y=0;y<h;y++)for(let x=0,k=y*w;x<w;x++,k++){
   const d=depth[k]
   if(!d)continue
   const i=floor(x/span),j=floor(y/span),s=x/span-i,t=y/span-j,b=i+j*gw
   const f=(1-t)*((1-s)*field[b]+s*field[b+1])+t*((1-s)*field[b+gw]+s*field[b+gw+1])
   const bank=min(1,d/(radius*3.7))
   const z=f+.27-exposure-(1-suit[k]/221)*.73-(1-bank)*.31
   cover[k]=z
   // 破碎的草坡、苔地、积雪以相同的明暗承接树冠。林窗透出原有地色。
   const g=z+.095*noise(x/radius*1.37,y/radius*2.1)
   if(d<2||g<-.14)continue
   const cut=noise((ca*x+sa*y)/radius*.18,(-sa*x+ca*y)/radius*.54)
   const tone=g+cut*.13
   if(region&&tone<.29)continue
   if(tone>.52)im[k]=rgba(moss)
   else if(tone>.33)im[k]=rgba(leaf)
   else if(tone>.08&&cut>-.28||tone>-.1&&cut>.39)
     im[k]=rgba(turf[min(3,max(0,floor(3.3-6*tone+cut)))])
 }
 // 林缘的薄草和碎岩也沿着地势断续起伏。
 for(let j=2;j<h-2;j+=3)for(let i=2;i<w-2;i+=4){
   const x=i+round(rand(-1,1)),y=j+round(rand(-1,1)),k=x+y*w
   if(depth[k]<3||cover[k]<-.08||rnd()>.19)continue
   line(x-1,y+1,x+1,y+1,cover[k]>.38?deep:moss)
   line(x-1,y,x,y-1,leaf)
   if(rnd()<.6)dot(x+1,y-1,sun)
 }
 // 疏林到密林的过渡由成组树位控制，林心树冠交接，林缘留出草地、幼树和孤枝。
 const pitch=radius*1.39
 for(let y=0;y<h+pitch;y+=pitch)for(let x=0;x<w+pitch;x+=pitch){
   const i=round(x+rand(-.52,.52)*pitch),j=round(y+rand(-.52,.52)*pitch)
   if(i<0||j<0||i>=w||j>=h)continue
   const k=j*w+i,d=depth[k],z=cover[k]
   if(!d||z<-.17||rnd()>min(.97,.29+z*1.33))continue
   const size=min(1.09,.72+z*.63)*min(1,.51+suit[k]/328)
   const r=floor(min(radius*rand(.72,1.36)*size,d*(conifer?.62:.86)))
   if(r<(region?3:4))continue
   const u=i/radius,v=j/radius
   const light=noise(u/7,v/6)*1.42+rand(-.52,.52)-.13
   const tint=noise(u/8+phase,v/6)*2.13
   trees.push([i,j,r,light,tint])
 }
 if(!trees.length&&depth[core]>=4)trees.push([core%w,floor(core/w),min(ceil(radius),depth[core]-1),0,0])
 trees.sort((a,b)=>a[1]-b[1]||a[0]-b[0])
 for(const [x,y,r,t,tint] of trees){
   // 投影落在东南侧，与山脊的西北向亮坡相对。相邻郁闭处自然交叠。
   // 大区尺度下一簇由多片细小的向阳冠和暗梢组成，避免把整株放大到城坊的大小。
   if(region){
     const shade=conifer?0x425f54:0x4f6245
     for(let j=0;j<r;j++){
       const i=x+round(rand(-.84,.84)*r),v=y+round((j/(r-1)-.5)*1.48*r+rand(-.75,.75))
       if(i<3||v<3||i>=w-3||v>=h-3||depth[v*w+i]<3)continue
       const warm=t+rand(-.68,.68),light=warm>.27?leaf:moss
       const b=rnd()>.45?2:1
       line(i-b+1,v+2,i+b,v+2,shade)
       rect(i-b,v,b*2+1,2,deep)
       rect(i-1,v-1,3,2,deep)
       if(conifer){
         line(i,v-3,i,v,shade)
         line(i-1,v-1,i,v-2,light)
         line(i-b,v+1,i,v,moss)
       }else{
         rect(i-1,v-2,3,2,moss)
         rect(i-b,v-1,b+1,2,light)
         dot(i+b,v+1,shade)
         if(warm>.58)dot(i-1,v-1,sun)
       }
     }
     continue
   }
   oval(x+r*.32,y+r*.52,r*.94,r*.53,moss)
   oval(x+r*.2,y+r*.47,r*.83,r*.41,deep)
   if(conifer)fir(x,y,r,snow,t)
   else broad(x,y,r,climate,t,tint)
 }
 // 取样格只决定疏密。最终在水湾、路肩和街区边缘按原始坐标逐像素复核。
 for(let i=0;i<im.length;i++){
   if(!im[i])continue
   if(!depth[i]||(!region&&step>1&&depth[i]<=2*step&&habitat(i%w,floor(i/w))<0))im[i]=0
 }
 // 清掉林界内被细窄水湾截断的孤立叶屑，保留曲折的枝干和小片分林。
 const seen=new Uint8Array(im.length),queue=new Int32Array(im.length)
 for(let i=0;i<im.length;i++)if(im[i]&&!seen[i]){
   let tail=1
   queue[0]=i;seen[i]=1
   for(let k=0;k<tail;k++){
     const j=queue[k],x=j%w
     for(let v=j-w;v<=j+w;v+=w)for(let l=v-(x>0);l<=v+(x<w-1);l++)
       if(im[l]&&!seen[l]){seen[l]=1;queue[tail++]=l}
   }
   if(tail<16)for(let k=0;k<tail;k++)im[queue[k]]=0
 }
 // 概览用同一幅原画的四像素组归色。透明区域不参与选色，远景轮廓仍为实色。
 const small=new Uint32Array(w*h/16)
 for(let y=0;y<h;y+=4)for(let x=0;x<w;x+=4){
   let r=0,g=0,b=0,n=0
   for(let j=y;j<y+4;j++)for(let i=x;i<x+4;i++){
     const col=im[i+j*w]
     if(!col)continue
     n++;r+=col&255;g+=(col>>>8)&255;b+=(col>>>16)&255
   }
   if(n>=7)small[(x+y*w/4)/4]=(0xff000000|round(b/n)<<16|round(g/n)<<8|round(r/n))>>>0
 }
 return [small,im]
}
