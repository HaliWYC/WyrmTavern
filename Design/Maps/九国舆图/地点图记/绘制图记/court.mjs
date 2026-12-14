import {I,D,W,S,T,R,G,B,N,A,L,K,F} from './pen.mjs'

function cornice(p,x,y,u,t=S) {
  p.rect(x,y,u,y+3,t[2],D)
  p.line(x+1,y+1,u-1,y+1,t[5])
  p.line(u-4,y+1,u-1,y+1,t[3])
}

function ashlar(p,x,y,w,h,t=S){
  const {rect,line}=p
  rect(x,y,x+w,y+h,t[3],D)
  rect(x+w*.72,y+1,x+w-1,y+h-1,t[2])
  line(x+1,y+1,x+1,y+h-1,t[4])
}

function gate(p,x,y,w,end,t=S){
  p.arch(x,y,w,end,t[3],I,1.25)
  p.arch(x,y+2,w-2,end,t[1],D)
  p.arch(x,y+3.5,w-3.5,end,W[1],I)
  p.line(x,y+4,x,end,W[0],1.25)
  if(w>=9){
    p.line(x-w+5,y+w,x-w+5,end-1,W[2],1.5)
    for(const s of [-1,1])p.oval(x+2*s,end-6,1,1,G[3])
  }
}

// 帝都的主色块为青穹、象牙拱廊、绛红冠翼旗。金翼直接用两侧的剪影表现。
function wingStandard({fine:f}){
  f.poly([216,184,296,184,296,256,256,280,216,256],R[2],I,4)
  f.poly([221,187,234,187,229,253,221,251],R[3])
  f.poly([281,187,291,187,291,253,277,262],R[1])
  f.path([221,186,221,253,256,273,291,253,291,186],G[3],3)
  f.poly([241,197,250,204,256,193,262,204,271,197,267,213,245,213],G[3],R[0],2)
  f.line(246,211,266,211,G[4],2)
  for(const s of [-1,1]){
    const q=x=>256+s*x
    for(let i=0;i<3;i++){
      const dx=30-5*i,y=211+14*i
      f.poly([q(dx),y,q(dx-3),y+9,q(1),y+23-i*3,q(1),y+15-i*3],G[3])
    }
  }
}

function palace(p){
  const {poly,rect,oval,line,path,arch,dot,pillar,dome,window,roof,steps}=p
  // Curved arcades flank the ivory octagon. The dark lower step is the earlier basalt court.
  poly([5,83,16,65,112,65,123,83,123,98,115,104,92,104,83,98,78,103,50,103,44,98,35,104,13,104,5,98],K[2],I)
  rect(11,50,117,88,S[2],D)
  for(const s of [-1,1]){
    const x=64+s*38
    ashlar(p,x-10,36,20,21)
    roof(x,29,6,13,9,T)
    for(let dx of [-5,4])window(x+dx,41,3,49,S,false)
    cornice(p,x-12,52,x+12)
    for(let i=0;i<4;i++){
      let a=64+s*(24+9*i),y=i===3?2:0
      arch(a,63-y,4,76,W[0],D);arch(a,66-y,3,76,I)
      pillar(a+s*4,64-y,1,77)
    }
    cornice(p,x-16,58,x+16)
    // Projecting bow-shaped gallery with a terrace and four arches
    let center=64+s*40
    oval(center,87,19,14,S[2],D)
    oval(center,83,19,13,S[4],D)
    for(let j=-2;j<=2;j++){
      const a=center+j*7,v=100-j*j
      line(a-2,v+1,a+2,v+1,K[4])
      arch(a,v-16,3,v-5,W[0],D)
      line(a-1,v-12,a-1,v-6,I,2)
      line(a-3,v-12,a-3,v-4,S[5])
      line(a-2,v-4,a+3,v-4,S[3])
    }
    oval(center,79,18,6,S[4],D)
    oval(center,78,15,4,S[2])
    path([center-18,80,center-13,84,center-5,86,center+5,86,center+13,84,center+18,80],D)
    path([center-15,82,center-5,85,center+5,85,center+15,82],S[5])
    // 以一道连续的浅色压顶勾出弧廊。
    path([center-16,79,center-8,82,center+8,82,center+16,79],S[5],1.5)
    roof(x-s*8,47,6,12,7,T)
    line(x-12,56,x+11,56,S[1]);line(x-11,57,x-2,57,S[4])
  }
  poly([39,57,45,48,83,48,89,57,89,95,39,95],S[2],I)
  rect(43,63,85,93,S[4],D)
  for(let x of [49,79]){
    arch(x,73,5,92,D,I)
    arch(x,76,4,92,W[0])
  }
  gate(p,64,70,10,94)
  for(let x of [41,54,74,87])pillar(x,68,2,94)
  cornice(p,38,65,90)
  // Splayed faces of the imperial drum
  poly([44,31,51,27,77,27,84,31,84,61,77,65,51,65,44,61],S[2],I)
  rect(50,32,78,62,S[4],D)
  for(let x of [55,64,73])window(x,34,3,42,S,false)
  for(let x of [45,51,77,83])pillar(x,33,2,62)
  cornice(p,43,29,85)
  dome(64,16,18,13,A)
  path([51,23,55,20,60,18],A[5])
  line(64,10,64,16,D,2);oval(64,10,3,3,G[2],I);line(63,9,64,8,G[5])
  cornice(p,49,44,79)
  wingStandard(p)
  steps(64,94,14,21,20,S)
  for(let x of [43,85]){pillar(x,106,3,116);oval(x,105,2,2,G[3],D);dot(x,104,G[5])}
}

