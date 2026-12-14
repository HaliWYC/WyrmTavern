// 海峡两岸。轮廓保留原图的方向，直接在目标网格落笔，光线从左上方来。
import {I, D, W, S, T, R, G, B, N, A, L, P, K} from './pen.mjs'

// 控制点使用 128 个构图单位，轮廓与转折由画笔在目标网格上取整。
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

// 峭壁以三片明暗面表现折层。
function crag(p, x, y, r, h, colors=K, lean=0) {
  const {poly,path}=p
  const u=x+lean
  poly([x-r,y, x-r+1,y-h*.36, u-r*.54,y-h*.87, u,y-h, u+r*.5,y-h*.79,
    x+r*.73,y-h*.42, x+r,y-2, x+r*.33,y+2, x-r*.61,y+1],colors[2],I)
  poly([u,y-h+1, u+r*.41,y-h*.78, x+r*.7,y-h*.41, x+r-1,y-2, x+r*.3,y, x,y-h*.25],colors[1])
  poly([x-r+2,y-4, x-r+2,y-h*.36, u-r*.5,y-h*.85, u,y-h+1, u-1,y-h*.6, x-r*.5,y-h*.4],colors[3])
  path([u-r*.49,y-h*.83, u,y-h+1, u+1,y-h*.9],colors[4])
}

// 只保留一处小浪尖，水域仍是一整片清晰的色块。
function wake(p,x,y,w) {
  p.path([x,y,x+w*.48,y,x+w*.56,y-1,x+w,y-1],A[4],1.5)
  p.line(x+1,y,x+w*.28,y,A[5])
}

function finial(p,x,y,r=2) {
  p.oval(x,y,r,r,G[3],D)
  p.line(x-r+1,y-1,x,y-1,G[5])
}

function wallBand(p,x,y,w,colors=S) {
  p.rect(x,y,x+w,y+4,colors[2],I)
  p.line(x+1,y+1,x+w-1,y+1,colors[4],1.5)
}

function rope(p,x,y,a,b,u,v) {
  const curve=bezier(x,y,a,b,u,v)
  p.path(curve,W[0],2)
  p.path(curve,W[4],1)
}

function door(p,x,y,r,bottom) {
  p.arch(x,y,r,bottom,W[2],I,1.5)
  p.arch(x,y+1.5,r-1.5,bottom-1,W[3])
  p.line(x,y+1,x,bottom-1,W[0],1)
}

// 张翼的海雕成对守在门前。
function seaEagle(p,x,y,dir) {
  const {poly,path,oval}=p
  const at=points=>points.map((v,i)=>i%2 ? y+v : x+dir*v)
  poly(at([-4,11,-2,2,-4,-1,-8,-1,-5,-5,1,-5,4,-2,9,-12,14,-16,18,-17,
    16,-11,19,-12,17,-6,14,-3,17,-4,14,0,10,3,5,4,4,11]),S[3],I)
  poly(at([0,1,3,2,7,-4,5,4,2,7,3,10,-2,10]),S[1])
  poly(at([-6,-4,-1,-5,2,-3,1,-1,-3,-2]),S[5])
  path(at([1,1,6,-5,10,-12,16,-16]),S[5])
  path(at([3,2,8,-3,15,-11]),S[1])
  path(at([5,3,10,0,15,-5]),S[1])
  poly(at([-5,-4,-8,-3,-9,-1,-9,1,-7,-1,-4,-1]),G[2],D,.65)
  oval(x,y+10,5,2,S[4],D)
  oval(x-dir*3,y-3,1,1,I)
}

