// 海峡两岸。轮廓保留原图的方向，直接在目标网格落笔，光线从左上方来。
import {I, D, W, S, T, R, G, B, N, A, L, P, K} from './pen.mjs'

// 大轮廓以构图单位标注；曲线保留浮点精度，最终交给原生画格取整。
// 细部一律用 p.fine，坐标、线宽都直接以母稿像素为单位。
function bezier(x,y,a,b,u,v,n=96) {
  const out=[]
  for(let i=0;i<=n;i++) {
    const t=i/n,s=1-t
    out.push(x*s*s+2*a*s*t+u*t*t,y*s*s+2*b*s*t+v*t*t)
  }
  return out
}
function loop(x,y,rx,ry,from=0,to=360,step=2) {
  const out=[]
  for(let i=from;i<=to;i+=step) {
    const t=i*Math.PI/180
    out.push(x+rx*Math.cos(t),y+ry*Math.sin(t))
  }
  return out
}

// 石块的缝线和受光面跟着峭壁转折，白崖与独礁分别传入灰白、玄武岩色阶。
function crag(p, x, y, r, h, colors=K, lean=0) {
  const {poly,path,line}=p
  const u=x+lean
  poly([x-r,y, x-r+1,y-h*.36, u-r*.54,y-h*.87, u,y-h, u+r*.5,y-h*.79,
    x+r*.73,y-h*.42, x+r,y-2, x+r*.33,y+2, x-r*.61,y+1],colors[2],I)
  poly([u,y-h+1, u+r*.41,y-h*.78, x+r*.7,y-h*.41, x+r-1,y-2, x+r*.3,y, x,y-h*.25],colors[1])
  poly([x-r+2,y-4, x-r+2,y-h*.36, u-r*.5,y-h*.85, u,y-h+1, u-1,y-h*.6, x-r*.5,y-h*.4],colors[3])
  path([u-r*.49,y-h*.83, u,y-h+1, u+1,y-h*.9],colors[4])
  path([x-r*.76,y-h*.31, x-r*.43,y-h*.37, x-r*.48,y-h*.24, x-r*.1,y-h*.28],colors[1])
  line(x+r*.52,y-3,x+r*.38,y-h*.32,colors[0])

  // 崖面较长的折层迎光，靠近根部只留几道短小的断层。
  const f=p.fine
  const face=(a,b)=>[4*(x+r*a+lean*b),4*(y-h*b)]
  for(const [a,b,run] of [[-.3,.65,.16],[.15,.48,.22],[-.53,.26,.1],[.31,.27,.13]]) {
    f.path([...face(a,b),...face(a-.04,b-run*.5),...face(a+.02,b-run*.44),...face(a-.07,b-run)],colors[1],2)
    f.path([...face(a-.02,b),...face(a-.06,b-run*.5),...face(a-.02,b-run*.48)],colors[3])
  }
  if(h>34) {
    f.path([...face(-.45,.75),...face(-.29,.78),...face(-.2,.74),...face(.02,.77)],colors[4],2)
    f.path([...face(.24,.53),...face(.41,.56),...face(.55,.48)],colors[0])
    f.line(...face(.25,.52),...face(.39,.54),colors[3])
  }
}

// 水花，带不规则边缘。避免连续蓝色底边把城标封成一块牌子。
function wake(p, x, y, width) {
  const {line,path}=p
  line(x,y+2,x+width-3,y+2,A[1])
  path([x,y, x+2,y+1, x+width*.4,y+1, x+width*.5,y, x+width-4,y, x+width-2,y-1, x+width,y-1],A[4])
  line(x+2,y,x+width*.33,y,A[5])
  line(x+width*.5,y+3,x+width*.85,y+3,A[3])
  const f=p.fine
  const u=x*4, v=y*4, d=width*4
  f.path([u+2,v+4,u+d*.28,v+7,u+d*.5,v+4,u+d*.7,v+6,u+d*.83,v+3],A[3],2)
  f.line(u+d*.63,v-3,u+d*.75,v-3,A[5])
  f.line(u+1,v-3,u+6,v-2,A[4])
  f.line(u+d-6,v+6,u+d-2,v+6,A[4])
  f.dot(u+d-1,v+4,A[5])
}

function goldStud(p,x,y,size=2) {
  p.oval(x,y,size,size,G[2],D)
  p.line(x-size+1,y-1,x,y-1,G[4])
  p.dot(x-1,y-1,G[5])
  const f=p.fine
  f.path(loop(4*x,4*y,4*size-2,4*size-2,115,316),G[4])
  f.path(loop(4*x,4*y,4*size-2,4*size-2,3,92),G[1])
  if(size>=3) f.path(loop(4*x,4*y,4*size-5,4*size-5,28,185),G[3],2)
  f.dot(4*x+1,4*y-2,G[5])
}

function wallBand(p,x,y,w,colors=S) {
  p.rect(x,y,x+w,y+4,colors[2],I)
  p.line(x+1,y+1,x+w-1,y+1,colors[5])
  p.line(x+2,y+2,x+w-3,y+2,colors[4])
  p.line(x+2,y+5,x+w-2,y+5,colors[1])
  const f=p.fine
  const left=x*4, top=y*4, right=(x+w)*4
  f.line(left+4,top+12,right-5,top+12,colors[3])
  for(let t=left+8;t<right-6;t+=11) {
    f.line(t,top+10,t,top+14,colors[1],2)
    f.line(t+2,top+11,t+2,top+13,colors[4])
  }
  f.line(left+6,top+20,right-8,top+20,colors[2])
}

// 下面几笔只标原生像素。窄面板和绳股在缩小后自然并成明暗带。
function rope(f, x,y,midX,midY,endX,endY, color=W) {
  const knots=bezier(x,y,midX,midY,endX,endY,60)
  f.path(knots,color[0],5)
  f.path(knots,color[3],3)
  f.path(knots.map((v,k)=>k%2?v-1:v),color[4])
  for(let j=4;j<knots.length-2;j+=10) {
    f.line(knots[j]-1,knots[j+1]+1,knots[j]+1,knots[j+1]-1,color[1])
  }
}

// 旗边留出旗杆的宽度，用两道绳扣把上、下角真正接到杆上。
function tiedFlag(p,x,y,h,color,dir=1) {
  p.flag(x,y,h,color,dir)
  const f=p.fine
  for (const v of [2.5,8]) {
    const u=4*x,w=4*y+h*v/4
    f.line(u-dir*3,w,u+dir*8,w,D,5)
    f.line(u-dir*3,w,u+dir*8,w,G[4],2)
    f.line(u-dir*2,w-1,u+dir,w-1,G[5])
  }
}

function joinery(f,x,y,half,h) {
  const u=x-half,v=x+half
  f.arch(x,y,half,y+h,W[1],I,2)
  f.arch(x,y+3,half-3,y+h-1,W[2],W[0])
  for(let i=-half+5;i<half-4;i+=7) {
    const rise=Math.sqrt((half-3)**2-i*i)
    const top=y+half-rise+2
    f.line(x+i,top,x+i,y+h-2,W[1],2)
    f.line(x+i+1,top+3,x+i+1,y+h-3,W[3])
  }
  f.line(x,y+3,x,y+h,W[0],2)
  for(const b of [y+half+6,y+h-10]) {
    for(const d of [-1,1]) {
      f.line(x+d*9,b,x+d*(half-3),b,K[0],4)
      f.line(x+d*9,b-1,x+d*(half-3),b-1,K[3])
      f.oval(x+d*9,b,2,2,G[3],D)
    }
  }
  const grip=y+(h+half)*.5
  f.oval(x+6,grip,3,4,null,D,3)
  f.oval(x+6,grip,3,4,null,G[3])
  f.line(x+4,grip-4,x+6,grip-4,G[5])
  f.line(u+2,y+h-1,v-2,y+h-1,W[0])
}

function notch(f,x,y,d,ramp=S) {
  f.line(x,y,x+d,y,ramp[2])
  f.line(x+1,y+1,x+d-2,y+1,ramp[4])
  f.line(x+2,y-1,x+2,y-4,ramp[2])
}

function lantern(f,x,y) {
  f.line(x,y-10,x,y,I,2)
  f.poly([x-7,y,x,y-6,x+7,y],G[2],W[0])
  f.rect(x-5,y,x+5,y+12,G[3],W[0],2)
  f.line(x-2,y+2,x-2,y+10,G[5],2)
  f.line(x+2,y+2,x+2,y+10,G[2])
  f.line(x-5,y+12,x+5,y+12,W[1],2)
  f.oval(x,y+14,2,2,G[3],D)
}

function coastRipples(f,groups) {
  for(const [x,y,w] of groups) {
    f.line(x-1,y+3,x+w-1,y+3,A[1],2)
    f.path([x,y,x+w*.4,y-1,x+w*.55,y,x+w,y],A[3],2)
    f.line(x+1,y-1,x+w*.3,y-1,A[4])
    f.dot(x+w+3,y-2,A[4])
  }
}

// 海雕门两扇向外翻卷的翼。收尾的短线画出分叉羽尖。
function seaEagle(p,x,y,dir) {
  const {poly,path,oval,line}=p
  const at=points=>points.map((v,i)=>i%2 ? y+v : x+dir*v)
  poly(at([-4,11,-2,2,-4,-1,-8,-1,-5,-5,1,-5,4,-2,9,-12,14,-16,18,-17,
    16,-11,19,-12,17,-6,14,-3,17,-4,14,0,10,3,5,4,4,11]),S[3],I)
  poly(at([0,1,3,2,7,-4,5,4,2,7,3,10,-2,10]),S[1])
  poly(at([-6,-4,-1,-5,2,-3,1,-1,-3,-2]),S[5])
  path(at([1,1,6,-5,10,-12,16,-16]),S[5])
  path(at([3,2,8,-3,15,-11]),S[1])
  path(at([5,3,10,0,15,-5]),S[1])
  line(x+dir*6,y-1,x+dir*12,y-7,S[5])
  poly(at([-5,-4,-8,-3,-9,-1,-9,1,-7,-1,-4,-1]),G[2],D,.65)
  oval(x,y+10,5,2,S[4],D)
  const f=p.fine
  const mirrored=pts=>pts.map((v,i)=>i%2?y*4+v:x*4+dir*v)
  f.path(mirrored([-16,-13,-9,-14,-2,-10]),D,3)
  f.line(...mirrored([-15,-16,-9,-16]),S[4],2)
  f.oval(...mirrored([-12,-11]),3,3,I)
  f.dot(...mirrored([-13,-12]),G[5])
  f.path(mirrored([-35,-4,-30,-7,-24,-6,-19,-7]),G[1],2)
  f.path(mirrored([-34,-6,-31,-10,-23,-13]),G[5],2)
  for(const [a,b,c,d] of [[12,-6,56,-55],[18,-1,66,-36],[23,5,61,-13]]) {
    const vane=bezier(a,b,a+18,b-5,c,d)
    f.path(mirrored(vane),S[1],2)
    f.path(mirrored(vane.map((v,k)=>k%2?v-3:v)),S[5])
  }
  for(const r of [0,7,14]) {
    f.path(mirrored([-8,6+r,-4,11+r,0,7+r,5,10+r,8,4+r]),S[2],2)
    f.line(...mirrored([-7,6+r,-4,9+r]),S[5])
  }
  for(const z of [-12,-5,7,13]) {
    f.oval(...mirrored([z,37]),3,5,S[4],D)
  }
}