function bridge(p){
  const {arch,poly,rect,line,flag,window,spire,bush,roof,water}=p
  water(65,98,55,19)
  // Raised shopping street, open spans and pointed breakwaters
  rect(9,67,119,98,S[2],D)
  rect(10,70,118,82,S[3])
  for(let [x,y,w] of [[30,78,12],[64,72,16],[98,78,12]]){
    arch(x,y,w,102,S[4],D);arch(x,y+3,w-3,102,D)
    arch(x,y+5,w-5,102,A[1],I)
    arch(x+1,y+7,w-7,100,A[2])
    line(x-w+6,101,x+w-6,101,A[3],3)
    line(x-4,99,x,99,A[5]);line(x+1,102,x+6,102,A[4])
  }
  for(let x of [13,45,83,115]){
    poly([x-4,88,x+4,88,x+5,101,x,105,x-5,101],S[1],D)
    poly([x-3,90,x,92,x,103,x-4,100],S[3])
    poly([x-4,89,x,86,x+4,89,x,92],S[4],D)
    line(x-4,105,x+4,105,A[4])
  }
  // 中间的铺子对准桥拱。三座屋脊高低错开，柜台共用铺面的中线。
  const stalls=[[44,47,R],[64,41,G],[84,49,A]]
  for(const [x,y,t] of stalls){
    ashlar(p,x-10,y,20,66-y)
    window(x-4,y+2,3,y+10);window(x+4,y+2,3,y+10)
    roof(x,y-10,6,12,11,T)
    rect(x-8,60,x+8,67,W[1],I)
    for(let i=0;i<5;i++){
      const u=x-8+i*3.5,c=i%2?S:t
      rect(u,55,u+3,61,c[3])
      line(u,61,u+3,61,c[1])
    }
  }
  for(let [x,y] of [[22,36],[106,44]]){
    ashlar(p,x-11,y,22,66-y)
    gate(p,x,50,7,67)
    // The shorter tower has room for vents beside the portal, not over its voussoirs.
    if(y+11<50)window(x,y+2,3,y+10,S,false)
    else for(const dx of [-8,8])window(x+dx,49,1.5,54,S,false)
    cornice(p,x-12,y,x+12)
    flag(x,y-31,15,R)
    spire(x,y-19,15,19,T)
  }
  cornice(p,7,67,121)
  for(let x of [45,83])poly([x-3,68,x+3,68,x+3,79,x,82,x-3,79],R[3],D)
  for(const [x] of stalls)rect(x-7,64,x+7,66,W[3],W[0])
  for(let x of [11,117]){bush(x,82,5);bush(x,92,6)}
}