function contractPalace(p) {
  const {poly,line,rect,arch,path,dome,window,pillar,star}=p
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
    line(64+i,63+h,64+i,77,K[2],2.5)
    poly([62.5+i,76,65.5+i,76,64+i,80],K[2],K[0],.5)
  }
  rect(47,69,81,72,K[0],I)
  line(48,70,80,70,K[3])
  path(loop(64,79,24,23,180,360),D,5)
  path(loop(64,79,24,23,180,360),S[4],3)
  arch(64,28,27,48,S[2],I)
  for(let i=-2;i<=2;i++) window(64+i*9,36,3,47,S,true)
  dome(64,15,28,19,A)
  finial(p,64,15,3)
  wallBand(p,35,31,58)
  wallBand(p,33,47,62)
  for(const dir of [-1,1]) {
    const x=64+dir*40
    rect(x-10,43,x+10,85,S[3],I)
    rect(x+4,44,x+9,84,S[2])
    dome(x,30,12,11,A)
    wallBand(p,x-12,39,24)
    for(const shift of [-5,4]) window(x+shift,45,2,55,S,true)
    wallBand(p,x-12,56,24)
    pillar(x,60,3,81)
    const fold=[31,84,21,94,21,101,32,108,44,110].map((n,i)=>i%2?n:64-(n-64)*dir)
    path(fold,I,15)
    path(fold,S[2],12)
    path(fold.map((n,i)=>i%2?n-3:n),S[4],7)
    seaEagle(p,64+dir*35,77,dir)
    pillar(64+dir*35,88,4,94)
  }
  // 拱腿一直落到水面，在铁栅两侧留出过船的净空。
  for(const x of [42,86]) pillar(x,79,2.5,97,S)
  star(64,54,6,G,4)
  wake(p,53,91,16)
  wake(p,63,100,12)
  wake(p,48,109,18)
}

function pilotHouse(p) {
  const {poly,path,line,rect,window,spire,oval}=p
  // 塔尖、六角楼、入口和正栈桥共用轴线。潮尺单独立在右侧栈道上。
  const cx=64
  poly([8,89,30,75,64,72,98,75,120,89,118,98,83,104,78,118,50,118,45,104,10,98],A[1],A[0])
  for (const [x,y,w] of [[13,94,22],[34,99,12],[82,100,18],[89,93,25],[53,115,21]]) wake(p,x,y,w)
  for(const d of [-1,1]) {
    const beam=[cx,74,cx+50*d,85]
    path(beam,I,12)
    path(beam,W[1],9)
    path([cx,72,cx+50*d,82],W[3],7)
    for(const k of [27,39,50]) {
      const u=cx+d*k, v=82-(50-k)*.22
      rect(u-2,v-6,u+2,v+9,W[2],I)
      oval(u,v-6,2,1,W[5],I)
      line(u-1,v-4,u-1,v+7,W[4])
    }
    rope(p,cx+d*27,74,cx+d*36,88,cx+d*50,78)
  }
  poly([36,60,92,60,92,82,76,88,52,88,36,82],S[3],I,1.5)
  poly([36,60,52,63,52,87,36,82],S[4],W[1])
  poly([76,63,92,60,92,82,76,87],S[2],W[1])
  path([36,80,52,86,76,86,92,80],W[1],2)
  for(const x of [38,51,77,90]) {
    line(x,62,x, x===38||x===90?80:85,W[1],2)
  }
  for(const x of [45,83]) window(x,65,4,78,W)
  door(p,cx,66,7,87)
  // 四坡铜瓦在两侧同高起翘，门楣避开瞭望窗。
  poly([31,59,43,48,50,36,78,36,85,48,97,59,92,63,76,66,52,66,36,63],A[2],I,1.5)
  poly([33,59,44,48,51,37,61,37,48,61,36,61],A[3])
  poly([74,37,78,37,85,48,95,59,91,62,78,64],A[1])
  for(const d of [-1,1]) {
    path([cx+d*12,43,cx+d*16,52,cx+d*22,60],A[d<0?4:1],2)
    path([cx+31*d,59,cx+21*d,61,cx+13*d,61],G[3],2)
  }
  poly([48,66,cx,49,80,66,cx,61],W[2],I,1.25)
  path([49,63,cx,48,79,63],W[0],3)
  path([49,62,cx,47,79,62],G[3],1.75)
  p.star(cx,56,3,G)
  rect(51,29,77,45,W[2],I)
  for(const x of [57,cx,71]) window(x,31,2.5,41,W,true)
  wallBand(p,48,42,32,W)
  spire(cx,15,18,15,A)
  // 独立潮尺用红白色块和三面三角旗标识。
  rect(98,15,106,85,S[4],I)
  for(let i=0;i<5;i++) {
    const y=16+i*14
    rect(99,y,105,y+6,R[3])
    line(105,y,105,y+6,R[1])
    line(105,y+7,105,y+13,S[2])
  }
  p.flag(102,7,21,A)
  for(const [y,c] of [[33,R],[48,G],[63,B]]) {
    poly([107,y,122,y+5,107,y+10],c[3],I)
    poly([108,y+5,112,y+4,120,y+5,108,y+9],c[2])
  }
  wallBand(p,97,83,10,W)
  // 左栈系泊桩和悬灯，救生圈挂在桩上。
  rect(24,57,28,85,W[2],I)
  line(25,58,25,82,W[4])
  path([18,63,26,57,29,57],W[1],2)
  line(16,57,29,57,I,3)
  line(16,57,29,57,W[4])
  line(17,58,17,62,W[1])
  rect(15,62,19,66,G[3],I)
  oval(26,77,7,7,R[3],D)
  oval(26,77,3.5,3.5,W[0],I)
  for(const d of [-1,1]) {
    line(26+d*4.5,77,26+d*6.5,77,S[5],2)
    line(26,77+d*4.5,26,77+d*6.5,S[5],2)
  }
  poly([55,86,73,86,77,113,51,113],W[3],I,1.25)
  for(let i=1;i<=4;i++) {
    const y=86+5.4*i,dx=9+.8*i
    line(cx-dx,y,cx+dx,y,W[1])
  }
  for(const x of [50,78]) {
    rect(x-2,103,x+2,117,W[2],I)
    oval(x,103,2,2,W[5],D)
    line(x-1,106,x-1,114,W[4])
  }
}