function contractPalace(p) {
  const {poly,line,rect,arch,path,dome,window,pillar,oval,star}=p
  // 青铜圆顶与关水铁栅。两侧海雕所在的弯月堤为进港小船让路。
  poly([20,76,107,76,109,101,90,111,73,119,51,120,31,114,21,100],A[2],A[1])
  rect(16,47,112,89,S[3],I)
  rect(17,49,111,53,S[1])
  rect(73,54,110,87,S[2])
  arch(64,58,22,98,D,I,2)
  arch(64,63,18,93,A[0])
  rect(46,80,82,100,A[1])
  poly([46,90,57,86,70,86,81,90,68,94,76,100,50,98],A[2])
  for(let i=-15;i<=15;i+=5) {
    const h=i*i/32
    line(64+i,63+h,64+i,76+h/2,K[1],2)
    line(63+i,63+h,63+i,74+h/2,K[3])
    line(64+i,76,64+i,78,K[0])
  }
  rect(47,69,81,72,K[0],I)
  line(48,70,80,70,K[3])
  path(loop(64,79,24,23,180,360),D,5)
  path(loop(64,79,24,23,180,360),S[4],3)
  arch(64,28,27,48,S[2],I)
  for(let i=-3;i<=3;i++) window(64+i*7,36,2,47,S,true)
  dome(64,15,28,19,A)
  for(const edge of [44,56,72,84]) {
    path(bezier(64,17,(edge+64)*.5,18,edge,30),A[1],2)
    path(bezier(64,17,(edge+64)*.5,18,edge,30),A[4])
  }
  goldStud(p,64,15,3)
  wallBand(p,35,31,58)
  wallBand(p,33,47,62)
  for(const u of [44,49,54,59,69,74,79,84]) {
    line(u,51,u,54,S[1])
    line(u+1,51,u+1,54,S[4])
  }
  for(const dir of [-1,1]) {
    const x=64+dir*40
    rect(x-10,43,x+10,85,S[3],I)
    rect(x+4,44,x+9,84,S[2])
    dome(x,30,12,11,A)
    wallBand(p,x-12,39,24)
    for(const shift of [-5,4]) window(x+shift,45,2,55,S,true)
    wallBand(p,x-12,56,24)
    pillar(x,60,3,81)
    const u=64+dir*29
    poly([u-4,52,u+4,52,u+4,68,u,71,u-4,68],B[1],I)
    star(u,61,3,G,4)
    const fold=[31,84,21,94,21,101,32,108,44,110].map((n,i)=>i%2?n:64-(n-64)*dir)
    path(fold,I,15)
    path(fold,S[2],12)
    path(fold.map((n,i)=>i%2?n-3:n),S[4],7)
    path(fold.map((n,i)=>i%2?n-4:n),S[5],2)
    for(const [along,y] of [[44,88],[47,96],[40,102],[33,105]]) {
      const k=64+dir*along
      line(k-dir,y-1,k+dir*3,y+3,S[2])
      line(k-dir*2,y-1,k+dir*2,y+3,S[5])
    }
    seaEagle(p,64+dir*35,77,dir)
    oval(64+dir*24,105,6,4,S[3],D)
    goldStud(p,64+dir*24,102,3)
    pillar(64+dir*35,88,4,94)
    goldStud(p,64+dir*35,94)
    line(64+dir*28,104,64+dir*31,104,S[5])
    line(64+dir*19,109,64+dir*12,109,A[4])
    line(64+dir*24,114,64+dir*17,114,A[5])
  }
  goldStud(p,64,54,6)
  star(64,54,4,G,4)
  const f=p.fine
  // 契约厅的水闸铁齿、底闩铆钉和拱顶金锁。透过门洞能看到下方倒影。
  for(let k=0;k<7;k++) {
    const u=196+k*20, v=310+Math.abs(k-3)*3
    f.poly([u-4,v-10,u+4,v-10,u,v+9],K[2],K[0],2)
    f.line(u-2,v-7,u,v+3,K[4])
    f.oval(u,282,4,4,K[3],I)
    f.line(u-2,280,u,280,K[5])
  }
  for(let a=191;a<=350;a+=13) {
    const t=a*Math.PI/180, u=Math.cos(t), v=Math.sin(t)
    f.line(256+u*91,316+v*87,256+u*100,316+v*97,S[2],2)
    f.line(257+u*91,316+v*87,257+u*99,316+v*96,S[5])
  }
  for(const d of [-1,1]) {
    const u=256+d*116
    f.path([u-11,217,u-11,267,u,277,u+11,267,u+11,217],G[3],2)
    f.line(u-7,222,u-7,233,B[3],2)
    f.line(u+7,221,u+7,264,B[0],2)
    f.path([u-7,261,u,266,u+7,261],S[4],2)
    f.oval(u,245,10,12,null,G[2])
    for(let j=0;j<4;j++) {
      const x=256+(89+j*12)*d, y=451-j*3
      notch(f,x-6,y,13)
    }
  }
  f.oval(256,216,19,19,null,G[1],2)
  f.path(loop(256,216,18,18,174,310),G[4])
  f.oval(256,216,5,5,A[2],G[5])
  f.dot(255,214,A[5])
  for(const d of [-1,1]) {
    const u=256+d*79
    f.rect(u-5,321,u+4,385,S[1],D,2)
    f.line(u-3,324,u-3,382,S[3],2)
    f.rect(u-9,378,u+8,386,S[2],D,2)
    f.line(u-6,380,u+6,380,S[4],2)
    f.rect(u-8,388,u+8,402,A[2])
    f.line(u-15,393,u+3,393,A[1],3)
    f.line(u-6,390,u+3,390,A[4])
    f.line(u-9,397,u+7,397,A[3],2)
  }
  coastRipples(f,[[218,340,19],[255,351,29],[281,368,25],[198,387,21],[241,388,21],[215,419,32],[266,430,33],[239,460,12]])
  wake(p,53,91,16)
  wake(p,63,100,12)
  wake(p,48,109,18)
  line(65,115,73,115,A[4])
}

function pilotHouse(p) {
  const {poly,path,line,rect,arch,window,spire,oval,fine:f}=p
  // 塔尖、六角楼、入口和正栈桥共用轴线。潮尺单独立在右侧栈道上。
  const cx=64
  poly([8,89,30,75,64,72,98,75,120,89,118,98,83,104,78,118,50,118,45,104,10,98],A[1],A[0])
  for (const [x,y,w] of [[13,94,22],[34,99,12],[82,100,18],[89,93,25],[53,115,21]]) wake(p,x,y,w)
  for(const d of [-1,1]) {
    const beam=[cx,74,cx+50*d,85]
    path(beam,I,12)
    path(beam,W[1],9)
    path([cx,72,cx+50*d,82],W[3],7)
    line(cx,73,cx+50*d,84,W[4],2)
    for(let i=4;i<=7;i++) line(cx+d*i*7,69+i*1.5,cx+d*i*7-2*d,76+i*1.5,W[1])
    for(const k of [27,39,50]) {
      const u=cx+d*k, v=82-(50-k)*.22
      rect(u-2,v-6,u+2,v+9,W[2],I)
      oval(u,v-6,2,1,W[5],I)
      line(u-1,v-4,u-1,v+7,W[4])
    }
    rope(f,256+d*108,292,256+d*150,356,256+d*200,310)
  }
  poly([36,60,92,60,92,82,76,88,52,88,36,82],S[3],I,1.5)
  poly([36,60,52,63,52,87,36,82],S[4],W[1])
  poly([76,63,92,60,92,82,76,87],S[2],W[1])
  path([36,80,52,86,76,86,92,80],W[1],2)
  for(const x of [38,51,77,90]) {
    line(x,62,x, x===38||x===90?80:85,W[1],2)
    line(x-.5,64,x-.5,x===38||x===90?79:84,W[3],.5)
  }
  for(const x of [45,83]) window(x,65,4,78,W)
  arch(cx,65,8,87,W[1],I,1.5)
  joinery(f,cx*4,267,25,77)
  for(const x of [214,298]) lantern(f,x,278)
  // 四坡铜瓦在两侧同高起翘，门楣避开瞭望窗。
  poly([31,59,43,48,50,36,78,36,85,48,97,59,92,63,76,66,52,66,36,63],A[2],I,1.5)
  poly([33,59,44,48,51,37,61,37,48,61,36,61],A[3])
  poly([74,37,78,37,85,48,95,59,91,62,78,64],A[1])
  for(const d of [-1,1]) {
    for(const k of [6,11,15]){
      const a=cx+d*k,u=cx+d*(k*1.7-1),v=cx+d*(k*1.95)
      path([a,42,u,55,v,60],A[1],1.5)
      path([a-1,42,u-1,55,v-1,60],A[d<0?4:3],.75)
    }
    line(cx+12*d,51,cx+20*d,51,A[2])
    line(cx+16*d,55,cx+22*d,55,A[4],.5)
    path([cx+31*d,59,cx+21*d,61,cx+13*d,61],G[3],2)
    line(cx+30*d,58,cx+22*d,60,G[5],.5)
  }
  poly([48,66,cx,49,80,66,cx,61],W[2],I,1.25)
  path([49,63,cx,48,79,63],W[0],3)
  path([49,62,cx,47,79,62],G[3],1.75)
  path([50,63,cx,49,78,63],S[4],.75)
  f.oval(256,225,10,10,A[1],W[0],2)
  f.poly([256,217,259,222,264,225,259,227,256,233,253,227,248,225,253,222],G[4],G[1])
  rect(51,29,77,45,W[2],I)
  for(const x of [57,cx,71]) window(x,31,2.5,41,W,true)
  wallBand(p,48,42,32,W)
  spire(cx,15,18,15,A)
  // 红白潮尺与三色信号旗。缆扣只连到潮杆，不穿过屋檐。
  rect(98,15,106,85,S[4],I)
  for(let i=0;i<5;i++) {
    const y=16+i*14
    rect(99,y,105,y+6,R[3])
    line(105,y,105,y+6,R[1])
    line(100,y,100,y+5,R[4])
    line(105,y+7,105,y+13,S[2])
  }
  tiedFlag(p,102,7,21,A)
  for(let y=119;y<=330;y+=8) f.line(419,y,(y-119)%32===0?404:412,y,W[1],2)
  for(const [y,c,mark] of [[33,R,1],[48,G,2],[63,B,3]]) {
    poly([107,y,122,y+5,107,y+10],c[3],I)
    poly([108,y+5,112,y+4,120,y+5,108,y+9],c[2])
    line(108,y+1,117,y+4,c[4],.5)
    for(let i=0;i<mark;i++) f.oval(436+i*9,y*4+19,3,3,c[5])
    for(const dy of [1,9]) f.rect(422,4*(y+dy)-2,429,4*(y+dy)+2,W[3],W[0])
  }
  wallBand(p,97,83,10,W)
  // 左栈系泊桩和悬灯，救生圈挂在桩上。
  rect(24,57,28,85,W[2],I)
  line(25,58,25,82,W[4])
  path([18,63,26,57,29,57],W[1],2)
  line(16,57,29,57,I,3)
  line(16,57,29,57,W[4])
  line(17,58,17,62,W[1])
  lantern(f,68,249)
  oval(26,77,7,7,R[3],D)
  oval(26,77,3.5,3.5,W[0],I)
  for(const d of [-1,1]) {
    line(26+d*4.5,77,26+d*6.5,77,S[5],2)
    line(26,77+d*4.5,26,77+d*6.5,S[5],2)
  }
  f.path(loop(104,308,23,23,180,345),R[5])
  f.path(loop(104,308,19,19,20,150),R[1],2)
  poly([55,86,73,86,77,113,51,113],W[3],I,1.25)
  for(let i=0;i<7;i++) {
    const y=87+4*i,dx=9+i*.56
    line(cx-dx,y,cx+dx,y,W[1])
    line(cx-dx,y+1,cx+dx,y+1,W[4],.75)
    const u=4*dx-5
    for(const d of [-1,1]) f.oval(256+d*u,y*4+7,1,1,W[0])
    f.line(256-u+6,y*4+10,256-u+23,y*4+10,W[2])
    f.line(256+u-15,y*4+6,256+u-5,y*4+6,W[5])
  }
  for(const x of [50,78]) {
    rect(x-2,103,x+2,117,W[2],I)
    oval(x,103,2,2,W[5],D)
    line(x-1,106,x-1,114,W[4])
    for(let j=0;j<3;j++) f.line(x*4-7,430+3*j,x*4+7,427+3*j,W[5],2)
  }
  coastRipples(f,[[113,363,23],[331,376,27],[395,395,27],[117,400,16],[222,466,45]])
}