function grain(p){
  const {rect,poly,line,oval,flag,window,dot,path}=p
  oval(64,99,54,14,W[2],D);oval(64,96,51,13,S[3])
  function silo(x,y,b,v){
    oval(x,v,b,6,S[2],D)
    rect(x-b,y,x+b,v,S[3],D)
    rect(x-b+1,y+1,x-b+4,v,S[2])
    rect(x+5,y+1,x+b-1,v,S[2])
    rect(x+b-5,y+1,x+b-1,v,S[1])
    rect(x-b+6,y+1,x-b+11,v,S[4])
    path([x-b,y+5,x,y+8,x+b,y+5],S[1],3)
    path([x-b,y+4,x,y+7,x+b,y+4],W[1],2)
    for(let i=0;i<2;i++)window(x+(i?7:-7),y+13,2,y+20,S,false)
    // Swept straw eaves with tiered sheaves
    for(let tier=0;tier<3;tier++){
      let h=y-13+tier*6,u=b-8+tier*5
      poly([x-u,h,x-6,h-9,x,h-13,x+7,h-9,x+u,h,x+u,h+3,x,h+6,x-u,h+3],G[1],D)
      poly([x-u+1,h,x-4,h-10,x+2,h-11,x+u-2,h,x+5,h+3,x-6,h+3],G[2])
      poly([x-u+3,h-1,x-4,h-10,x+1,h-9,x+3,h+2,x-6,h+2],G[3])
    }
    oval(x,y-25,3,3,G[2],I);dot(x-1,y-26,G[5])
  }
  silo(26,57,17,89);silo(101,56,17,87)
  flag(62,6,16,R)
  silo(62,44,22,95)
  gate(p,62,72,10,100)
  for(let x of [26,99]){
    line(x-10,77,x+8,79,W[1],1.5);line(x-9,76,x+6,78,G[3],.75)
    line(x+3,81,x+8,81,S[4])
  }
  poly([57,50,66,50,66,64,62,69,57,64],R[2],D)
  path([58,51,58,63,62,67,65,63,65,51],G[3],.5)
  line(61.5,53,61.5,63,G[4],.5)
  for(let i=0;i<3;i++)for(let s of [-1,1])line(61.5,56+i*2,61.5+s*2,54+i*2,G[4],.75)
  // 少量成束的大麦穗，轮廓高低错开，谷粒以成对的色块表现。
  poly([6,101,14,88,23,93,32,85,40,95,46,90,50,107,42,111,18,111,8,107],G[1],D)
  for(const [x,y,lean] of [[13,87,-1],[24,84,0],[36,87,1],[18,100,-1],[30,99,0],[42,101,1]]){
    line(x,y,x-3*lean,109,G[3],1.5)
    for(let j=0;j<3;j++){
      const u=x+lean*j,v=y-4*j
      for(const s of [-1,1]){
        poly([u,v+2,u+s*4,v-1,u+s*4,v-5,u+s,v-3,u,v-2],s<0?G[4]:G[3],G[0],.75)
      }
    }
    poly([x+lean*2,y-10,x+lean*3-2,y-14,x+lean*3,y-18,x+lean*3+2,y-14],G[4],G[0],.75)
  }
  for(let x of [81,92,103,114]){
    rect(x-1,91,x+1,103,W[3],I)
    line(x-1,91,x,91,S[4])
  }
  for(let y of [95,100]){line(78,y,117,y-4,W[1],3);line(78,y-1,117,y-5,S[3])}
  for(let x of [83,75,91]){
    let y=x===83?99:106
    oval(x,y,6,6,W[3],D);oval(x-2,y-1,3,4,S[3])
    line(x-3,y-5,x+3,y-5,W[1],2);line(x-2,y-7,x+2,y-7,S[4])
  }
}