// 折阶在弯道沿曲线法线排布，省去遮挡踏步的细栏杆。
function stairTrail(p,points,width,material=S,quayY=null) {
  // 圆笔的两端止于上层门槛和下层码头。
  const top=p.rowAt(points[1]*4)
  const above=p.pixels.slice(0,top)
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
    if(spacing<5 || !length) continue
    spacing=0
    const u=dy/length*(r-.5),v=dx/length*(r-.5)
    p.line(x-1-u,y-1+v,x-1+u,y-1-v,material[2],1.25)
  }
  p.pixels.set(above)
  p.line(points[0]-r,points[1],points[0]+r,points[1],material[1])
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
  door(p,69,36,7,54)
  for(const [x,y,r] of [[44,51,4],[56,54,3],[85,53,4],[102,50,3],[29,57,3]]) bush(x,y,r)
  for(const [x,y,h] of [[34,62,18],[91,57,21]]) {
    poly([x,y,x+4,y-1,x-7,y+h,x-2,y+3],N[4])
  }
  const steps=[...bezier(69,54,74,61,54,66), ...bezier(54,66,33,72,60,78),
    ...bezier(60,78,94,84,81,95),...bezier(81,95,69,102,65,107)]
  stairTrail(p,steps,8,S,413)
  arch(39,88,9,105,W[0],K[2],2)
  path([30,105,38,92,47,105],W[4],2)
  line(33,99,45,99,W[3],2)
  landing(p,114,301,413,255,11)
  for(const [x,y,w] of [[14,107,12],[41,112,18],[79,108,14]]) wake(p,x,y,w)
}

function saltPool(p,x,y,rx,ry) {
  const {oval,line}=p
  oval(x,y+3,rx,ry,S[2],I)
  oval(x,y,rx,ry,S[4],D)
  oval(x,y,rx-3,ry-2,P[4],R[2])
  oval(x-2,y+1,rx-9,ry-5,P[5])
  line(x-rx*.55,y-1,x+1,y-1,S[5])
}

