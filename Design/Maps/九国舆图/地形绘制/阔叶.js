// 林地直接落笔。每株的冠幅决定叶团、垂枝和露出枝杈的像素数。
function broad(x,y,r,climate,shade,tint){
 const willow=climate==='willow'
 const palette=willow
  ? [0x4b6354,0x566e5b,0x648064,0x72916d,0x8ba377,0xa4b582,0xb9c88a,0xd3d798]
  : climate==='dry'
  ? [0x77553b,0x87653e,0x9d7849,0xb58d4d,0xc79e57,0xd4b766,0xe6cb7c,0xf1db94]
  : tint<-.52?[0x425344,0x4d624c,0x597455,0x6c885d,0x829860,0x9fab70,0xb5be7b,0xced08c]
  : tint>1.08?[0x5e5c3c,0x68683e,0x7c7f44,0x8d924f,0xa3a35b,0xb5b266,0xcabe7b,0xdfd38e]
  : [0x48563e,0x546344,0x64784b,0x7c8e53,0x8e9e5d,0xa5b36b,0xbdc47a,0xd6d18c]
 x=Math.round(x);y=Math.round(y);r=Math.max(4,Math.round(r))
 const lean=rand(-.3,.3),fork=rand(-.32,.32)
 const m=Math.ceil(1.14*r)+1,size=2*m+1
 const ink=new Uint8Array(size*size)
 const crown=new Float32Array(size*size)
 const sprays=[]
 function lobe(a,b,w,h,depth,light){
  a=a*r+m;b=b*r+m;w*=r;h*=r
  for(let v=Math.max(1,Math.ceil(b-h));v<Math.min(size-1,b+h);v++){
   const j=(v-b)/h
   for(let u=Math.max(1,Math.ceil(a-w));u<Math.min(size-1,a+w);u++){
    const i=(u-a)/w,k=v*size+u,d=1-i*i-j*j
    if(d<=0)continue
    // 大团内部交叠处留背阴。朝左上方的叶簇用连续色块提亮。
    const z=Math.sqrt(d),height=depth+.22*z
    if(crown[k]>=height)continue
    crown[k]=height
    const glow=light+shade*.59+z*1.42-.98*i-1.39*j
    ink[k]=Math.max(1,Math.min(7,Math.floor(glow)))
   }
  }
 }
 // 一团叶簇由顶叶、两侧挑出的叶片及下方暗叶交错构成。
 function bunch(a,b,w,h,z,l){
  const v=rand(-.29,.26)
  lobe(a,b,w*.9,h*.88,z,l-.36)
  lobe(a-w*.51,b+h*.12,w*.48,h*rand(.55,.73),z+.05,l+.03)
  lobe(a+w*.46,b-h*.04,w*.53,h*.61,z+.03,l-.51)
  lobe(a+w*v,b-h*.38,w*rand(.51,.68),h*.63,z+.16,l+.79)
  if(r>9){
   lobe(a+w*(v-.41),b-h*.21,w*.33,h*.37,z+.248,l+.89)
   lobe(a+w*(v+.34),b-h*.48,w*.31,h*.31,z+.193,l+.41)
   sprays.push([a+w*v,b-h*.41,w,h,z])
  }
 }
 lobe(0,-.1,.91,.69,.04,1.17)
 for(const side of [-1,1]){
  bunch(side*.55,rand(-.39,-.06),.43,rand(.41,.58),.2,side<0?2.52:2.06)
  bunch(side*rand(.51,.6),rand(.19,.34),.39,.43,.46,side<0?1.89:1.44)
 }
 bunch(lean,-.53,rand(.42,.63),rand(.44,.57),.68,3.2)
 bunch(fork,rand(-.04,.22),rand(.32,.53),rand(.36,.48),1.02,2.35)
 // 枝干随主冠倾侧，分枝的高低、根脚和苔丛随林下光线变化。
 const wood=(p,c)=>poly(p.map((a,i)=>i%2?y+r*(a*.78+.07):x+r*a),c)
 const branch=rand(-.14,.14),foot=branch-.57*lean,split=.59+.32*fork
 const cw=.105+lean*.085,tip=.93+fork*.13
 wood([foot-.22,1,foot-.14,.89,branch-cw-.04,split+.09,-.59,.34,-.4,.28,branch,split-.06,.38,.23,.57,.35,branch+cw+.04,split+.1,foot+.13,.9,foot+.21,1],rim)
 wood([foot-.15,tip,foot-cw,.89,branch-cw,split+.13,-.45,.36,-.36,.33,branch,split,.41,.3,.45,.37,branch+cw*.82,split+.13,foot+cw,.88,foot+.145,tip],shade<-.62?0x665339:0x826241)
 if(r>=11){
  line(x+r*(branch-cw*.6),y+r*(split+.05),x+r*(foot-cw*.6),y+r*.72,shade<-.62?0x966d42:0xb08854)
  line(x+r*(branch+.05),y+r*(split+.07),x+r*(foot+.03),y+r*(.78*tip+.07),0x60503b)
  const dir=fork<0?1:-1
  for(let j=0;j<4;j++){
   const u=x+r*(foot+dir*(.13+.083*j)),v=y+r*(.93-.04*j)
   const len=r*(.06+.09*Math.abs(Math.sin(x+y*j)))
   line(u,v,u+dir*len*.5,v-len,j%2?moss:deep)
   if(shade>-.4)dot(u+dir*len*.5,v-len,leaf)
  }
 }
 for(let u=-r;u<=r;u++){
  const cut=.70-.09*Math.max(0,1-Math.abs(u/r-branch)*2.1)
  for(let v=m+Math.round(cut*r);v<size-1;v++){
   const k=v*size+m+u
   if(crown[k]<.44)ink[k]=0
  }
 }
 // 叶尖沿着每一团的亮面生长，收在本团的轮廓内。
 for(const [a,b,w,h,z] of sprays){
  const left=m+Math.round((a-w*.27)*r),top=m+Math.round((b-h*.32)*r)
  function tip(i,j,delta){
   const k=j*size+i
   if(ink[k]&&crown[k]>z+.2&&crown[k]<z+.52)ink[k]=Math.min(7,Math.max(1,ink[k]+delta))
  }
  tip(left,top+1,1);tip(left+1,top,1);tip(left+2,top,1)
  const u=left+Math.round(.45*w*r),v=top+Math.round(h*.61*r)
  tip(u,v+1,1);tip(u+1,v+1,1);tip(u+2,v,1);tip(u+2,v-1,1)
  tip(u+1,v+2,-1);tip(u+2,v+1,-1)
 }
 // 墨线沿整片林冠闭合，内部只在层次交接处压暗。
 for(let v=1;v<size-1;v++)for(let u=1;u<size-1;u++){
  const k=v*size+u,i=x+u-m,j=y+v-m,t=ink[k]
  if(!t){
   if(ink[k-1]||ink[k+1]||ink[k-size]||ink[k+size])dot(i,j,palette[0])
   continue
  }
  const gap=Math.max(crown[k-1],crown[k-size])-crown[k]
  dot(i,j,palette[gap>.26?Math.max(0,t-3):t])
 }
 if(willow){
  for(let i=-.85;i<.94;i+=rand(.18,.32)){
   const a=x+Math.round(i*r),b=y+Math.round(rand(-.13,.32)*r)
   const f=y+Math.round(rand(.64,1.03)*r),w=Math.max(1,Math.round(.091*r))
   const d=Math.round(i*.17*r),g=b+(f-b)*.56
   poly([a-w,b,a+w,b+1,a+d+w,g,a+d-1,f,a+d-w,g],palette[1])
   line(a-w+1,b,a+d-w+1,g,palette[4])
   line(a+d-w+1,g,a+d-1,f-2,palette[3])
  }
 }
}