function mill(p){
  const {poly,rect,line,window,roof,water,bush,wheel,arch,path}=p
  water(72,105,48,13)
  // 塞芙伦以水轮为主。磨坊受光面留作一整块浅墙，轮辐之间不穿插门窗与桁架。
  poly([15,84,23,62,92,46,107,78,110,92,54,105,13,101],W[1],D)
  poly([28,56,78,12,110,46,110,81,28,81],S[3],I)
  poly([78,17,109,46,109,80,85,80],S[2])
  line(78,15,78,40,W[1],3)
  line(38,45,71,45,W[1],3)
  line(57,45,57,62,W[1],3)
  window(67,31,3.5,41,W)
  path([11,68,76,15,80,15,112,49],I,7)
  path([11,66,76,13,80,13,112,47],T[2],5)
  path([12,64,76,11,80,11,112,45],T[4],2)
  rect(24,68,62,91,W[1],D)
  roof(41,57,13,24,13,A)
  for(const x of [27,39,51,62])line(x,71,x,87,W[3],2)
  for(const x of [33,45,56])window(x,75,3,84,W)
  rect(16,87,71,104,S[2],D)
  cornice(p,12,85,70)
  for(const x of [30,50]){
    arch(x,90,8,105,S[4],D);arch(x,92,6,105,A[0])
    poly([x-4,98,x+3,98,x+7,109,x-7,109],A[3],A[1])
    line(x-2,99,x-4,108,A[4],2)
    line(x-6,109,x+6,109,A[5],1.5)
  }
  // 槽口、落水和回流的浅色块与木轮分开。
  poly([100,49,112,48,115,85,121,103,95,106],A[3],I)
  poly([108,51,111,51,117,102,111,104],A[4])
  path([96,48,112,48,114,51],W[0],4)
  line(96,48,112,48,W[3],2)
  path([96,104,105,104,109,102,118,102],A[5],2)
  // 透过水轮只看见浅色墙面，缩至 58 像素时深色通梁仍能连到轮缘。
  p.oval(87,66,24,24,S[3])
  wheel(87,66,26,W,W[0])
  bush(14,95,8);bush(15,84,6)
}
export default {'central-c1':palace,'central-c2':bridge,'central-c3':grain,'central-c4':mill,'crown-c1':hall,'crown-c2':lake,'crown-c3':pass,'crown-sanctuary':frost,'mesa-c1':sunHall}