// 转折阶沿等高线折返，阶石垂直于曲线切线，朝阳侧单独亮边。
function stairTrail(p,points,width,material=S,quayY=null) {
  const f=p.fine
  const water=quayY==null?null:p.pixels.slice(p.rowAt(quayY))
  // 圆头笔层层压出两侧挡墙，避免拐点出现方块。
  function course(dx,dy,r,c) {
    for(let i=0;i<points.length;i+=2) p.oval(points[i]+dx,points[i+1]+dy,r,r,c)
  }
  const r=Math.floor(width/2)
  course(0,1,r+2,I)
  course(0,1,r+1,material[1])
  course(0,0,r+1,material[2])
  course(-1,-1,r,material[4])
  course(-1,-1,r-1,material[3])
  let spacing=0
  for(let i=2;i<points.length;i+=2) {
    const x=points[i], y=points[i+1], dx=x-points[i-2], dy=y-points[i-1]
    const length=Math.hypot(dx,dy)
    spacing+=length
    if(spacing<2.65 || !length) continue
    spacing=0
    const u=dy/length*width*.35, v=dx/length*width*.35
    const x1=4*(x-u), y1=4*(y+v), x2=4*(x+u), y2=4*(y-v)
    f.line(x1,y1,x2,y2,material[2],3)
    f.line(x1,y1-1,x2,y2-1,material[1])
    f.line(x1,y1-2,x2,y2-2,material[5])
    f.line(x1,y1-3,x1+(x2-x1)*.26,y1-3+(y2-y1)*.26,material[4])
  }
  // 按台阶的局部法线放置两道栏杆，弯头收窄，让踏步在前后转折处仍可读。
  const edge=[]
  let distance=0
  for(let i=2;i<points.length;i+=2) {
    const a=Math.max(0,i-10), b=Math.min(points.length-2,i+10)
    const dx=points[b]-points[a], dy=points[b+1]-points[a+1]
    const length=Math.hypot(dx,dy)
    if(!length) continue
    distance+=Math.hypot(points[i]-points[i-2],points[i+1]-points[i-1])
    const nx=points[i]-points[a], ny=points[i+1]-points[a+1]
    const cross=nx*dy-ny*dx
    const radius=Math.abs(cross)<.001?Infinity:2*length*Math.hypot(nx,ny)*Math.hypot(dx-nx,dy-ny)/Math.abs(cross)
    const offset=4*r*.9
    edge.push({x:4*points[i],y:4*points[i+1],u:offset*dy/length,v:-offset*dx/length,distance,
      inside:Math.sign(-cross),scale:Math.max(.48,Math.min(1,radius*.84/offset))})
  }
  for(const side of [-1,1]) {
    const rail=[]
    function finishRail() {
      if(rail.length>8) {
        f.path(rail,D,3)
        f.path(rail.map((c,i)=>i%2?c-1:c),material[4])
      }
      rail.length=0
    }
    let next=0
    for(const point of edge) {
      if(point.inside===side && point.scale<.85) {
        finishRail()
        continue
      }
      const k=point.inside===side?side*point.scale:side
      const x=point.x+point.u*k,y=point.y+point.v*k
      if(point.distance>=next) {
        f.line(x,y-8,x,y+3,D,4)
        f.line(x-1,y-8,x-1,y+2,S[4])
        f.oval(x,y-8,3,3,S[3],D)
        next+=6.6
      }
      rail.push(x,y-7)
    }
    finishRail()
  }
  if(water) p.pixels.set(water,p.rowAt(quayY))
}

// 阶脚收在沿岸短栈上，接入崖脚的库门。板面盖住阶梯的圆笔收尾。
function landing(p,left,right,y,stair,depth) {
  const f=p.fine,bottom=y+depth
  for (const x of [left+9,stair,right-9]) {
    f.rect(x-5,bottom,x+5,bottom+15,W[1],I,2)
    f.line(x-2,bottom+5,x-2,bottom+13,W[3],2)
  }
  f.rect(left,y,right,bottom+7,W[2],I,3)
  f.rect(left+2,y+1,right-2,bottom-1,W[4])
  f.line(left+2,y+2,right-2,y+2,W[5],2)
  f.line(left+1,bottom,right-1,bottom,W[0],2)
  for(let x=left+12;x<right-3;x+=13) {
    f.line(x,y+1,x-2,bottom-1,W[2])
    f.line(x+1,y+2,x-1,bottom-2,W[5])
    f.dot(x+5,y+3,W[1])
  }
  for(const x of [left+5,right-5]) {
    f.rect(x-4,y-6,x+4,bottom+5,W[2],D,2)
    f.oval(x,y-7,5,3,W[5],W[0],2)
    f.line(x-2,y-3,x-2,bottom+2,W[4])
  }
}

function cliffPost(p) {
  const {line,path,poly,rect,window,bush,arch}=p
  // 斜切的白垩海崖和迎风弯向左侧的松树。屋舍错开屋脊，避让蛇形邮阶。
  poly([10,96,38,92,102,91,119,101,106,109,79,111,58,118,22,112,7,106],A[2],A[0])
  crag(p,92,102,23,69,N,-1)
  crag(p,66,108,23,68,N,1)
  crag(p,33,103,22,62,N,7)
  crag(p,18,104,10,33,N,6)
  crag(p,105,105,13,33,N,0)
  poly([20,54,32,45,83,36,107,46,104,54,76,60,35,61],L[2],D)
  path([20,54,39,58,79,56,104,51],L[4],2)
  path([36,51,34,43,22,37,24,31],I,6)
  path([36,51,34,43,22,37,24,31],W[3],3)
  path([31,41,39,34,38,29],W[1],3)
  for(const [x,y,r] of [[16,36,6],[23,32,8],[33,30,8],[38,34,5]]) bush(x,y,r)
  poly([39,28,86,24,102,31,102,48,88,53,39,51],S[4],I)
  poly([86,28,102,31,102,48,86,52],S[2],D)
  rect(45,11,51,25,S[3],I)
  rect(43,10,53,13,S[4],I)
  poly([35,31,48,17,89,15,103,29,86,35,35,35],B[2],I)
  poly([36,31,49,18,86,16,77,29],B[3])
  path([38,30,78,29,89,16,102,29],B[5])
  line(49,18,88,16,S[4])
  for(const x of [47,60,72]) {
    poly([x-5,29,x,20,x+5,29,x+4,33,x-4,33],S[4],I)
    window(x,25,1,30,B)
  }
  poly([77,33,89,16,103,31,102,37,89,31,78,36],S[4],D)
  path([76,32,89,14,104,31],I,4)
  path([76,32,89,14,104,31],B[3],2)
  window(90,24,2,31,B,true)
  for(const x of [47,58,81,95]) window(x,38,2,46,B)
  arch(69,36,7,54,W[1],D,2)
  line(69,41,69,51,W[3])
  for(const [x,y,r] of [[44,51,4],[56,54,3],[85,53,4],[102,50,3],[29,57,3]]) bush(x,y,r)
  for(const [x,y,h] of [[34,62,18],[30,70,14],[49,59,12],[91,57,21],[96,61,14],[80,60,11]]) {
    path([x,y,x-3,y+3,x-2,y+h*.48,x-7,y+h],N[4],3)
    line(x-2,y+2,x-5,y+9,N[5])
  }
  for(const [x,y,r] of [[87,68,3],[91,59,3],[29,66,3],[46,78,2]]) bush(x,y,r)
  for(const x of [40,52,64,76]) line(x,47,x+3,47,S[2])
  line(52,36,63,36,S[5])
  line(92,47,94,47,W[3])
  line(64,48,65,48,G[4])
  rect(74,35,78,38,S[3],D)
  const steps=[...bezier(69,54,74,61,54,66), ...bezier(54,66,33,72,60,78),
    ...bezier(60,78,94,84,81,95),...bezier(81,95,69,102,65,107)]
  stairTrail(p,steps,8,S,413)
  arch(39,88,9,105,W[0],K[2],2)
  path([30,105,38,92,47,105],W[4],2)
  line(33,99,45,99,W[3],2)
  const f=p.fine
  // 青瓦邮舍的挑窗、烟囱、门外铁灯和崖脚小洞。
  for(const x of [188,240,288]){
    f.path([x-22,113,x,80,x+20,111],D,4)
    f.path([x-22,111,x,79,x+20,110],B[4],2)
    f.line(x-17,123,x+14,123,B[1],2)
    f.line(x-14,125,x+11,125,B[5])
  }
  for(const [x,y] of [[184,62],[184,71],[384,116]]) notch(f,x,y,9)
  f.line(196,74,338,68,N[5],2)
  f.line(280,73,338,70,B[2])
  f.path([316,115,357,64,408,119],B[4],2)
  for(const x of [188,232,324,380]) {
    f.line(x-12,184,x+12,184,B[0],3)
    f.line(x-11,182,x+8,182,S[5])
    f.line(x-12,160,x-12,180,B[2],3)
    f.line(x+13,160,x+13,180,B[1],3)
  }
  joinery(f,276,148,24,63)
  lantern(f,307,158)
  f.line(261,203,288,203,S[2])
  f.path([97,165,126,181,139,197],W[1],3)
  f.path([109,152,134,165,141,181],W[5],2)
  for(const [x,y] of [[104,313],[141,282],[352,319],[388,370],[426,330]]) {
    f.path([x,y,x+7,y-5,x+12,y-4,x+22,y-13],N[1],2)
    f.line(x,y-2,x+7,y-7,N[4])
  }
  f.path([125,417,153,370,184,417],W[2],2)
  f.rect(138,400,154,415,W[2],I,2)
  f.line(140,402,152,413,W[4],2)
  f.rect(160,405,172,417,W[3],I)
  f.line(162,407,169,414,W[1],2)
  landing(p,114,301,413,255,11)
  for(const [x,y,w] of [[10,105,17],[37,111,20],[80,108,22],[96,104,18]]) wake(p,x,y,w)
}