function saltPan(p) {
  const {line,poly,rect,window,pillar,arch}=p
  // 晒盐城的形体由粉红卤池和半透明晶棱组成，下层盐棚的长檐压低。
  function crystals(x,y,r,h) {
    poly([x-r,y,x-r*.67,y-h*.47,x-r*.31,y-h*.76,x+1,y-h,x+r*.4,y-h*.78,
      x+r*.82,y-h*.35,x+r,y,x+r*.46,y+4,x-r*.21,y+5],N[4],I)
    poly([x+2,y-h+3,x+r*.39,y-h*.73,x+r*.76,y-h*.35,x+r-1,y,x+r*.42,y+2,x-1,y-3],P[4])
    poly([x-r+3,y-2,x-r*.6,y-h*.46,x+1,y-h+2,x-r*.28,y-h*.29],N[5])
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
    poly([24+i,53-j,64+i,46-j,67+i,49-j,26+i,56-j],A[3])
    line(33+i,63-j,76+i,55-j,A[4])
    line(22+i,52-j,66+i,44-j,S[4])
  }
  for(const [x,y,foot] of [[25,56,77],[41,63,78],[65,58,72],[85,56,70],[103,54,74]]) {
    line(x,y,x,foot,W[1],2)
    line(x-1,y,x-1,foot,W[4])
  }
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
    wallBand(p,x-r-1,y+20,r*2+2,S)
    oval(x,y+6,r,6,B[2],I)
    poly([x-r+1,y+9,x-r*.52,y+4,x-1,y+2,x-4,y+9],B[4])
    line(x-r,y+11,x+r,y+11,D,3)
    line(x-r,y+10,x+r,y+10,G[3])
    finial(p,x,y,2)
    oval(x,y+16,3,4,G[5],G[4])
    line(x-r,y+17,x-r-5,y+17,G[4])
    line(x+r,y+17,x+r+5,y+17,G[4])
  }
  lamp(56,9,15,53)
  bush(39,65,4)
  bush(21,70,3)
  bush(30,71,4)
  const track=[...bezier(54,63,78,64,61,72),...bezier(61,72,31,81,60,86),...bezier(60,86,86,85,82,98)]
  stairTrail(p,track,8)
  lamp(94,61,10,38)
  path([78,99,100,101,110,105],S[4],3)
  for(const [x,y,w] of [[17,103,16],[42,110,20],[67,112,11]]) wake(p,x,y,w)
}

// 航星与靛青穹顶分居海门上方，两侧紫色塔楼框住潮道。
function starHarbour(p) {
  const {line,path,rect,poly,arch,star,window,pillar,spire}=p
  poly([22,83,49,65,79,65,108,84,108,106,79,116,43,119,19,108],B[2],B[0])
  poly([32,101,64,72,90,94,78,99,89,106,64,115,45,113],A[2])
  arch(64,27,31,80,S[2],D,2)
  arch(64,51,21,86,B[0],D)
  arch(64,57,17,86,B[2],S[1])
  poly([48,74,60,70,68,70,81,75,82,86,48,86],B[3])
  line(51,78,78,78,B[5],2)
  for(let i=-2;i<=2;i++) window(64+i*10,39,3,50,S,true)
  wallBand(p,33,47,62)
  path(loop(64,72,22,21,180,360),D,5)
  path(loop(64,72,22,21,180,360),S[4],3)
  // 航道尽头仅留远礁和灯影，拱心到两岸的间距保持敞开。
  poly([48,77,48,71,52,68,54,73,57,70,61,77],B[1])
  poly([72,76,76,72,77,69,80,70,80,77],B[1])
  star(64,52,6,G)
  poly([33,37,...loop(64,36,30,20,180,360),95,37],B[2],I,2)
  path(loop(64,36,28,18,180,270),B[4],2)
  poly([63,17,78,23,89,36,73,36,71,25],B[1])
  for(const end of [40,51,64,77,88]) {
    const pts=bezier(64,16,(64+end*3)*.25,20,end,35)
    path(pts,G[1],2)
    path(pts,G[3])
  }
  wallBand(p,31,35,66,G)
  star(64,13,8,G,8)
  for(const dir of [-1,1]) {
    const x=n=>64+dir*n
    p.flag(x(40),29,17,P,dir)
    for(let k=0;k<3;k++) {
      const u=x(29+k*9),y=43+12*k
      rect(u-10,y+3,u+10,y+34,S[3],I)
      if(dir>0) rect(u+3,y+5,u+9,y+34,S[2])
      spire(u,y-13,11,19,P)
      wallBand(p,u-11,y+6,22)
      window(u,y+11,3,y+20,S)
    }
    const quay=[x(23),69,x(52),82,x(52),105,x(20),96]
    poly(quay,dir>0?S[3]:S[2],D)
    line(x(22),68,x(53),81,D,5)
    line(x(22),68,x(53),81,S[4],3)
    for(let k=0;k<3;k++) {
      const u=x(25+10*k),v=74+4*k
      arch(u,v,4,v+17,P[0],S[4])
      pillar(u+dir*5,v-2,1,v+19)
    }
    poly([x(17),92,x(51),103,x(23),114,x(17),112,x(36),104,x(17),98],S[2],D)
    path([x(17),93,x(45),103,x(22),112],S[4],3)
  }
  for(const [x,y,w] of [[53,88,16],[60,97,12],[51,109,20]]) wake(p,x,y,w)
}