// 波赫洛亚。雪压在每条檐线上，蓝紫阴影为木墙里的灯火留出暖色。
function snow(p,x,y,w,h=4){
  const {line,rect}=p
  line(x,y+h,x+w,y+h,B[0])
  rect(x,y+1,x+w,y+h-1,N[3])
  line(x+1,y,x+w-1,y,N[4]);line(x+2,y,x+w*.7,y,N[5])
  line(x+1,y+1,x+w-2,y+1,N[5])
}
function drift(p,x,y,rx,ry){
  p.oval(x,y,rx,ry,N[3],I)
  p.oval(x-1,y-1,rx-1,ry-1,N[4])
  p.line(x-rx+3,y-1,x+1,y-1,N[5])
}
function icePeak(p,x,y,b,v){
  p.poly([x-b,v,x-b*.77,y+(v-y)*.45,x-4,y+4,x+3,y,x+b*.55,y+(v-y)*.23,x+b,v],N[2],I)
  p.poly([x-b+1,v-1,x-b*.76,y+(v-y)*.46,x,y+4,x-b*.18,y+(v-y)*.71,x-1,y+(v-y)*.54,x-b*.23,v-1],N[3])
  p.poly([x,y+15,x+b*.4,y+(v-y)*.42,x+b*.26,y+(v-y)*.38,x+b*.52,v-2,x+3,v-2,x-b*.08,y+(v-y)*.61],B[1])
  p.poly([x-b*.78,y+(v-y)*.5,x-3,y+5,x+3,y+1,x+b*.46,y+(v-y)*.22,x+b*.69,y+(v-y)*.51,x+b*.3,y+(v-y)*.31,x+b*.27,y+(v-y)*.39,x+1,y+9,x-b*.35,y+(v-y)*.5,x-b*.32,y+(v-y)*.33],N[4])
  p.path([x-b*.76,y+(v-y)*.49,x-3,y+5,x+2,y+2,x+6,y+6],N[5],2)
}
function hall(p){
  const {rect,line,path,poly,oval,dot,window,steps}=p
  drift(p,64,102,57,13)
  rect(14,57,113,97,W[2],I)
  for(let i=0;i<7;i++)line(15,63+i*5,112,63+i*5,W[1])
  function bear(x,s){
    // Inward-facing heraldic bears. Mirror the whole profile, including the open lip line.
    const f=p.fine, q=a=>4*x+s*a
    const shape=(pts,fill,edge=null,width=1)=>f.poly(pts.map((v,i)=>i%2?v:q(v)),fill,edge,width)
    const stroke=(pts,c,w=1)=>f.path(pts.map((v,i)=>i%2?v:q(v)),c,w)
    const spot=(a,y,w,h,c,o=null,t=1)=>f.oval(q(a),y,w,h,c,o,t)
    const shadow=B[0]
    rect(x-11,99,x+11,105,N[2],I);snow(p,x-11,97,22)
    spot(0,389,41,5,N[3])
    // Shoulders, folded haunches and the paw behind the near foreleg.
    shape([-34,367,-32,350,-27,338,-19,329,-7,321,11,318,22,329,27,345,
      26,370,35,378,36,385,30,389,-20,389,-32,383],N[3],shadow,4)
    shape([-29,356,-26,344,-18,333,-6,327,14,329,16,354,-5,375],N[4])
    spot(26,382,12,7,N[4],B[1],3)
    stroke([31,381,32,386],N[2],2)
    shape([-8,317,-8,339,-2,350,2,346,7,356,10,353,16,365,22,352,26,337,24,326],N[5])
    stroke([-10,338,-8,345,-3,351,1,348,6,355],B[3],2)
    shape([6,354,6,376,2,383,5,388,22,389,26,386,25,381,21,377,20,353],N[4])
    shape([13,357,14,376,9,381,8,386,22,388,25,385,20,377,20,354],N[5])
    stroke([6,356,6,375,2,383,4,388,11,390,22,390,27,386,26,381,21,377,21,353],B[1],3)
    for(let a of [15,20])stroke([a,382,a+1,384,a+1,387],N[2],2)
    spot(-21,372,18,17,N[4],B[1],3)
    shape([-12,364,1,362,1,379,-14,380],N[4])
    stroke([-36,366,-29,359,-22,358,-16,359],N[5],3)
    stroke([-26,382,-16,385,-6,382,-2,377],N[3],3)
    // Collar fits under the jaw, pendant sits on the breast.
    stroke([-4,332,5,339,16,342,24,340],G[0],6)
    stroke([-4,331,6,338,16,341,24,339],G[3],3)
    spot(17,346,5,6,G[2],G[0],2)
    spot(17,345,3,4,G[3]);spot(16,343,1,1,G[5])
    // A single tapered muzzle and cheek contour, without a border across the snout.
    shape([-10,321,-12,309,-9,298,-3,291,6,288,17,290,25,295,30,303,
      33,308,43,311,46,315,45,322,41,328,34,331,26,331,19,335,9,336,0,331],
      N[5],shadow,4)
    shape([-11,320,-5,313,-4,321,2,328,11,333,21,332,16,336,6,334,-4,330,-6,332],N[4])
    shape([22,322,29,318,38,318,43,321,41,326,35,329,27,329,23,327],N[4])
    spot(-6,296,9,9,N[5],shadow,3)
    spot(-6,297,5,5,N[3]);stroke([-9,297,-7,294,-4,294],B[2],2)
    stroke([16,302,20,300,24,301],B[3],2)
    spot(22,308,3,4,shadow)
    f.dot(q(23),306,N[5]);f.dot(q(23),307,N[5])
    shape([37,311,43,311,47,314,46,318,42,320,39,318,37,315],B[0],shadow,1)
    stroke([40,313,43,313,44,314],N[3],2)
    stroke([42,319,41,322,37,324,32,324,29,322],B[0],2)
    stroke([29,326,35,327],N[5],2)
  }
  for(let s of [-1,1]){
    const q=a=>64+s*a
    for(let a of [24,42])window(q(a),60,5,78,W)
    for(let a of [33,50]){
      rect(q(a)-2,54,q(a)+2,95,W[1],I)
      line(q(a)-1,56,q(a)-1,92,W[4])
    }
    poly([64,13,q(19),26,q(43),36,q(50),31,q(48),42,q(58),54,q(51),59,64,45],B[1],I)
    for(let a=24;a<=45;a+=5)line(q(a),36,q(a+5),53,B[2],2)
    path([q(14),26,q(35),36,q(46),36,q(51),31],N[3],5)
    path([q(14),24,q(35),34,q(47),34,q(51),30],N[5],3)
    path([q(25),52,q(50),55,q(56),52],N[4],5)
    path([q(25),51,q(51),54,q(56),51],N[5],2)
  }
  poly([30,65,64,23,98,65,88,66,88,98,40,98,40,66],W[1],I)
  for(let s of [-1,1]){
    let q=a=>64+s*a
    const beam=[q(31),60,q(19),51,64,24,q(-12),10,q(-16),11,q(-17),15]
    path(beam,I,8);path(beam,W[2],6);path(beam,G[3],3)
    path([q(29),58,q(18),50,q(1),25],G[4])
    dot(q(-14),12,G[5]);line(q(20),58,q(20),95,D,5);line(q(20)-1,58,q(20)-1,94,G[2],2)
  }
  poly([64,36,71,47,64,55,57,47],G[2],D)
  poly([64,39,68,47,64,51,60,47],R[2],W[1]);dot(63,44,G[5])
  p.fine.poly([256,159,268,188,256,200,258,186],R[4])
  gate(p,64,57,15,95,G)
  for(let s of [-1,1]){
    let x=64+6*s
    path([x,72,x+4,79,x,87,x-4,79,x,72],G[3])
    dot(x,79,G[5]);bear(28+36*(1+s),s*-1)
  }
  steps(64,95,17,26,20,N)
}