function saltPool(p,x,y,rx,ry) {
  const {oval,line,path}=p
  oval(x,y+3,rx,ry,S[2],I)
  oval(x,y,rx,ry,S[4],D)
  oval(x,y,rx-3,ry-2,R[4],D)
  oval(x+1,y+1,rx-5,ry-3,P[4])
  oval(x-2,y+1,rx-9,ry-5,P[5])
  for(const dx of [-9,1,12]) {
    line(x+dx,y+ry-2,x+dx+1,y+ry+2,S[2])
    line(x+dx+1,y+ry-1,x+dx+2,y+ry,S[5])
  }
  path(loop(x,y,rx-4,ry-3,178,339),R[3])
  line(x-rx*.55,y-1,x+1,y-1,S[5])
  line(x+2,y+2,x+rx*.56,y+2,N[5])
  const f=p.fine, u=x*4, v=y*4
  f.path(loop(u,v,rx*4-6,ry*4-4,185,328),S[5],2)
  f.path(loop(u,v,rx*4-17,ry*4-10,36,160),P[5],2)
  for(const a of [12,30,48,72,103,147,169]) {
    const c=Math.cos(a*Math.PI/180),s=Math.sin(a*Math.PI/180)
    f.line(u+c*rx*4,v+s*ry*4,u+c*rx*4-1,v+s*ry*4+10,S[1])
  }
  f.path([u-rx*3,v+5,u-rx*2,v+9,u-rx,v+8,u-rx*.5,v+12],S[5])
  f.line(u+5,v-6,u+rx*.7,v-6,P[4],2)
  f.line(u+rx,v-4,u+rx*1.55,v-4,P[4])
  for(const dx of [0,13]) {
    f.line(u+rx*1.7+dx,v+4,u+rx*1.7+dx+5,v+4,N[5])
    f.line(u+rx*1.7+dx+2,v+2,u+rx*1.7+dx+2,v+6,N[5])
  }
}

function saltPan(p) {
  const {line,path,poly,rect,window,pillar,arch}=p
  // 晒盐城的形体由粉红卤池和半透明晶棱组成，下层盐棚的长檐压低。
  function crystals(x,y,r,h) {
    poly([x-r,y,x-r*.67,y-h*.47,x-r*.31,y-h*.76,x+1,y-h,x+r*.4,y-h*.78,
      x+r*.82,y-h*.35,x+r,y,x+r*.46,y+4,x-r*.21,y+5],N[4],I)
    poly([x+2,y-h+3,x+r*.39,y-h*.73,x+r*.76,y-h*.35,x+r-1,y,x+r*.42,y+2,x-1,y-3],P[4])
    poly([x-r+3,y-2,x-r*.6,y-h*.46,x+1,y-h+2,x-r*.28,y-h*.29],N[5])
    poly([x+r*.34,y-h*.58,x+r*.57,y-h*.45,x+r*.2,y-3,x+1,y-5],N[4])
    path([x-r*.41,y-h*.46,x-r*.08,y-h*.37,x+r*.27,y-h*.4],P[5])
    line(x-r*.55,y-h*.3,x-r*.48,y-h*.27,P[4],2)
    if(r<8) return
    const f=p.fine
    const shard=(a,b)=>[4*(x+a*r),4*(y-h*b)]
    f.poly([...shard(-.18,.76),...shard(.01,.97),...shard(.13,.71),...shard(-.1,.59)],N[5],N[3])
    f.poly([...shard(.01,.97),...shard(.27,.79),...shard(.13,.71)],P[5])
    f.path([...shard(-.47,.59),...shard(-.33,.52),...shard(-.35,.31),...shard(-.61,.29)],N[3])
    f.path([...shard(.31,.71),...shard(.18,.58),...shard(.35,.45)],P[5],2)
    if(r>15) {
      for(const [a,b] of [[-.26,.56],[.01,.75],[.22,.65],[-.53,.42]]) {
        const [u,v]=shard(a,b)
        f.poly([u-4,v,u,v-10,u+3,v,u,v+7],S[5],N[4])
        f.line(u-6,v,u+6,v,N[5])
      }
    }
  }
  crystals(48,70,38,60)
  crystals(23,72,16,28)
  rect(80,33,104,65,S[3],I)
  poly([80,33,92,19,105,32,108,36,78,36],B[1],I)
  line(92,20,84,33,B[4])
  window(92,40,3,48,W)
  crystals(104,71,14,31)
  poly([24,57,81,41,104,52,104,77,42,87,24,76],W[2],I)
  poly([24,58,45,66,45,86,24,77],S[2],I)
  arch(33,63,4,77,W[0],D)
  for(let i=0;i<3;i++) {
    const x=54+i*19,y=64-i*3
    arch(x,y,8,y+18,W[0],I)
    for(let j=0;j<2;j++) crystals(x-3+j*6,y+16,5,8)
    pillar(x-9,y-1,2,y+17,W)
  }
  poly([60,30,85,30,106,57,86,58],W[2],D)
  for(let k=2;k>=0;k--) {
    const i=(2-k)*7,j=(2-k)*8
    poly([21+i,52-j,65+i,44-j,78+i,56-j,34+i,65-j],A[1],I)
    poly([65+i,44-j,82+i,42-j,91+i,53-j,78+i,56-j],W[2],I)
    line(69+i,44-j,79+i,54-j,W[4],2)
    line(83+i,45-j,86+i,51-j,S[4])
    for(let l=0;l<6;l++) {
      line(28+i+l*6,54-j-l,36+i+l*6,62-j-l,A[2])
      line(28+i+l*6,53-j-l,32+i+l*6,57-j-l,A[4])
    }
    poly([24+i,53-j,64+i,46-j,67+i,49-j,26+i,56-j],A[3])
    line(33+i,63-j,76+i,55-j,A[4])
    line(22+i,52-j,66+i,44-j,S[4])
  }
  for(const [x,y,foot] of [[25,56,77],[41,63,78],[65,58,72],[85,56,70],[103,54,74]]) {
    line(x,y,x,foot,W[1],2)
    line(x-1,y,x-1,foot,W[4])
  }
  const f=p.fine
  // 晒架主梁逐层外挑。每列的斜瓦垄和瓦当随屋面倾斜。
  for(let j=0;j<3;j++) {
    const u=85+28*j,v=211-j*32
    for(let k=1;k<10;k++) {
      const x=u+k*17,y=v-k*3
      f.line(x,y,x+44,y+41,A[1],2)
      f.line(x+1,y+1,x+39,y+37,A[3])
      f.line(x+9,y+6,x+18,y+14,A[4])
      f.oval(x+45,y+43,4,3,A[1],D)
      f.line(x+43,y+42,x+46,y+42,A[4])
    }
    f.line(u+49,v+48,u+220,v+15,W[0],3)
    f.line(u+48,v+45,u+219,v+12,W[4])
    f.line(u+178,v-26,u+218,v+11,W[4],2)
  }
  for(const [x,y,d] of [[100,235,1],[164,257,1],[260,241,1],[340,225,1],[412,208,-1]]) {
    f.line(x,y+13,x+14*d,y,W[0],5)
    f.line(x,y+12,x+14*d,y-1,W[4],2)
    f.oval(x,y+13,2,2,G[3],W[1])
  }
  for(const [x,y] of [[201,285],[274,260],[349,247]]) {
    f.rect(x,y,x+16,y+16,W[2],W[0])
    f.line(x+2,y+3,x+13,y+14,W[4],2)
    f.line(x+1,y+1,x+14,y+1,S[3])
    f.rect(x+18,y+7,x+31,y+16,W[1],W[0])
    f.line(x+19,y+8,x+30,y+8,W[4])
  }
  joinery(f,138,264,14,40)
  lantern(f,171,277)
  saltPool(p,92,82,25,8)
  saltPool(p,46,89,29,10)
  saltPool(p,84,99,28,10)
  saltPool(p,45,110,30,9)
  crystals(20,96,13,21)
  crystals(35,99,9,12)
}