// 灰帆港的大三角帆由压风弧线塑形，独礁在另一侧形成第二个高点。
function greySail(p) {
  const {line,path,rect,poly,window,star}=p
  poly([7,96,38,91,106,90,119,100,105,111,67,117,26,113,8,106],B[2],B[0])
  crag(p,96,97,16,80,K,-6)
  crag(p,112,98,9,49,K,-5)
  crag(p,79,87,13,50,K,4)
  p.flag(90,7,17,P)
  rect(88,24,92,26,K[2],K[0],.5)
  line(88,24,91,24,K[5],.5)
  poly([49,71,82,67,101,78,99,98,56,104],S[2],I)
  poly([54,68,72,45,89,71,85,98,54,98],S[3],I)
  for(const x of [59,82,93]) window(x,75,3,88,W,true)
  door(p,71,76,6,98)
  poly([69,45,93,52,108,76,84,73],P[2],I,2)
  poly([72,47,91,53,97,62,77,57],P[3])
  path([51,74,71,45,88,74],I,5)
  path([51,73,71,45,88,73],W[4],3)
  path([58,72,82,72,71,55,71,71],W[2],2)
  rect(85,93,108,98,W[2],I)
  for(const x of [87,96,105]) rect(x-1,97,x+1,104,W[1],I)
  // 船腹压低，青灰白帆受风向左弓出，金星绣在最亮的帆肚上。
  line(52,16,60,88,D,1.5)
  line(53,15,53,99,I,4)
  line(52,15,52,97,W[4],2)
  const cloth=[...bezier(50,21,37,48,8,81), ...bezier(8,81,33,74,49,87), ...bezier(49,87,44,52,50,21)]
  poly(cloth,N[3],D,2)
  poly([...bezier(46,33,41,54,43,75), ...bezier(43,75,29,71,15,77)],N[4])
  path(bezier(47,29,32,64,11,79),N[5],2)
  path(bezier(48,31,43,49,46,81),N[2],2)
  line(48,77,52,77,W[3],1.5)
  line(50,21,53,21,W[4],1.5)
  path([8,81,28,78,50,87],W[2],2)
  star(34,61,8,G)
  poly([9,88,25,92,48,92,69,87,59,101,46,106,27,105,17,99],W[2],I,2)
  poly([18,96,28,99,47,99,61,95,58,100,46,105,27,104],W[1])
  path([11,89,27,94,49,94,66,89],G[3],2)
  rope(p,10,81,12,85,16,90)
  for(const [x,y,w] of [[14,104,11],[38,109,17],[82,107,19]]) wake(p,x,y,w)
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
  path(ring,D,3.5)
  path(ring,G[3],1.75)
  line(54,33,74,8,D,3.5)
  line(54,33,74,8,G[3],1.75)
  star(64,20,6,G)
  const track=[...bezier(57,66,34,73,51,80),...bezier(51,80,79,86,65,94),...bezier(65,94,46,100,55,107)]
  stairTrail(p,track,7,S,427)
  arch(84,87,11,108,W[0],S[2],2)
  door(p,84,91,7,107)
  landing(p,186,389,427,221,8)
  for(const [x,y,w] of [[24,111,15],[64,113,16],[99,110,9]]) wake(p,x,y,w)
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
  door(p,26,70,6,84)
  poly([7,47,27,24,59,35,70,58,36,51],P[2],I)
  poly([28,25,59,36,68,56,44,46],P[1])
  path([7,47,27,24,61,34],I,3)
  path([8,47,27,24,59,34],P[4])
  path([8,47,35,49,46,46],W[4],2)
  for(const y of [52,68,83]) line(13,y,38,y,W[1])
  for(const k of [12,27,39]) line(k,50,k,k===27?68:82,W[1],2)
  for(const x of [44,104]) {
    pillar(x,20,4,x===44?73:92,W)
    line(x,25,x===44?60:88,17,W[0],6)
    line(x,25,x===44?60:88,17,W[4],2)
  }
  poly([39,10,109,15,109,23,39,18],W[3],I,2)
  line(41,11,108,16,W[5],2)
  line(41,16,108,21,W[1])
  line(73,21,73,41,W[0],3)
  line(73,21,73,41,G[3])
  oval(73,39,4,5,W[2],D)
  line(77,20,77,38,W[2])
  line(76,20,76,38,W[4])
  oval(73,39,2,3,W[4],D)
  poly([50,49,58,54,69,55,84,50,94,60,74,69,55,65],P[2],D)
  path([54,54,63,58,78,56,86,53],P[4],2)
  poly([42,48,65,59,93,66,108,62,98,87,72,96,50,84],W[1],I)
  poly([43,53,58,64,75,70,103,67,98,77,71,78,47,68],W[0])
  path([39,49,57,60,87,68,110,63],I,4)
  path([39,49,57,60,87,68,110,63],W[4],2)
  // 船肋沿舷缘起笔，向下弯到龙骨，中段保留连续的暗色。
  for(const [x,y,foot] of [[44,52,79],[54,58,84],[64,62,87],[74,65,90],[84,67,94],[94,67,90]]) {
    const rib=bezier(x,y,x-4,y+16,x+10,foot)
    path(rib,I,6)
    path(rib,W[3],4)
    path(rib.map((v,k)=>k%2?v:v-1),W[4],1.25)
  }
  path([44,73,60,83,97,95,109,87],I,5)
  path([44,73,60,83,97,95,109,87],W[3],3)
  for(const x of [73,85,97]) {
    line(x-5,92,x+7,105,W[0],5)
    line(x-6,91,x+6,105,W[4],2)
  }
  // 滑轮下方两根吊索分别连接船肋，不另画铆钉。
  line(73,44,73,48,I,3)
  oval(73,49,3,3,null,I,3)
  oval(73,49,3,3,null,G[3],1.5)
  for(const [x,y] of [[54,58],[94,67]]) {
    const hook=73+Math.sign(x-73)*2
    rope(p,hook,51,(hook+x)*.5,(51+y)*.5,x,y)
  }
  for(const [x,y,w] of [[15,108,9],[56,113,21],[90,110,11]]) wake(p,x,y,w)
}