function lake(p){
  const {poly,rect,line,window,roof,water,path,tree,oval}=p
  icePeak(p,42,16,29,64);icePeak(p,88,9,25,60)
  tree(15,71,32,true);tree(108,63,34,true)
  water(64,92,58,25,[B[0],B[1],A[2],A[3],N[4],N[5]])
  // An embankment carries the pilgrim stairs all the way down to the quay.
  poly([89,44,112,44,116,48,103,76,88,76],N[2],B[0])
  for(let i=0;i<8;i++){
    const x=112-i*2, y=46+i*4
    rect(x-18,y,x,y+4,N[2],B[0],.7)
    line(x-17,y+1,x,y+1,N[5],1.5)
  }
  // Lower market keels out into the ice. Long hooked gallery, open water inside the elbow.
  ashlar(p,24,43,72,22,N)
  for(let x of [30,44,58,88])window(x,49,3,60,B)
  roof(60,31,22,38,14,B);snow(p,22,43,76)
  ashlar(p,65,29,16,28,S)
  p.dome(73,20,10,11,B)
  line(73,15,73,20,G[2],2)
  window(73,34,4,46,B)
  for(let i=0;i<8;i++){
    let x=[91,77,63,49,35,21,21,36][i],y=[66,65,64,64,66,71,87,94][i]
    rect(x-7,y-2,x+7,y+10,W[1],I)
    window(x,y,4,y+9,W)
    line(x-6,y+7,x-6,y+14,W[0],3);line(x-7,y+7,x-7,y+13,W[3])
    rect(x-8,y-5,x+8,y,B[2],B[0]);snow(p,x-8,y-7,16)
    line(x-7,y+9,x+8,y+9,W[4])
  }
  // Pilings meet a continuous boardwalk at the waterline.
  path([15,99,29,99,29,104,42,104,42,108],I,3)
  path([15,98,29,98,29,103,42,103],W[3],2)
  path([29,79,29,88,43,88,43,94],W[0],2)
  line(33,75,33,90,W[0],1.5)
  for(let i=0;i<4;i++)line(29,77+i*3,33,77+i*3,W[4],1)
  line(33,88,41,88,W[0],2)
  line(34,87,41,87,W[3],.75)
  poly([31,104,47,91,79,94,79,101,65,108,40,108],W[0],I)
  poly([32,103,47,91,79,94,79,99,65,106,40,106],W[2],W[0])
  line(48,92,77,95,W[4],.5)
  for(let x of [47,60,73]){
    rect(x-1,93,x+1,111,W[2],I);line(x-1,93,x+1,93,N[5])
  }
  const f=p.fine
  // Red quay hoist
  line(75,98,75,70,W[0],5);line(75,96,75,72,T[2],3)
  path([75,89,100,75,75,74],I,4);path([75,89,100,75,75,74],T[2],2)
  line(76,73,100,74,T[4]);line(98,76,98,88,D)
  oval(98,89,2,2,G[3],D)
  f.path([301,286,318,271,387,294],K[1],3)
  // Rigid braces terminate on the inclined boom.
  f.path([309,304,326,340,343,304,356,322,370,304],W[0],6)
  f.path([309,304,326,340,343,304,356,322,370,304],T[3],2)
  f.rect(287,386,313,397,W[1],W[0],3)
  f.path([392,360,392,369,387,372,381,369,381,364],I,4)
  f.line(392,360,392,367,N[3])
  for(let [x,y] of [[86,96],[58,82],[106,94],[21,103]]){oval(x,y,6,2,B[3]);line(x-4,y-1,x+3,y-1,N[5])}
}