function beacons(p) {
  const {line,path,poly,rect,oval,arch,window,bush}=p
  // 灯道双塔，一座升在崖肩，一座收在海门。明黄光室是两座塔的共同标记。
  poly([8,99,32,86,99,94,118,102,103,113,42,116,14,107],A[1],B[0])
  crag(p,40,97,24,47,N,-2)
  crag(p,62,101,21,50,N,-1)
  crag(p,93,110,23,24,K,3)
  crag(p,16,98,9,22,K,2)
  poly([15,60,45,51,66,55,73,69,63,76,46,74,27,69,17,68],S[3],I)
  poly([15,50,33,44,45,42,45,55,16,63],S[3])
  for(let i=0;i<3;i++) {
    const x=21+i*10
    arch(x,52-i*1.75,5,64-i*2,B[0],S[4],2)
    line(x+3,55-i*1.75,x+3,63-i*2,S[1])
  }
  path([14,50,31,44,53,41],D,4)
  path([14,50,31,44,53,41],S[4],2)
  line(18,65,43,69,S[5],2)
  function lamp(x,y,r,h) {
    poly([x-r,y+h,x-r+3,y+20,x+r-3,y+20,x+r,y+h],S[4],I)
    poly([x+r*.15,y+h-1,x+r*.33,y+22,x+r-4,y+22,x+r-1,y+h-1],S[2])
    line(x-r+3,y+h-3,x-r+5,y+24,S[5],2)
    window(x,y+27,2,y+h-3,B,false)
    rect(x-r+2,y+9,x+r-2,y+22,G[3],I)
    for(let k=-1;k<=1;k++) line(x+k*(r-3)*.82,y+11,x+k*(r-3)*.82,y+20,W[1],2)
    oval(x-2,y+16,3,5,G[5],G[4])
    wallBand(p,x-r-1,y+20,r*2+2,S)
    oval(x,y+6,r,6,B[2],I)
    poly([x-r+1,y+9,x-r*.52,y+4,x-1,y+2,x-4,y+9],B[4])
    line(x-r+4,y+8,x-6,y+4,B[5])
    line(x+1,y+4,x+r-4,y+9,B[1])
    for(const end of [-1,1]) {
      line(x+end*(r-6),y+13,x+end*(r-6),y+19,G[1])
    }
    line(x-r,y+11,x+r,y+11,D,3)
    line(x-r,y+10,x+r,y+10,G[3])
    goldStud(p,x,y,2)
    oval(x,y+16,3,4,G[5],G[4])
    line(x-r,y+17,x-r-5,y+17,G[4])
    line(x+r,y+17,x+r+5,y+17,G[4])
    const f=p.fine
    const u=x*4,v=y*4,b=r*4
    // 灯室的弯玻璃、镜架和绕塔检修栏杆。
    f.path(loop(u,v+40,b-7,26,185,355),B[4],2)
    f.path(loop(u,v+40,b-11,23,187,285),B[5])
    for(const k of [-.65,-.32,.32,.65]) {
      f.path(bezier(u,v+12,u+b*k,v+18,u+b*k,v+37),B[1],2)
      f.line(u+b*k-3,v+26,u+b*k-3,v+34,B[4])
      f.line(u+b*k,v+49,u+b*k,v+78,G[1],2)
    }
    for(const s of [-1,1]) {
      f.rect(u+s*(b-8)-2,v+50,u+s*(b-8)+2,v+79,W[1],D)
      f.line(u+s*(b+7),v+62,u+s*(b+23),v+55,G[4],2)
    }
    f.oval(u,v+64,8,14,S[5],G[4])
    f.oval(u,v+64,4,10,G[5])
    for(const k of [-.84,-.57,-.27,.27,.57,.84]) f.line(u+k*b,v+75,u+k*b,v+84,K[1],2)
    f.line(u-b+1,v+74,u+b-1,v+74,K[1],3)
    f.line(u-b+3,v+73,u+b-3,v+73,G[3])
    f.line(u-b+5,v+79,u+b-5,v+79,W[1])
    for(const s of [-1,1]) {
      f.line(u+s*(b-5),v+101,u+s*(b-18),v+114,D,2)
      f.line(u+s*(b-7),v+101,u+s*(b-19),v+111,S[4])
    }
    for(const k of [29,34,40,47]) {
      if(k<h-3) line(x-r+5,y+k,x-r+8,y+k,S[3])
    }
  }
  lamp(56,9,15,53)
  bush(39,65,4)
  bush(21,70,3)
  bush(30,71,4)
  path([29,75,27,81,19,93],K[2],1)
  line(26,81,23,85,N[3],.5)
  line(43,75,36,88,N[5])
  line(45,79,39,95,N[4],2)
  line(60,94,58,101,N[4],2)
  for(const y of [37,59]) {
    line(44,y,68,y,S[2])
    line(44,y+1,56,y+1,S[5])
  }
  bush(63,65,4)
  const track=[...bezier(54,63,78,64,61,72),...bezier(61,72,31,81,60,86),...bezier(60,86,86,85,82,98)]
  stairTrail(p,track,8)
  lamp(94,61,10,38)
  path([78,99,100,101,110,105],S[4],3)
  const f=p.fine
  for(let k=0;k<4;k++) {
    const x=63+30*k,y=195-10*k
    f.line(x,y-1,x,y-19,D,3)
    f.line(x-1,y-4,x-1,y-17,S[5])
    f.oval(x,y-19,4,3,S[4],D)
  }
  f.path([58,177,88,167,131,154,161,146],W[1],3)
  f.path([58,175,88,165,131,152,161,144],S[5])
  for(const [x,y] of [[201,171],[249,191],[206,218],[354,357],[391,373]]) notch(f,x,y,12)
  f.line(214,158,214,225,S[3],2)
  f.line(240,151,240,229,S[1],2)
  coastRipples(f,[[102,406,32],[121,429,29],[192,444,13],[214,454,24],[275,430,33]])
  for(const [x,y,w] of [[10,102,17],[29,99,13],[45,108,21],[74,109,14],[95,111,16]]) wake(p,x,y,w)
}

// 群岛的星穹不是港约厅的腹栅拱闸。券洞下留一线亮海，主岛两岸层层外挑。
function starHarbour(p) {
  const {line,path,rect,poly,arch,oval,star,window,pillar,spire}=p
  poly([22,83,49,65,79,65,108,84,108,106,79,116,43,119,19,108],B[2],B[0])
  poly([32,101,64,72,90,94,78,99,89,106,64,115,45,113],A[2])
  arch(64,27,31,80,S[2],D,2)
  arch(64,51,21,86,B[0],D)
  arch(64,57,17,86,B[2],S[1])
  poly([48,74,60,70,68,70,81,75,82,86,48,86],B[3])
  line(51,78,78,78,B[5],2)
  for(let i=-3;i<=3;i++) window(64+i*8,39,3,50,S,true)
  wallBand(p,33,47,62)
  path(loop(64,72,22,21,180,360),D,5)
  path(loop(64,72,22,21,180,360),S[4],3)
  for(let a=195;a<=345;a+=15) {
    const t=a*Math.PI/180
    line(64+20*Math.cos(t),72+19*Math.sin(t),64+23*Math.cos(t),72+22*Math.sin(t),S[2])
  }
  // 航道尽头仅留远礁和灯影，拱心到两岸的间距保持敞开。
  poly([48,77,48,71,52,68,54,73,57,70,61,77],B[1])
  poly([72,76,76,72,77,69,80,70,80,77],B[1])
  star(64,52,6,G)
  // 扁阔的靛金穹顶，八分瓣双层拱肋和顶星
  poly([33,37,...loop(64,36,30,20,180,360),95,37],B[2],I,2)
  path(loop(64,36,28,18,180,270),B[4],2)
  poly([63,17,78,23,89,36,73,36,71,25],B[1])
  for(const end of [40,51,64,77,88]) {
    const pts=bezier(64,16,(64+end*3)*.25,20,end,35)
    path(pts,G[1],2)
    path(pts,G[3])
    line(end-1,31,end-1,34,G[5])
  }
  const f=p.fine
  // 各瓣穹顶的鎏金压边和细铆点。弧形瓦缝仅在顶内的蓝釉上断续显露。
  for(const [y,w,h] of [[84,60,5],[94,80,6],[107,96,7],[121,106,8],[132,112,8]]) {
    const seam=bezier(256-w,y,256,y-h,256+w,y,320)
    for(let j=0;j<seam.length;j+=2) {
      const x=Math.round(seam[j]), y1=Math.round(seam[j+1])
      if(B.slice(1,4).includes(f.get(x,y1))) f.dot(x,y1,B[1])
      if(f.get(x,y1+1)===B[2]) f.dot(x,y1+1,B[3])
    }
  }
  for(const u of [160,204,256,308,352]) {
    const ribs=bezier(256,64,(256+u*3)*.25,80,u,140,32)
    f.path(ribs,G[2],3)
    f.path(ribs.map((v,j)=>j%2?v:v-1),G[5])
    for(let n=22;n<ribs.length;n+=14) f.oval(ribs[n],ribs[n+1],2,2,G[4],G[1])
  }
  wallBand(p,31,35,66,G)
  star(64,13,8,G,8)
  for(const dir of [-1,1]) {
    const x=n=>64+dir*n
    tiedFlag(p,x(40),29,17,P,dir)
    for(let k=0;k<3;k++) {
      const u=x(29+k*9),y=43+12*k
      rect(u-10,y+3,u+10,y+34,S[3],I)
      if(dir>0) rect(u+3,y+5,u+9,y+34,S[2])
      spire(u,y-13,11,19,P)
      wallBand(p,u-11,y+6,22)
      for(const i of [-5,4]) window(u+i,y+11,2,y+21,S)
    }
    const quay=[x(23),69,x(52),82,x(52),105,x(20),96]
    poly(quay,dir>0?S[3]:S[2],D)
    line(x(22),68,x(53),81,D,5)
    line(x(22),68,x(53),81,S[4],3)
    line(x(22),67,x(53),80,S[5])
    for(let k=0;k<3;k++) {
      const u=x(25+10*k),v=74+4*k
      arch(u,v,4,v+17,P[0],S[4])
      line(u+2,v+5,u+2,v+15,P[1])
      line(u-1,v+5,u-1,v+13,P[2])
      line(u-1,v+6,u-1,v+8,G[3])
      pillar(u+dir*5,v-2,1,v+19)
    }
    poly([x(17),92,x(51),103,x(23),114,x(17),112,x(36),104,x(17),98],S[2],D)
    path([x(17),93,x(45),103,x(22),112],S[4],3)
    for(const m of [19,30]) {
      const v=m===19?109:105
      rect(x(m)-2,v-4,x(m)+2,v+3,S[3],D)
      goldStud(p,x(m),v-4)
    }
  }
  for(const d of [-1,1]) {
    const at=x=>256+d*x
    // 海门拱内勾勒远礁的背光面。近景两岸各有一排回廊和斜接泊柱的细缆。
    const x=at(54)
    f.path([x,295,x-d*8,288,x-d*13,293,x-d*19,284],B[3],2)
    f.line(at(13),317,at(42),317,A[4])
    f.line(at(19),321,at(45),321,B[1])
    f.line(at(20),325,at(32),325,B[4])
    f.path(loop(256,287,78,74,d<0?183:280,d<0?260:357),S[1],2)
    f.path(loop(256,287,74,71,d<0?184:280,d<0?260:356),S[4])
    for(let n=0;n<3;n++) {
      const u=at(99+40*n),v=294+n*16
      f.path(loop(u,v+18,13,15,180,360),P[3],2)
      lantern(f,u,v+19)
      f.line(u-13,v+50,u+13,v+50,S[2],2)
      f.line(u-11,v+52,u+11,v+52,S[4])
      f.line(u-9,v+39,u-9,v+49,W[3])
      f.line(u+9,v+39,u+9,v+49,W[3])
    }
    for(const [j,k] of [[106,298],[150,317],[182,329]]) {
      const b=at(j)
      f.line(b,k-30,b,k-24,G[1])
      f.oval(b,k-27,3,3,G[4],G[1])
    }
    rope(f,at(74),423,at(98),432,at(122),408)
    f.line(at(69),385,at(153),415,S[1],2)
    for(let a=0;a<6;a++) {
      const u=at(84+12*a),v=385+4*a
      f.line(u-2*d,v-6,u+4*d,v+3,S[2])
    }
    f.line(at(77),449,at(98),442,A[4],2)
  }
  coastRipples(f,[[196,349,25],[243,358,19],[270,391,13],[225,414,20],[279,425,15],[221,438,32]])
  for(const [x,y,w] of [[53,81,17],[60,92,16],[49,99,13],[57,109,20],[45,114,16]]) wake(p,x,y,w)
}