function nameCloister(p) {
  const {rect,path,line,poly,arch,star,pillar,steps,spire}=p
  // 三券廊。中央留一道远海，阶前两列铭碑与石廊共用紫灰石材。
  poly([12,99,49,88,99,90,117,103,90,112,50,115,16,106],B[2],I)
  for(const [x,y,r,h] of [[29,95,18,35],[19,105,12,28],[100,95,17,33],[111,101,10,28]]) crag(p,x,y,r,h,K)
  poly([18,69,103,65,105,89,80,97,47,96,20,86],K[2],I)
  rect(21,45,107,79,N[2],I)
  rect(28,47,100,52,N[1])
  for(const [x,w,y] of [[35,9,54],[64,14,42],[93,9,54]]) {
    arch(x,y,w,79,P[0],I,2)
    path(loop(x,y+w,w+1,w+1,180,360),N[4],2)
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
  }
  for(const x of [32,96]) {
    poly([x-15,48,x-9,33,x+10,33,x+15,48],P[2],I)
    poly([x-14,47,x-8,34,x,34,x-4,47],P[3])
    line(x-15,48,x+15,48,N[4],2)
  }
  poly([37,50,44,36,64,19,83,36,91,50,77,49,64,39,51,49],P[2],I)
  path([38,49,64,20,90,49],I,5)
  path([38,49,64,20,90,49],N[3],3)
  path([49,45,64,29,79,45],P[4])
  star(64,19,13,N,8)
  finial(p,64,19,2)
  for(const x of [47,81]) spire(x,26,5,16,P)
  for(const x of [35,93]) {
    line(x,59,x,66,G[2])
    star(x,68,3,G)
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
      line(v,y+6,v,y+10,P[4],1.5)
      rect(v-r-1,y+14,v+r+1,y+17,N[2],D)
      line(v-r,y+15,v+r,y+15,N[4])
    }
  }
}