function pass(p){
  const {poly,line,rect,path,tree,arch,roof,window,oval}=p
  icePeak(p,38,10,29,97);icePeak(p,86,15,31,83)
  poly([14,95,62,62,113,92,116,106,80,118,35,116,13,110],N[3],I)
  poly([42,88,82,87,78,97,102,101,81,116,33,113,62,103,43,98],N[5])
  path([68,86,60,95,79,101,48,114],N[3],7)
  path([68,86,60,95,79,101,48,114],S[3],4)
  ashlar(p,33,48,63,43,K)
  for(let x of [40,54,68,82]){
    rect(x-4,54,x+3,59,W[1],I)
    line(x-3,55,x-3,58,W[3]);line(x-2,56,x+2,56,G[2])
  }
  arch(64,56,19,91,N[3],I);arch(64,60,15,91,K[1],I)
  arch(64,64,13,91,I)
  // Run the same road beneath the raised gate, fading as it turns inside.
  poly([52,91,56,85,64,82,74,84,77,91],N[3])
  poly([52,91,59,87,72,86,76,91],N[4])
  path([69,83,62,86,65,91],S[2],2)
  path([62,87,65,91,63,93],S[3],3)
  for(let x of [54,59,64,69,74])line(x,65,x,77,W[2],2)
  line(51,72,77,72,W[3],2)
  const f=p.fine
  for(let X=216;X<=296;X+=20){
    f.poly([X-4,304,X+4,304,X,319],N[2],I,2)
  }
  for(let x of [44,84]){
    rect(x-2,62,x+2,78,W[0],I)
    oval(x,66,3,5,F[2],I);oval(x,68,2,3,G[4])
  }
  rect(29,35,98,55,W[1],I)
  for(let x=36;x<97;x+=11)window(x,38,4,51,W)
  path([29,54,98,54],W[3],3)
  roof(64,26,26,40,13,B)
  snow(p,24,36,80)
  for(let x of [39,90])snow(p,x,26,7)
  for(let s of [-1,1]){
    let x=64+s*40
    icePeak(p,x,47,18,98)
    tree(x+4*s,108,47,true);tree(x-s*9,110,33,true)
    drift(p,x+s*4,110,8,3)
  }
  path([85,99,91,103,97,107],W[1],2)
  path([85,98,91,102,97,106],N[5],.75)
  for(let i=0;i<3;i++){
    let x=85+i*6,y=101+i*4
    rect(x-1,y-5,x+1,y+3,W[2],D);line(x-2,y-6,x+1,y-6,N[5])
  }
}

function frost(p){
  const {rect,line,oval,poly,path,star,tree,window,spire,pillar}=p
  icePeak(p,32,42,24,91);icePeak(p,99,32,20,80)
  poly([7,95,24,76,96,67,120,94,113,110,73,120,38,113,12,104],B[1],I)
  poly([8,95,23,83,94,75,119,94,108,99,76,102,44,99],N[4],N[2])
  for(let s of [-1,1]){
    const x=64+s*24
    ashlar(p,x-12,59,24,30,N)
    for(let dx of [-6,5])window(x+dx,63,4,83,N)
    spire(x,39,15,21,B);snow(p,x-14,58,28)
    pillar(x+10*s,54,2,90,N)
    tree(64+s*49,97,32,true)
  }
  ashlar(p,46,40,36,49,N)
  poly([44,43,64,12,84,43],B[2],I)
  poly([48,41,64,15,60,40],B[4])
  line(64,17,79,42,B[1],3)
  star(64,13,10,N,8)
  poly([47,65,47,42,64,27,81,42,81,65],N[5],B[0])
  poly([50,64,50,44,64,32,78,44,78,64],B[0],N[2])
  line(64,24,64,31,G[3])
  path([59,28,64,23,69,28],N[5])
  for(let x of [45,83]){
    pillar(x,39,3,89,N);spire(x,25,5,15,B)
  }
  // 钟和吊环共用清晰的深色底，钟口只留一道亮边。
  const f=p.fine
  f.oval(256,153,11,15,null,G[1],5)
  f.oval(256,153,10,15,null,G[4],2)
  line(64,36,64,43,G[2],3)
  oval(64,46,7,6,G[3],I)
  poly([57,46,71,46,72,54,76,58,52,58,56,54],G[2],D)
  poly([58,44,64,42,65,56,55,56],G[3])
  line(59,45,58,53,G[4],2);line(60,44,62,43,G[5])
  oval(64,59,12,3,G[4],I);oval(64,60,10,2,G[0])
  oval(64,62,2,2,G[3],D)
  path([52,65,56,67,72,67,76,65],G[2])
  path([56,64,59,65,69,65,72,64],N[5])
  gate(p,64,68,9,88,N)
  for(let x of [51,77])pillar(x,66,2,90,N)
  // The flight rests on a continuous abutment, including the turn below the snow shelf.
  poly([50,89,77,89,90,96,84,106,65,118,63,122,38,122,40,114,57,105,59,99],N[2],B[0])
  for(let i=0;i<11;i++){
    let x=64+Math.round(13*Math.sin(i*.47)),y=89+i*3
    line(x-10,y,x+10,y,N[2],3)
    line(x-10,y-1,x+10,y-1,N[5],2)
    for(const s of [-1,1])line(x+11*s,y-1,x+11*s,y+2,B[1],1.5)
  }
  tree(27,110,29,true);tree(99,109,27,true)
  drift(p,35,112,9,3);drift(p,84,114,9,4)
}