// 灰帆港的大三角帆由压风弧线塑形，独礁在另一侧形成第二个高点。
function greySail(p) {
  const {line,path,rect,poly,arch,window,star}=p
  poly([7,96,38,91,106,90,119,100,105,111,67,117,26,113,8,106],B[2],B[0])
  crag(p,96,97,16,80,K,-6)
  crag(p,112,98,9,49,K,-5)
  crag(p,79,87,13,50,K,4)
  path([90,19,89,37,93,56,90,68],K[4],2)
  path([95,36,95,49,99,72],K[0],2)
  line(82,46,84,32,K[3])
  line(98,59,98,48,K[4])
  path([107,74,108,63,112,58],K[3],2)
  line(110,75,114,82,K[0])
  tiedFlag(p,90,7,17,P)
  rect(88,24,92,26,K[2],K[0],.5)
  line(88,24,91,24,K[5],.5)
  poly([49,71,82,67,101,78,99,98,56,104],S[2],I)
  poly([54,68,72,45,89,71,85,98,54,98],S[3],I)
  for(const x of [59,82,93]) window(x,75,3,88,W,true)
  arch(71,76,6,98,W[1],D,2)
  line(71,81,71,97,W[3])
  poly([69,45,93,52,108,76,84,73],P[2],I,2)
  for(let j=0;j<4;j++) {
    line(74+j*3,50+j*6,93+j*3,55+j*6,P[3])
    line(82+j*3,53+j*6,86+j*3,54+j*6,P[4])
  }
  path([51,74,71,45,88,74],I,5)
  path([51,73,71,45,88,73],W[4],3)
  path([53,72,71,48,87,72],W[1])
  path([58,72,82,72,71,55,71,71],W[2],2)
  for(const [x,y] of [[57,76],[77,74],[88,72],[94,73]]) line(x,y,x,y+15,W[1])
  line(58,75,85,75,W[4])
  line(89,89,97,89,W[4])
  line(66,66,69,61,S[5])
  line(66,94,75,94,W[3])
  goldStud(p,73,88)
  rect(85,93,108,98,W[2],I)
  for(const x of [87,96,105]) rect(x-1,97,x+1,104,W[1],I)
  // 船腹压低，青灰白帆受风向左弓出，金星绣在最亮的帆肚上。
  path([15,89,52,16,63,91],D,1.5)
  line(53,15,53,99,I,4)
  line(52,15,52,97,W[4],2)
  const cloth=[...bezier(50,21,37,48,8,81), ...bezier(8,81,33,74,49,87), ...bezier(49,87,44,52,50,21)]
  poly(cloth,N[3],D,2)
  poly([...bezier(46,33,41,54,43,75), ...bezier(43,75,29,71,15,77)],N[4])
  path(bezier(47,29,32,64,11,79),N[5],2)
  path(bezier(48,31,43,49,46,81),N[2],2)
  path(bezier(46,35,36,52,33,74),N[5])
  path([8,81,28,78,50,87],W[2],2)
  path(bezier(44,37,38,60,42,81),N[2])
  path(bezier(22,63,26,66,40,70),N[3])
  path(bezier(15,75,28,70,44,77),N[3])
  star(34,61,8,G)
  poly([9,88,25,92,48,92,69,87,59,101,46,106,27,105,17,99],W[2],I,2)
  path([11,89,27,94,49,94,66,89],G[3],2)
  path([20,98,28,101,45,101,58,97],W[4])
  for(const x of [28,37,46]) goldStud(p,x,97)
  const f=p.fine
  // 风帆三组拼缝随鼓起的帆肚转弯，转角补强布和绳圈分别落针。
  for(const [x,y,u,v,endX,endY] of [[86,265,112,278,158,286],[55,303,104,287,175,314],
                                      [131,211,149,218,164,223],[157,161,164,172,165,192]]) {
    const seam=bezier(x,y,u,v,endX,endY,45)
    f.path(seam,N[2])
    f.path(seam.map((n,i)=>i%2?n-2:n),N[5])
    for(let j=6;j<seam.length;j+=8) f.line(seam[j],seam[j+1]-3,seam[j]+1,seam[j+1]+2,N[2])
  }
  f.path(bezier(184,143,143,229,117,299),N[3])
  f.poly([48,311,68,300,64,309],N[3],N[1])
  f.line(54,309,63,306,N[5])
  f.path([42,320,62,317,85,315],W[4],2)
  f.oval(135,244,17,17,null,G[2])
  f.oval(135,244,19,19,null,N[5])
  rope(f,206,72,187,209,194,335)
  rope(f,41,323,49,343,64,361)
  rope(f,207,72,235,202,251,354)
  for(let y=113;y<338;y+=39) {
    f.line(203,y,214,y+2,W[1],2)
    f.line(203,y+3,214,y+5,W[5])
  }
  for(let k=0;k<3;k++) {
    const y=375+k*10
    f.path(bezier(63+k*9,y,135,y+38,245-k*8,y-1),W[1])
  }
  f.path([64,367,109,377,193,377,253,361],G[5],2)
  for(const x of [112,148,184]) f.oval(x,388,5,5,B[2],G[1])
  joinery(f,284,306,18,83)
  lantern(f,314,332)
  f.path([243,272,283,221,319,273],S[3],2)
  f.line(251,277,314,277,W[1],2)
  for(let j=0;j<4;j++){
    const x=315+j*10,y=204+j*23
    for(let t=0;t<4;t++) {
      const u=x+t*14
      f.line(u,y+t*5,u+4,y+t*5+7,P[1])
    }
  }
  for(const x of [351,382,417]) f.line(x,379,x+2,391,W[4],2)
  coastRipples(f,[[151,442,32],[236,416,28],[282,438,34],[343,430,19],[172,453,24]])
  for(const [x,y,w] of [[9,99,16],[24,106,26],[48,105,19],[80,108,25],[93,103,17]]) wake(p,x,y,w)
}

function reefTower(p) {
  const {line,path,poly,rect,oval,arch,window,star,pillar}=p
  // 星盘外圈倾转，塔身落在错落黑礁上。长白阶朝石库折回。
  poly([8,103,32,87,89,90,118,103,109,111,79,116,39,115,11,110],A[2],A[0])
  crag(p,65,110,28,65,K,4)
  crag(p,36,109,16,47,K,5)
  crag(p,93,107,18,54,K,-2)
  crag(p,111,108,9,34,K,-4)
  crag(p,18,108,10,30,K,1)
  poly([39,54,57,43,89,48,92,66,72,73,46,71],S[2],I)
  rect(43,42,86,63,W[2],I)
  for(const x of [51,65,79]) {
    arch(x,45,6,62,P[0],W[0])
    window(x,50,3,59,S)
    pillar(x-6,46,1,63,W)
  }
  pillar(85,46,1,63,W)
  wallBand(p,38,62,53,W)
  poly([34,46,47,38,64,25,82,38,95,46,78,50,46,50],P[2],I,2)
  poly([37,45,51,38,63,27,55,45,47,49],P[4])
  poly([66,28,81,42,92,45,74,48],P[1])
  for(const x of [40,53,75,89]) path(bezier(64,27,66,34,x,46),G[2])
  line(42,47,86,47,G[3])
  // 瓦垄排在星环下面，交叉处让黄铜圆环遮住瓦面。
  for(const dir of [-1,1]) {
    for(const w of [14,28,40,55,71]) {
      p.fine.path(bezier(256,114,256+dir*w*.42,152,256+dir*w,183),P[1],2)
      p.fine.path(bezier(256,112,256+dir*w*.44,150,256+dir*w,181),P[4])
    }
  }
  // 双环观星仪的斜轴穿过外环和小金星。
  line(64,28,64,37,W[2],3)
  oval(64,21,13,12,null,I,4)
  oval(64,21,13,12,null,G[3],2)
  path([51,19,54,13,60,10,65,9],G[5])
  const ring=[]
  for(let i=0;i<=360;i+=1) {
    const a=i*Math.PI/180
    ring.push(64+16*Math.cos(a)+2*Math.sin(a),20-6*Math.cos(a)+4*Math.sin(a))
  }
  path(ring,D,3)
  path(ring,G[2])
  line(54,33,74,8,D,3)
  line(54,33,74,8,G[3])
  star(64,20,6,G)
  for(const [x,y,h] of [[34,67,16],[93,62,20],[68,69,10],[21,84,15],[111,79,14]]) {
    path([x,y,x-2,y+h*.36,x+1,y+h*.32,x-1,y+h],K[3],2)
    line(x,y+1,x-2,y+5,K[4])
  }
  for(const x of [39,90]) {
    line(x,44,x,54,G[1])
    goldStud(p,x,54)
  }
  for(const [x,y] of [[35,88],[97,81],[74,73],[25,95]]) p.bush(x,y,2)
  const track=[...bezier(57,66,34,73,51,80),...bezier(51,80,79,86,65,94),...bezier(65,94,46,100,55,107)]
  stairTrail(p,track,7,S,427)
  arch(84,87,11,108,W[0],S[2],2)
  arch(84,91,7,107,W[2],I)
  for(const x of [80,84,88]) line(x,95,x,106,W[1])
  line(78,99,90,99,K[0])
  goldStud(p,86,101)
  const f=p.fine
  // 以外环弧长等分刻度，斜置的黄铜游环另施一道高光。
  for(let a=0;a<360;a+=10) {
    const t=a*Math.PI/180, c=Math.cos(t), s=Math.sin(t)
    const r=a%30===0?9:5
    f.line(256+52*c,84+48*s,256+(52-r)*c,84+(48-r)*s,G[1],a%30===0?2:1)
  }
  for(const [x,y] of [[211,62],[274,41],[301,103],[239,127]]) {
    f.oval(x,y,4,4,G[3],G[0])
    f.oval(x-1,y-1,2,2,G[5])
  }
  f.path(ring.map((n,i)=>n*4-(i%2?3:0)),G[4],2)
  f.line(219,131,295,31,G[4])
  f.oval(256,80,7,7,A[2],G[5],2)
  f.oval(254,78,2,2,A[5])
  for(const d of [-1,1]) {
    const at=x=>256+d*x
    f.line(at(22),143,at(27),144,P[3])
    f.line(at(49),161,at(55),163,P[3])
    f.line(at(80),173,at(91),177,G[4])
    f.line(at(87),203,at(87),242,W[4])
    f.line(at(61),215,at(61),231,G[4])
    const x=at(104)
    f.oval(x,217,6,7,G[5],G[2])
    f.line(x-4,228,x+4,228,W[2],2)
    f.line(x,228,x,235,G[3],2)
  }
  f.path([166,190,222,197,282,197,346,189],G[3],2)
  joinery(f,336,365,26,63)
  lantern(f,376,392)
  for(let a=190;a<360;a+=20) {
    const t=a*Math.PI/180,c=Math.cos(t),s=Math.sin(t)
    f.line(336+39*c,392+39*s,336+46*c,392+46*s,S[1])
    f.line(335+39*c,392+39*s,335+46*c,392+46*s,S[4])
  }
  landing(p,186,389,427,221,8)
  coastRipples(f,[[67,422,15],[140,434,15],[284,454,21]])
  for(const [x,y,w] of [[8,105,17],[29,110,16],[66,114,19],[98,107,17]]) wake(p,x,y,w)
}