function backwater(p) {
  const {line,path,poly,arch,bush,wheel}=p
  // 赭红砂岩内凹成回水弯，外缘以木轮吊臂和吊篮为视线落点。
  poly([12,45,36,23,70,19,106,43,119,76,103,104,69,117,37,111,15,94],A[2],I)
  poly([22,65,47,54,74,58,101,76,103,94,78,95,53,83,29,79],A[3])
  const cliff=[9,54,18,30,31,27,39,17,58,19,74,10,88,15,93,27,107,29,116,44,118,77,
    103,86,89,72,79,58,60,50,41,48,28,58,16,69]
  poly(cliff,T[2],I,2)
  poly([11,52,20,32,32,29,40,20,54,21,33,34,24,48,20,63],T[3])
  poly([37,38,49,26,71,15,89,19,74,21,59,28,53,43],T[4])
  poly([82,27,96,33,106,32,115,45,107,43,103,58,92,52],T[3])
  for(const [x,y,w] of [[34,36,8],[53,30,9],[75,34,10],[94,46,8],[105,61,7]]) {
    arch(x,y,w,y+19,T[0],T[4],2)
    arch(x,y+4,w-3,y+18,I,T[1])
  }
  const ledge=[18,66,...bezier(18,66,46,40,73,56),...bezier(73,56,94,65,104,83)]
  path(ledge,W[0],6)
  path(ledge,S[3],3)
  path(ledge.map((v,i)=>i%2?v-1:v),S[4])
  for(const [x,y,foot] of [[69,49,57],[87,58,69],[102,69,82]]) {
    line(x+5,y+4,x+5,foot,W[0],2)
    poly([x-9,y,x+5,y-1,x+9,y+5,x-10,y+6],R[2],D)
    line(x-6,y+1,x+5,y,R[4])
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
  // 索从臂尖垂到吊篮，两条吊带分别落在篮沿。
  line(74,58,74,75,I,2.5)
  line(74,58,74,75,W[4])
  path([67,81,74,75,81,81],W[0],1.75)
  poly([66,81,82,81,80,90,68,90],W[3],I)
  for(const x of [71,77]) line(x,82,x,89,W[1])
  line(67,83,81,83,G[3])
  poly([118,82,112,101,94,110,80,114,68,118,53,116,77,107,97,95],T[2],I)
  path([59,114,74,108,89,102,105,90,116,84],T[4],2)
  for(const [x,y,r] of [[109,93,8],[98,102,7],[83,110,6],[17,103,7]]) {
    crag(p,x,y,r,r*1.6,T,2)
  }
  bush(105,98,4)
  bush(22,102,4)
  for(const [x,y,w] of [[58,70,12],[85,87,14],[57,97,18]]) wake(p,x,y,w)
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