function sunHall(p){
  const {line,rect,poly,dome,star,window,oval,steps,path,pillar}=p
  // Brass sun court and the bifurcated turquoise spring
  poly([8,90,18,62,110,60,121,89,98,107,65,118,31,109],S[2],I)
  for(let s of [-1,1]){
    let x=64+s*34
    ashlar(p,x-13,46,26,34,T)
    for(let dx of [-6,6])window(x+dx,54,4,68,S)
    cornice(p,x-15,44,x+15,G)
    for(let dx of [-11,-5,1,7])rect(x+dx,40,x+dx+3,44,S[4],D)
    let horn=[x+s*5,43,x+s*9,33,x+s*8,26,x,21,x+s*3,29,x+s*2,34,x-s*4,41]
    poly(horn,G[2],D);path([x+s*4,40,x+s*6,31,x+s*3,25],G[4])
  }
  for(let x of [30,98]){
    // A side landing under each window pair leads to a recessed lower door.
    p.arch(x,69,4,79,W[1],D)
    line(x,71,x,78,W[3],.5)
    steps(x,78,9,14,23,S)
  }
  ashlar(p,41,31,46,49,T)
  dome(64,15,22,17,G)
  star(64,13,7,G,8)
  cornice(p,39,32,89,G)
  for(let x of [43,85]){
    pillar(x,36,3,80,S)
    poly([x-4,43,x+4,43,x+4,58,x,63,x-4,58],R[2],D)
    star(x,50,4,G)
  }
  poly([48,75,48,53,64,38,80,53,80,75],S[3],D)
  poly([51,74,51,54,64,42,77,54,77,74],A[1],D)
  path([52,55,64,44,76,55],A[4])
  gate(p,64,50,10,76,G)
  steps(64,75,13,20,13,T)
  for(let s of [-1,1]){
    let q=64+52*s
    let route=[q,73,q,80,64+s*18,94,64,102]
    path(route,D,9);path(route,S[4],7);path(route,A[2],4);path(route,A[4])
    oval(q,71,4,4,G[2],D)
  }
  for(let s of [-1,1]){
    const a=64+s*34
    // Each walkway crosses the channel on a stone arch.
    rect(a-8,86,a+8,101,S[2])
    for(let j=0;j<5;j++){
      const y=86+j*3
      line(a-7,y,a+7,y,S[1]);line(a-7,y+1,a+7,y+1,S[4])
    }
    for(const u of [-8,8]){
      rect(a+u-1,86,a+u+1,101,S[3],D)
      line(a+u,87,a+u,99,S[5],.5)
    }
    line(a-9,86,a+9,86,S[2],2);line(a-9,85,a+9,85,S[5])
  }
  oval(64,104,23,11,T[1],I)
  oval(64,101,23,10,S[4],D)
  oval(64,101,19,7,A[2],D)
  oval(64,101,12,4,A[3])
  const f=p.fine
  for(const s of [-1,1]){
    f.path([256,365,256+s*19,362,256+s*28,365,256+s*42,395],A[4],3)
    f.path([256+s*23,363,256+s*29,365,256+s*39,386],A[5])
    f.oval(256+s*43,398,8,2,null,A[5])
  }
  oval(64,97,4,4,G[2],I);line(64,90,64,96,A[4],2)
  oval(64,90,8,3,G[3],D);line(59,89,67,89,G[5])
}