function shipyard(p) {
  const {rect,arch,path,line,window,poly,pillar,steps,oval}=p
  // 上方是吊船龙门，侧院展开剖开的龙骨。顺滑道下水的方向保留斜角。
  poly([13,99,26,88,108,87,120,104,98,114,66,120,24,115,9,108],A[2],A[0])
  poly([14,65,74,53,109,75,109,98,67,111,13,101],S[2],I)
  for(let i=0;i<4;i++) {
    const x=27+i*13,y=82+i*4
    arch(x,y,5,y+18,W[0],S[4])
    line(x-2,y+5,x-2,y+15,S[1])
  }
  steps(40,93,5,13,21,S)
  rect(12,39,53,85,W[2],I,2)
  rect(14,51,39,83,S[3],D)
  rect(21,15,29,36,S[3],I)
  wallBand(p,19,12,12)
  for(const x of [22,34]) window(x,53,4,66,W,true)
  arch(26,70,6,84,D,I)
  poly([7,47,27,24,59,35,70,58,36,51],P[2],I)
  poly([28,25,59,36,68,56,44,46],P[1])
  path([7,47,27,24,61,34],I,3)
  path([8,47,27,24,59,34],P[4])
  path([8,47,35,49,46,46],W[4],2)
  line(17,39,27,28,P[5])
  for(const y of [34,39,44]) {
    line(32-y*.4,y,28,y+2,P[3])
    line(32-y*.4,y,35-y*.4,y,P[4])
  }
  for(const y of [52,68,83]) line(13,y,38,y,W[1])
  for(const k of [12,27,39]) line(k,50,k,82,W[1],2)
  for(const x of [44,104]) {
    pillar(x,20,4,x===44?73:92,W)
    line(x,25,x===44?60:88,17,W[0],6)
    line(x,25,x===44?60:88,17,W[4],2)
    goldStud(p,x,29)
  }
  poly([39,10,109,15,109,23,39,18],W[3],I,2)
  line(41,11,108,16,W[5],2)
  line(41,16,108,21,W[1])
  goldStud(p,70,15,2)
  line(73,21,73,41,W[0],3)
  line(73,21,73,41,G[3])
  oval(73,39,4,5,W[2],D)
  line(77,20,77,38,W[2])
  line(76,20,76,38,W[4])
  oval(73,39,2,3,W[4],D)
  for(const x of [51,57,96]) line(x,13+(x-40)*.1,x,17+(x-40)*.1,W[1])
  poly([50,49,58,54,69,55,84,50,94,60,74,69,55,65],P[2],D)
  path([54,54,63,58,78,56,86,53],P[4],2)
  poly([42,48,65,59,93,66,108,62,98,87,72,96,50,84],W[1],I)
  poly([43,53,58,64,75,70,103,67,98,77,71,78,47,68],W[0])
  path([39,49,57,60,87,68,110,63],I,4)
  path([39,49,57,60,87,68,110,63],W[4],2)
  for(let i=0;i<8;i++) {
    const x=44+i*7,y=52+i*2.5
    const rib=bezier(x,y,x-4,y+19,x+10,79+i*2)
    path(rib,I,5)
    path(rib,W[3],3)
    path(rib.map((v,k)=>k%2?v:v-1),G[3])
    line(x-2,y,x+1,y,W[5])
  }
  path([44,73,60,83,97,95,109,87],I,5)
  path([44,73,60,83,97,95,109,87],W[3],3)
  line(57,80,97,93,W[5])
  for(const x of [73,85,97]) {
    line(x-5,92,x+7,105,W[0],5)
    line(x-6,91,x+6,105,W[4],2)
  }
  const f=p.fine
  // 吊梁的榫卯、槽轮、缆索与船身横肋，各按自己的曲线走向落笔。
  for(const x of [176,416]) {
    const y=x===176?44:63
    f.rect(x-18,y+3,x+18,y+31,W[1],I)
    f.rect(x-12,y+6,x+12,y+26,W[3],W[0])
    f.oval(x,y+15,6,6,G[3],W[0],2)
    f.oval(x-1,y+14,3,2,G[5])
    for(let i=0;i<3;i++) {
      f.line(x-16,y+65+i*6,x+14,y+60+i*6,W[0],4)
      f.line(x-16,y+64+i*6,x+14,y+59+i*6,W[4])
    }
    f.line(x+6,y+90,x+6,y+149,W[0],2)
    f.line(x+8,y+95,x+8,y+130,W[3])
  }
  f.path([199,54,263,60,290,64,356,68,394,68],W[2],2)
  f.path([203,51,257,57,290,59,322,60],W[4])
  f.oval(293,159,11,17,K[1],I,3)
  f.oval(293,159,8,13,W[3],G[3])
  f.oval(293,159,5,8,K[2],K[0])
  f.line(292,154,292,161,K[4],2)
  // 索套从滑轮下的吊环斜拉到两道船肋，受力方向通过吊环中心。
  f.line(293,174,293,187,I,9)
  f.line(292,174,292,187,G[3],4)
  f.oval(293,195,10,10,null,I,8)
  f.oval(293,195,10,10,null,G[3],4)
  f.path(loop(293,195,9,9,185,280),G[5],2)
  for(const [x,y] of [[203,218],[372,270]]) {
    const dx=Math.sign(x-293)
    const anchor=293+dx*7
    rope(f,anchor,202,(anchor+x)*.5,(202+y)*.5,x,y)
    for (let dy=0;dy<9;dy+=4) {
      f.line(x-7,y+dy,x+7,y+dy+2,D,5)
      f.line(x-7,y+dy,x+7,y+dy+2,G[4],2)
    }
  }
  for(let i=0;i<8;i++) {
    const x=176+28*i,y=208+10*i
    const curve=(dx,dy)=>bezier(x+dx,y+dy,x-16+dx,y+76+dy,x+40+dx,316+i*8+dy)
    f.path(curve(3,3),W[1],2)
    f.path(curve(-3,5),W[4])
    f.line(x-6,y+2,x+6,y+2,S[5],2)
    f.line(x-3,y+8,x+4,y+8,W[1])
    for(const t of [.18,.78]) {
      const r=curve(0,0),m=Math.round(t*(r.length-2)/2)*2
      f.oval(r[m],r[m+1],3,3,K[2],W[0])
      f.dot(r[m]-1,r[m+1]-1,K[4])
    }
  }
  for(const [x,y] of [[91,365],[218,400],[269,435]]) {
    f.line(x,y,x,y+17,S[1])
    f.line(x+1,y,x+1,y+16,S[4])
  }
  for(const x of [69,139]) {
    f.line(x-5,260,x+3,260,W[5])
    f.line(x-4,302,x-4,319,W[3])
  }
  f.line(79,292,120,292,W[3])
  joinery(f,104,280,18,50)
  f.line(99,346,99,393,W[3])
  f.line(103,346,103,395,W[1],2)
  f.line(97,356,123,356,W[2],3)
  f.line(97,379,123,379,W[2],3)
  f.line(96,358,121,378,W[2],3)
  lantern(f,152,295)
  coastRipples(f,[[60,427,31],[223,448,32],[303,430,23],[408,414,28],[331,447,11]])
  for(const [x,y,w] of [[10,106,19],[54,112,22],[74,108,17],[93,106,23]]) wake(p,x,y,w)
}

function nameCloister(p) {
  const {rect,path,line,poly,arch,star,pillar,steps,window,spire}=p
  // 三券廊。中央留一道远海，阶前两列铭碑与石廊共用紫灰石材。
  poly([12,99,49,88,99,90,117,103,90,112,50,115,16,106],B[2],I)
  for(const [x,y,r,h] of [[29,95,18,35],[19,105,12,28],[100,95,17,33],[111,101,10,28]]) crag(p,x,y,r,h,K)
  poly([18,69,103,65,105,89,80,97,47,96,20,86],K[2],I)
  rect(21,45,107,79,N[2],I)
  rect(28,47,100,52,N[1])
  for(const [x,w,y] of [[35,9,54],[64,14,42],[93,9,54]]) {
    arch(x,y,w,79,P[0],I,2)
    path(loop(x,y+w,w+1,w+1,180,360),N[4],2)
    path(loop(x,y+w,w-1,w-1,180,360),N[1])
    if(x===64) {
      rect(x-13,65,x+13,79,B[2])
      rect(x-13,66,x+13,69,B[3])
      line(x-12,67,x+12,67,N[4])
      line(x-3,71,x+6,71,B[4])
      star(x,58,4,N,4)
    }
  }
  for(const x of [21,46,82,107]) {
    pillar(x,x===21||x===107?48:43,3,81,N)
    line(x+2,55,x+2,77,P[1])
  }
  for(const x of [32,96]) {
    poly([x-15,48,x-9,33,x+10,33,x+15,48],P[2],I)
    for(const k of [35,39,43]) line(x-8,k,x+10,k,P[3])
    line(x-15,48,x+15,48,N[4],2)
  }
  poly([37,50,44,36,64,19,83,36,91,50,77,49,64,39,51,49],P[2],I)
  path([38,49,64,20,90,49],I,5)
  path([38,49,64,20,90,49],N[3],3)
  path([40,47,64,20,88,47],N[5])
  path([49,45,64,29,79,45],P[4])
  path([53,47,64,35,75,47],P[3])
  for(const x of [25,32,39,88,95,102]) {
    line(x,35,x-2,44,P[1])
    line(x+1,35,x,40,P[4])
  }
  star(64,19,13,N,8)
  goldStud(p,64,19,2)
  for(const x of [47,81]) spire(x,26,5,16,P)
  for(const x of [34,94]) {
    path(loop(x,67,6,7,185,350),P[2])
    line(x,59,x,66,G[2])
    star(x,68,3,G)
    line(x-3,76,x+3,76,P[2])
  }
  steps(64,80,14,25,33,N)
  for(const dir of [-1,1]) {
    const x=n=>64+dir*n
    const ridge=[x(28),81,x(32),91,x(44),104,x(44),111,x(27),117,x(20),109,x(22),96]
    poly(ridge,K[2],I)
    line(x(28),83,x(27),109,N[3],3)
    for(const [u,y,r] of [[27,72,5],[38,78,6],[32,93,7]]) {
      const v=x(u)
      arch(v,y,r,y+16,N[3],I)
      arch(v,y+2,r-2,y+14,K[1],D)
      star(v,y+8,3,P)
      rect(v-r-1,y+14,v+r+1,y+17,N[2],D)
      line(v-r,y+15,v+r,y+15,N[4])
      // 刻纹是横竖短线，不替尚未命名的人物虚构文字。
      const f=p.fine,a=4*v,b=4*y
      f.path(loop(a,b+4*r,r*4-4,r*4-4,183,352),N[5])
      f.line(a-r*4+3,b+4*r,a-r*4+3,b+55,N[4])
      for(const [z,l] of [[43,6],[47,8],[51,5]]) {
        f.line(a-l,b+z,a+l,b+z,K[3])
        f.dot(a-2,b+z,K[1])
      }
      f.line(a-5,b+24,a,b+19,N[4])
      f.line(a+5,b+24,a,b+19,N[3])
    }
  }
  const f=p.fine
  // 夜海被三券和悬灯框起，拱腹是交错的薄银、紫石。
  f.poly([207,262,214,254,219,255,226,247,238,260,246,265,207,265],B[1])
  f.poly([264,266,276,253,281,256,286,251,305,262,305,266],B[1])
  f.path([212,257,218,257,226,249,230,256],B[3])
  f.path([275,258,277,256,282,259,287,254],B[3])
  f.line(219,268,241,268,B[4])
  f.line(270,269,293,269,B[4])
  for(const [x,y] of [[231,208],[242,224],[273,201],[288,223],[264,246]]) {
    f.line(x-2,y,x+2,y,N[4])
    f.line(x,y-2,x,y+2,N[4])
  }
  f.line(215,288,248,288,B[4])
  f.line(267,294,294,294,B[4],2)
  f.line(259,304,281,304,B[1])
  f.line(243,312,270,312,B[3])
  f.path(loop(256,222,51,50,183,357),P[2],2)
  f.path(loop(256,223,49,47,188,352),N[3])
  for(let a=195;a<355;a+=15) {
    const t=a*Math.PI/180
    f.line(256+50*Math.cos(t),222+49*Math.sin(t),256+56*Math.cos(t),222+55*Math.sin(t),N[2])
  }
  for(const d of [-1,1]) {
    const x=256+d*120
    f.path(loop(x,258,25,32,184,355),N[3],2)
    f.line(x,234,x,255,G[2],2)
    for(const y of [238,245,252]) f.oval(x,y,2,3,null,G[3])
    f.path([x-9,271,x,258,x+9,271,x,283,x-9,271],N[4],2)
    f.line(x,267,x,276,G[5])
    const u=256+d*70
    f.line(u,185,u,274,P[1],2)
    f.line(u-1,185,u-1,274,N[5])
    f.line(256+d*8,136,256+d*63,190,P[4],2)
    f.line(256+d*12,136,256+d*26,149,P[5])
    for(let j=0;j<4;j++) {
      const a=x-26+j*15
      f.line(a,146,a-5,170,P[1])
      f.line(a+1,146,a-4,170,P[3])
    }
  }
  f.oval(256,76,17,17,null,N[4])
  f.oval(256,76,9,9,null,G[4])
  for(let i=0;i<8;i++) {
    const x=256+32*Math.cos(i*Math.PI/4),y=76+32*Math.sin(i*Math.PI/4)
    f.line(256,76,x,y,N[5])
  }
  goldStud(p,64,19,2)
}

function backwater(p) {
  const {line,path,poly,rect,oval,arch,bush,wheel}=p
  // 赭红砂岩内凹成回水弯，外缘以木轮吊臂和吊篮为视线落点。
  poly([12,45,36,23,70,19,106,43,119,76,103,104,69,117,37,111,15,94],A[2],I)
  poly([22,65,47,54,74,58,101,76,103,94,78,95,53,83,29,79],A[3])
  const cliff=[9,54,18,30,31,27,39,17,58,19,74,10,88,15,93,27,107,29,116,44,118,77,
    103,86,89,72,79,58,60,50,41,48,28,58,16,69]
  poly(cliff,T[2],I,2)
  poly([11,52,20,32,32,29,40,20,54,21,33,34,24,48,20,63],T[3])
  poly([37,38,49,26,71,15,89,19,74,21,59,28,53,43],T[4])
  poly([82,27,96,33,106,32,115,45,107,43,103,58,92,52],T[3])
  path([20,33,36,30,41,22,52,21],T[4],2)
  path([100,40,105,52,109,53,113,66],T[1],2)
  for(const [x,y,w] of [[34,36,8],[53,30,9],[75,34,10],[94,46,8],[105,61,7]]) {
    arch(x,y,w,y+19,T[0],T[4],2)
    arch(x,y+4,w-3,y+18,I,T[1])
    line(x-3,y+15,x+3,y+15,W[3],2)
  }
  const ledge=[18,66,...bezier(18,66,46,40,73,56),...bezier(73,56,94,65,104,83)]
  path(ledge,W[0],6)
  path(ledge,S[3],3)
  path(ledge.map((v,i)=>i%2?v-1:v),S[4])
  for(const [x,y] of [[69,49],[87,58],[102,69]]) {
    poly([x-9,y,x+5,y-1,x+9,y+5,x-10,y+6],R[2],D)
    line(x-6,y+1,x+5,y,R[4])
  }
  for(const [x,y,h] of [[17,43,15],[26,34,9],[40,26,7],[88,23,9],[108,41,11],[114,63,7]]) {
    line(x,y,x-4,y+h,T[1],2)
    line(x-1,y,x-5,y+h-2,T[4])
  }
  for(const [x,y,r] of [[30,28,5],[42,21,4],[91,26,5],[106,36,4],[111,79,5]]) bush(x,y,r)
  poly([8,82,29,73,56,87,54,103,25,109,8,99],T[2],I)
  poly([8,82,35,74,55,86,31,94],S[3],D)
  for(const [x,y] of [[19,91],[35,94],[49,90]]) arch(x,y,4,y+10,W[0],S[3])
  path([20,83,64,55,76,58],I,6)
  path([20,83,64,55,76,58],W[3],4)
  line(21,80,63,54,G[3])
  line(34,76,55,89,W[0],4)
  line(35,76,56,88,W[3],2)
  wheel(29,77,17,W)
  poly([66,81,82,81,80,90,68,90],W[3],I)
  for(const x of [70,74,78]) line(x,82,x,89,W[1])
  line(67,83,81,83,G[3])
  poly([118,82,112,101,94,110,80,114,68,118,53,116,77,107,97,95],T[2],I)
  path([59,114,74,108,89,102,105,90,116,84],T[4],2)
  for(const [x,y,r] of [[109,93,8],[98,102,7],[83,110,6],[17,103,7]]) {
    crag(p,x,y,r,r*1.6,T,2)
  }
  bush(105,98,4)
  bush(22,102,4)
  line(52,61,61,56,W[5])
  line(75,71,75,74,W[4])
  const f=p.fine
  // 洞口收进岩层的暖反光。层层细梁的方向随河弯变化。
  for(const [x,y,r] of [[136,144,32],[212,120,36],[300,136,40],[376,184,32],[420,244,28]]) {
    f.path(loop(x,y+r,r+5,r+6,190,350),T[4],2)
    f.path(loop(x,y+r,r+9,r+8,196,254),T[1])
    f.path(loop(x,y+r,r-7,r-7,180,350),T[2],2)
    f.line(x-r+11,y+r+1,x-r+11,y+57,T[3],2)
    lantern(f,x,y+r+5)
    f.line(x-r+3,y+62,x+r-4,y+62,W[4],2)
  }
  for(const [x,y,w] of [[90,140,18],[192,94,24],[267,65,42],[336,120,20],[363,139,32],[390,153,12]]) {
    f.path([x,y,x+w*.3,y-4,x+w*.6,y-3,x+w,y-8],T[1],2)
    f.line(x+1,y-2,x+w*.32,y-7,T[4])
  }
  f.path(bezier(88,236,145,191,229,212),S[5],2)
  for(const [x,y] of [[276,196],[348,232],[408,276]]) {
    // 伸出步道的篷檐从下方托住，透过木撑可见岸壁。
    for(const u of [x-31,x+24]) {
      const foot=y+(x===408?38:34)
      f.line(u,y+20,u,foot,D,5)
      f.line(u-1,y+21,u-1,foot-1,W[4],2)
      f.line(u,y+30,u+Math.sign(x-u)*9,y+21,W[3],3)
    }
    for(let i=0;i<4;i++) {
      const u=x-23+13*i
      f.line(u,y+2,u-7,y+20,R[1],2)
      f.line(u+1,y+2,u-6,y+20,R[4])
    }
    f.line(x-37,y+20,x+30,y+17,R[4])
    f.line(x-30,y+23,x+25,y+21,W[0],2)
  }
  f.path([131,313,143,298,259,221,301,233],W[1],2)
  f.line(162,279,252,223,W[5],2)
  for(let x=163;x<=247;x+=17) {
    const y=279-(x-162)*.66
    f.oval(x,y+5,3,3,K[2],K[0])
    f.dot(x-1,y+4,K[4])
  }
  f.oval(296,228,10,11,K[1],W[0],2)
  f.oval(296,228,6,7,W[4],G[3])
  f.oval(296,228,3,4,K[1],K[0])
  for(const x of [290,302]) {
    f.line(x,236,x,301,W[0],5)
    f.line(x-1,236,x-1,301,W[4],2)
  }
  f.oval(296,301,8,5,G[2],D,2)
  f.oval(296,301,4,2,A[3],W[1])
  f.line(290,300,295,297,G[5])
  rope(f,295,301,274,313,266,325)
  rope(f,298,301,317,313,326,325)
  for(let i=0;i<4;i++) {
    const x=269+i*15
    f.line(x,338,x+3,357,W[1])
    f.line(x+2,338,x+5,354,W[4])
  }
  f.line(270,348,321,348,W[1],3)
  f.line(271,347,321,347,W[4])
  f.oval(116,308,13,13,W[2],G[2],2)
  f.oval(116,308,8,8,K[2],I)
  f.oval(114,306,4,4,K[4])
  for(let a=0;a<360;a+=30) {
    const t=a*Math.PI/180
    const x=116+62*Math.cos(t),y=308+62*Math.sin(t)
    f.oval(x,y,2,2,G[2],D)
    f.dot(x-1,y-1,G[4])
  }
  coastRipples(f,[[178,237,14],[227,318,30],[217,337,24],[252,356,14],[216,371,31],[303,391,33],[350,319,19]])
  for(const [x,y,w] of [[58,70,12],[85,87,14],[57,97,18],[37,107,13]]) wake(p,x,y,w)
}

export default {
  'tide-c1':contractPalace,
  'tide-c2':pilotHouse,
  'tide-c3':cliffPost,
  'tide-c4':saltPan,
  'tide-sanctuary':beacons,
  'isles-c1':starHarbour,
  'isles-c2':greySail,
  'isles-c3':reefTower,
  'isles-c4':shipyard,
  'isles-sanctuary':nameCloister,
  'gorge-c2':backwater,
}
