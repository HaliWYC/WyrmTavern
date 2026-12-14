// 扇脊、红峡与旧火口。p 排定建筑比例，p.fine 在同一张画布落下金工、砌缝与织纹。
import {I,D,W,S,T,R,G,B,N,A,L,P,K,F} from './pen.mjs'

// 金属包边上的半圆铆钉和切面镶石，尺寸皆为原生像素。
function rivet(f,x,y,r=3,t=G){
 f.oval(x,y+1,r+1,r,t[0],I)
 f.oval(x,y,r,r,t[2],t[0])
 f.line(x-r+1,y,x,y-r+1,t[4])
 f.dot(x-1,y-1,t[5])
}

function jewel(f,x,y,w,h,t){
 f.poly([x-w,y,x,y-h,x+w,y,x,y+h],t[1],I,2)
 f.poly([x-w+2,y,x,y-h+2,x-1,y+1],t[4])
 f.poly([x,y-h+2,x+w-2,y,x,y+1],t[3])
 f.poly([x-w+2,y+1,x-1,y+1,x,y+h-2],t[2])
 f.path([x-w+2,y,x,y-h+2,x+w-2,y],t[5])
 f.line(x-2,y-1,x-1,y-3,t[5])
}

// 凿分盘道石板。只有横缝在折点间等分，盘道走向由地貌决定。
function pavement(f,points,half,spacing,t=S){
 for(let i=2;i<points.length;i+=2){
  const x=points[i-2],y=points[i-1],dx=points[i]-x,dy=points[i+1]-y
  const len=Math.hypot(dx,dy),nx=-dy/len,ny=dx/len
  const n=Math.max(1,Math.round(len/spacing))
  for(let j=0;j<n;j++){
   const u=x+dx*(j+.5)/n,v=y+dy*(j+.5)/n
   const a=u-nx*half,b=v-ny*half,c=u+nx*half,d=v+ny*half
   f.line(a,b,c,d,t[2]);f.line(a+ny,b-nx,c+ny,d-nx,t[5])
  }
 }
}

function stonework(f,x,y,w,h,t,bw=26,bh=12){
 for(let v=y,j=0;v<y+h;v+=bh,j++){
  f.line(x,v,x+w,v,t[1])
  for(let u=x+(j%2?Math.round(bw/2):0);u<=x+w;u+=bw){
   f.line(u,v,u,Math.min(v+bh-1,y+h),t[1])
   if(u+4<x+w)f.line(u+2,v+2,Math.min(x+w-1,u+bw-3),v+2,t[4])
  }
 }
}

// 裂岩的节理沿脊线折转。尖峰背光面偏暗，向阳岩棱带一线石英。
function peak(p,x,y,w,h,r=B){
 const {poly,path,line}=p, b=y+h, a=x-w, c=x+w
 const u=y+Math.round(h*.31),v=y+Math.round(h*.64)
 poly([a,b,a+2,v,x-7,u,x-7,u-5,x,y,x+7,u-4,x+7,u+3,c-3,v-2,c,b-7,c-4,b],r[1],I,2)
 poly([a+2,b-3,a+4,v,x-5,u-1,x,y+2,x+2,u,x-1,u+6,x-4,v-1,x-2,v+4,x-6,b-2],r[3])
 poly([x+3,u,x+6,u+3,c-5,v,c-3,b-9,x+6,v+5,x+5,v-2,x+2,v],r[2])
 path([x-1,y+5,x-5,u,x-3,u-3,x-4,u+4,a+6,v,x-5,v-5,a+3,b-6],r[4],2)
 path([x+1,y+6,x+1,u-3,x+3,u,x-1,u+8,x-2,v+3,x+1,v-2,x-3,b-6],r[0])
 path([x-4,u+10,x-8,v,x-6,v-2],r[2])
 line(x+5,v-9,c-5,b-11,r[0])
 const f=p.fine
 f.path([4*x,4*y+14,4*x-15,4*u,4*x-6,4*u-6,4*x-22,4*v-17],r[5])
 f.path([4*x+9,4*u+6,4*x+16,4*u+19,4*x+12,4*u+23,4*x+20,4*v],r[3],2)
 f.path([4*x-20,4*v+9,4*x-28,4*v+20,4*x-24,4*v+16,4*x-38,4*b-16],r[1])
}

// 台地边缘采用不等宽的崩落断面，留出横向岩层。
function ledge(p,x,y,w,h,r=S){
 const {poly,path,line}=p,b=y+h,q=x+w
 poly([x,y+6,x+4,y,x+13,y+2,q-6,y-2,q,y+5,q-3,b-5,q-14,b,x+12,b-1,x+4,b-6],r[1],I,2)
 poly([x+2,y+6,x+5,y+1,x+13,y+3,q-7,y,q-2,y+4,q-11,y+9,x+9,y+11],r[3])
 path([x+2,y+6,x+9,y+8,q-11,y+6,q-5,y+3],r[4],2)
 for(let i=x+7;i<q-6;i+=10){
  const u=i%7
  poly([i,y+11,i+6,y+10,i+4,b-6-u,i-1,b-5],r[2])
  line(i,y+12,i-1,b-8-u,r[3])
  line(i+5,y+13,i+3,b-5,r[0])
  if(h>25){
   const k=i*4,t=y*4
   p.fine.path([k+4,t+46,k+2,t+63,k+8,t+58,k+1,b*4-31],r[4])
   p.fine.line(k+13,t+51,k+9,b*4-32,r[1],2)
  }
 }
}

function brass(p,points){
 p.path(points,I,5);p.path(points,G[2],3)
 p.path(points.map((v,i)=>i%2?v-1:v),G[4])
 p.fine.path(points.map((v,i)=>v*4-(i%2?6:1)),G[5])
 p.fine.path(points.map((v,i)=>v*4+(i%2?4:1)),G[1])
}

function fanHall(p){
 const {line,rect,poly,path,oval,arch,window,steps,dot}=p
 const f=p.fine
 peak(p,34,25,19,67,B);peak(p,92,18,20,78,K)
 peak(p,64,6,26,78,B);peak(p,19,48,13,57,K);peak(p,108,45,12,62,B)
 ledge(p,7,94,114,21,K)
 // 折扇形承梁，开口嵌进石壁。
 poly([41,86,26,38,39,29,48,30,54,18,64,14,74,18,80,30,89,29,102,38,87,86],K[1],I,2)
 for(const [a,b,c,d] of [[27,38,39,30],[40,30,48,31],[50,30,56,19],[57,18,64,15],[64,15,71,18],[72,19,78,30],[80,31,88,30],[89,30,101,38]]){
  poly([a,b,c,d,64,78],a<64?B[3]:B[2],K[0])
  path([a,b,c,d],G[3],2)
  const rib=a<64?a:c,top=a<64?b:d
  line(rib,top,64,79,G[3],2);line(rib+(a<64?2:-2),top+2,64,75,G[4])
  // 八瓣彩釉瓦，下部缩向同一消失点。
  for(let row=1;row<=6;row++){
   const t=row*.083,xx=k=>Math.round((k*(1-t)+64*t)*4),yy=k=>Math.round((k*(1-t)+78*t)*4)
   f.line(xx(a)+4,yy(b),xx(c)-4,yy(d),B[1])
   f.line(xx(a)+4,yy(b)+2,xx(c)-4,yy(d)+2,B[4])
  }
  f.line(rib*4,top*4,256,311,G[5]);rivet(f,rib*4,top*4,3)
 }
 rivet(f,256,60,3)
 for(const sign of [-1,1]){
  const x=i=>64+sign*i
  poly([x(18),61,x(51),76,x(51),103,x(20),110],sign<0?S[2]:S[1],I,2)
  for(let i=0;i<=6;i++){
   const a=i===0?40:i===1?33:22,b=i===6?45:50,y=303+i*16
   f.line(4*x(a),y,4*x(b),y,S[0])
   f.line(4*x(a),y+2,4*x(b-1),y+2,S[3])
   for(let j=a+3+i%2*4;j<b;j+=9)f.line(4*x(j),y,4*x(j),y+10,S[1])
  }
  poly([x(17),52,x(54),73,x(56),81,x(17),66],K[3],I,2)
  for(let j=22;j<54;j+=6)line(x(j),55+(j-22)*.56,x(j+2),62+(j-22)*.56,B[4])
  brass(p,[x(18),64,x(55),80])
  for(let i=0;i<3;i++)window(x(27+9*i),76+i*4,3,102-i,S,true)
  for(let i=0;i<3;i++){
   const u=x(27+9*i)*4,v=322+i*16
   f.path([u-13,v-14,u,v-21,u+13,v-14],G[0],3);f.line(u-12,v-15,u,v-22,G[4])
   f.rect(u-13,405-4*i,u+13,407-4*i,S[4],S[1])
  }
  line(x(20),106,x(51),100,G[4],2)
 }
 // 轴线两边错进三道石门，心部保留暖光。
 poly([42,104,42,61,56,43,56,24,64,16,72,24,72,43,86,61,86,104],B[1],I,2)
 poly([44,101,44,62,58,44,58,25,64,19,64,45,51,65,51,101],B[3])
 for(const sign of [-1,1]){
  const x=i=>64+sign*i
  brass(p,[x(6),43,x(6),26,64,20])
  for(let j=0;j<3;j++)brass(p,[x(21-5*j),100,x(21-5*j),62+7*j,64,40+14*j])
  for(let j=0;j<3;j++){
   const u=x(21-5*j)
   rect(u-2,97-j,u+2,103,G[2],D);line(u-1,98-j,u+2,98-j,G[5])
  }
 }
 poly([55,100,55,79,64,68,73,79,73,100],W[0],I,2)
 poly([58,100,58,82,64,73,70,82,70,100],W[2],I)
 for(let x=59;x<=69;x+=3)line(x,83,x,98,W[0])
 line(64,76,64,99,G[3]);line(58,91,70,91,G[3])
 poly([56,49,64,31,72,49,64,60],G[3],I,2)
 poly([61,48,64,37,67,48,64,54],A[2],D)
 line(62,47,64,40,A[5]);dot(63,48,A[4])
 for(const side of [-1,1]){
  for(const [j,v] of [[84,251],[64,277],[44,304]]){
   const u=256+side*j
   for(let a=v+17;a<376;a+=26){
    f.rect(u-6,a,u+6,a+3,G[2],G[0]);f.line(u-5,a,u+5,a,G[5])
   }
   f.line(u+side*7,v+3,u+side*7,379,G[4])
  }
  for(let i=0;i<3;i++)rivet(f,256+side*(84-i*20),250+i*28,5)
  // 门板细榫和一对可辨认的圆环拉手。
  for(const x of [241,251,263,275])f.line(x,335,x,395,W[3])
  for(const y of [337,384]){
   const x=256+side*15
   f.rect(x-10,y,x+9,y+5,K[2],I);f.line(x-9,y+1,x+8,y+1,N[3])
   rivet(f,x,y+3,2)
  }
  const x=256+side*11
  f.oval(x,363,6,7,null,I,5);f.oval(x,363,6,7,null,G[3],2)
  rivet(f,x,355,4)
 }
 jewel(f,256,188,17,39,A)
 f.path([233,193,256,223,279,193],G[1],2)
 f.path([234,191,256,220,278,191],G[5])
 jewel(f,256,232,5,7,G)
 steps(64,101,12,24,20,S)
 for(const x of [42,86]){
  rect(x-4,95,x+4,104,K[2],I);oval(x,94,5,3,G[2],D)
  poly([x-3,92,x+2,84,x+1,89,x+4,87,x+2,94,x-2,94],F[3],D);line(x,91,x,93,F[5])
  f.rect(x*4-11,390,x*4+11,409,K[1],K[0])
  jewel(f,x*4,399,6,8,G)
  f.path([x*4-17,377,x*4-9,382,x*4+9,382,x*4+17,377],G[4],2)
  f.poly([x*4-6,372,x*4+2,359,x*4+5,373],F[5])
 }
}

// 两处关楼高低分开，天秤悬在两道险隘相接的空隙里。
function weighPass(p){
 const {line,rect,poly,path,oval,arch,window,roof,flag,tree,bush}=p
 const f=p.fine
 peak(p,20,35,14,69,K);peak(p,106,53,13,56,B)
 peak(p,42,49,13,69,B);peak(p,88,67,15,53,B)
 ledge(p,7,66,45,47,S);ledge(p,79,80,41,34,S)
 // 岩鼻上的回转山道。
 const road=[30,61,19,71,43,81,39,89,18,94,14,100,17,107,42,116]
 path(road,W[0],10);path(road,S[3],7);path(road,S[5],2)
 path([100,73,111,80,108,92,94,100,101,111],S[1],9)
 path([100,73,111,80,108,92,94,100,101,111],S[4],5)
 pavement(f,road.map(k=>k*4),13,20)
 pavement(f,[400,292,444,320,432,368,376,400,404,444],9,15)
 p.steps(42,115,4,6,5,S)
 p.steps(101,110,3,5,5,S)
 tree(12,82,24);bush(33,96,6);bush(106,94,6);tree(91,92,15)
 // 两道斜撑把横梁的重量传入关楼侧壁，右边的承托柱藏在低楼山墙之后。
 rect(88,33,95,53,W[1],I,2)
 line(89,36,89,49,W[4])
 for(const brace of [[42,49,55,36],[91,49,78,36]]){
  path(brace,I,5);path(brace,W[2],3);path(brace,W[4],1)
 }
 rect(32,31,101,37,W[2],I,2);line(36,32,97,32,G[4])
 for(let x=44;x<96;x+=9)line(x,32,x,37,W[0],2)
 for(let x=176;x<384;x+=36){
  f.line(x+3,131,x+29,131,W[4]);f.line(x+10,144,x+30,144,W[0])
  f.path([x+3,139,x+15,138,x+23,135,x+30,139],W[1])
  rivet(f,x,135,3)
 }
 for(const [x,y,w,b] of [[99,39,13,78],[29,23,16,64]]){
  poly([x-w,y+9,x-w+4,y,x+w-4,y,x+w,y+9,x+w-2,b-1,x-w+1,b],S[3],I,2)
  poly([x+5,y+8,x+w-2,y+9,x+w-2,b-2,x+6,b],S[1])
  stonework(f,4*(x-w)+9,4*y+45,4*(w+2),4*(b-y)-50,S,20,11)
  for(let z=4*y+58;z<b*4-11;z+=17)f.line(4*x+27,z,4*(x+w)-11,z,S[0])
  arch(x-2,y+16,7,b,I,S[1],2);arch(x-2,y+19,4,b,W[0],I)
  line(x-5,y+23,x-5,b-2,T[3]);window(x+8,y+12,2,y+21,S)
  roof(x,y-6,6,w+3,14,T)
  rect(x-w-1,y+8,x+w+1,y+11,W[1],I);line(x-w,y+8,x+w,y+8,G[4])
  line(x-7,b,x+6,b,S[5],2)
  const u=x*4-8,v=4*y+92
  f.arch(u,v-27,30,b*4-3,null,S[4],2)
  for(let j=0;j<=8;j++){
   const a=Math.PI*j/8
   f.line(u+Math.cos(a)*23,v-Math.sin(a)*23,u+Math.cos(a)*30,v-Math.sin(a)*30,S[0],2)
  }
  f.arch(u,v-10,10,b*4-4,I,W[1])
  for(let z=-7;z<=8;z+=5)f.line(u+z,v-5,u+z,v+15,W[2],2)
  f.line(u-10,v+7,u+10,v+7,G[1])
 }
 for(const [x,y] of [[17,40],[18,49],[37,56],[88,55],[105,62],[89,74]]){
  line(x,y,x+3,y,W[1]);line(x+1,y+1,x+3,y+1,S[4])
 }
 path([16,41,26,36,33,39],W[1],2);path([17,40,26,35,33,38],G[3])
 oval(26,37,2,2,G[3],D)
 flag(30,5,14,T);flag(99,16,17,T)
 // 包铜砝码衡梁和有厚度的秤盘。
 line(66,35,66,59,I,5);line(66,35,66,59,G[3],3)
 oval(66,53,5,5,G[4],I,2);oval(66,53,2,2,W[0])
 brass(p,[50,58,66,54,82,57])
 f.rect(260,153,268,201,G[2],G[0])
 f.line(262,154,262,197,G[5],2)
 for(let y=161;y<=188;y+=10)f.rect(257,y,271,y+3,G[4],D)
 f.oval(264,214,18,18,G[3],I,3);f.oval(264,214,14,14,W[0],G[5])
 for(let i=0;i<12;i++){
  const a=i*Math.PI/6
  f.line(264+Math.cos(a)*10,214+Math.sin(a)*10,264+Math.cos(a)*13,214+Math.sin(a)*13,G[4])
 }
 f.line(264,214,259,205,G[4],3);rivet(f,264,214,3)
 for(const [x,top,b] of [[50,58,78],[82,57,77]]){
  path([x-10,b,x,top,x+10,b],W[0],3);path([x-10,b,x,top,x+10,b],G[4])
  line(x,top,x,b,G[2])
  poly([x-11,b,x+11,b,x+7,b+5,x,b+7,x-7,b+5],G[2],I,2)
  line(x-8,b+1,x+8,b+1,G[5]);line(x-6,b+3,x-2,b+4,G[4])
  for(const sign of [-1,1])for(let j=1;j<10;j++){
   const u=x*4+sign*j*4,v=top*4+(b-top)*j*.4
   f.oval(u,v,2,3,G[1],D);f.line(u-1,v-1,u+1,v+1,G[4])
  }
  const cx=x*4,y=b*4
  f.oval(cx,y-1,38,5,G[4],I,2);f.oval(cx,y-2,32,3,W[1],G[5])
  f.path([cx-32,y+9,cx-20,y+17,cx,y+23,cx+20,y+17,cx+33,y+9],G[1],2)
  for(let i=-2;i<=2;i++)rivet(f,cx+i*10,y+11,2)
  rivet(f,cx,top*4,5)
 }
}

// 三级梯田顺旧河阶折回，分水塔让水走石拱的顶端。
function aqueduct(p){
 const {line,path,poly,rect,oval,bush,window,arch,roof,water}=p
 const f=p.fine
 // 每道田埂后是连片坡地。树和露水的亮点不能落在透明区。
 poly([14,71,34,58,53,40,75,39,91,28,109,37,113,57,115,76,111,98,95,108,62,114,17,104,11,86],L[1],I,2)
 poly([19,78,44,55,80,40,105,41,111,70,107,90,79,105,23,97],L[2])
 ledge(p,9,78,102,38,S)
 const banks=[
 [76,31,87,25,97,26,110,37,100,44,62,45,56,51],
 [39,54,89,56,109,52,115,56,109,63,83,69,54,65,28,69,16,76],
 [13,83,34,75,62,79,100,79,115,74,115,81,104,87,83,91],
 [10,98,38,91,68,97,92,100,108,96,113,96,105,104,75,111,51,106,30,106,21,113]
 ]
 for(const bank of banks){
  const edge=dy=>bank.map((n,i)=>i%2?n+dy:n)
  path(edge(6),I,11);path(edge(6),L[1],9)
  path(edge(4),L[2],6);path(edge(2),L[4],5)
  path(bank,L[3],5);path(edge(-1),L[5]);path(edge(5),L[3])
  for(let i=2;i<bank.length;i+=2){
   const x=bank[i],y=bank[i+1]
   path([x-4,y+4,x-3,y+1,x-2,y+3,x,y-1],L[1])
   line(x+1,y+3,x+2,y-1,G[4])
   // 沿等高线成束栽植，转折处留出低矮田埂。
   const dx=4*(x-bank[i-2]),dy=4*(y-bank[i-1]),n=Math.floor(Math.abs(dx)/14)
   if(Math.abs(dx)<Math.abs(dy))continue
   for(let j=1;j<n;j++){
    const u=Math.round(x*4-dx*j/n),v=Math.round(y*4-dy*j/n+5)
    f.path([u-4,v-1,u,v+4,u+3,v-3],L[1],2)
    f.line(u,v+3,u-1,v-6,L[2],2)
    f.line(u-1,v-6,u+2,v-9,G[4])
    f.path([u-5,v+17,u,v+19,u+4,v+17],L[4])
   }
   f.line(x*4,y*4+27,x*4-dx,y*4-dy+27,L[1])
  }
 }
 for(const [x,y] of [[79,34],[51,50],[96,67],[95,41],[24,78],[102,85],[33,85],[88,94]]){
  path([x,y,x+4,y+1,x+10,y],L[2],2);line(x+3,y,x+8,y,L[5])
 }
 water(68,113,24,7,A)
 for(const [x,y,r] of [[24,53,6],[19,64,8],[32,60,8],[91,30,9],[101,34,6],[96,67,5],[41,94,9],[22,99,6]])bush(x,y,r)
 poly([31,70,31,30,50,27,64,34,64,67,49,75],S[3],I,2)
 poly([51,34,63,36,63,67,50,72],S[2],D)
 stonework(f,129,164,69,107,S,23,13)
 stonework(f,209,150,40,106,S,15,12)
 arch(42,45,6,69,S[1],W[0],2);window(42,48,4,67,A,true)
 window(56,43,3,54,S);window(56,58,3,67,S)
 for(let x=35;x<52;x+=7)window(x,32,2,40,S)
 rect(29,26,65,30,G[2],I);roof(47,16,6,21,10,A)
 rect(41,11,53,17,S[3],I);window(47,11,2,16,S)
 roof(47,6,2,10,6,A)
 f.line(119,109,258,109,G[4],2)
 for(let x=123;x<260;x+=16)rivet(f,x,114,2)
 f.arch(168,179,27,276,null,S[5],2)
 f.arch(168,197,11,262,A[0],I,2)
 f.line(163,208,163,254,A[3]);f.line(166,204,166,247,A[4])
 f.poly([160,174,176,174,173,189,163,189],A[3],I,2)
 jewel(f,168,180,4,5,G)
 // 一道长石拱，外墙沿坡投影变窄。
 for(const [x,y,b] of [[48,60,76],[64,69,88],[80,78,98]]){
  poly([x-3,y,x+3,y+3,x+2,b+3,x-4,b],S[2],D)
  line(x-2,y+2,x-3,b-1,S[5],2)
  line(x+1,y+3,x+1,b,S[3])
  for(let i=4*y+19;i<b*4-2;i+=13)f.line(4*x-10,i,4*x+6,i+2,S[1])
  if(x<80){
   const rim=[x,y+8,x+4,y+5,x+8,y+6,x+14,y+13,x+16,y+19]
   path(rim,D,7);path(rim,S[3],5);path(rim,S[4],2)
   pavement(f,rim.map(k=>k*4),8,14)
  }
 }
 // 水从涵洞流入槽内，到末端直接落入水潭，水线不再贴近地面时折成直角。
 path([45,57,82,77],I,10)
 path([42,55,81,77],A[2],7)
 path([43,55,80,75],A[4],3)
 path([50,58,79,74],A[5])
 line(46,59,77,77,S[5],2);line(48,53,83,72,S[4],2)
 // 水渠横枕、溢流槽和落水口的反光。
 for(let i=0;i<9;i++){
  const u=196+14*i,v=215+Math.round(i*7.7)
  f.line(u-2,v+2,u+1,v-4,S[1],2)
  f.line(u-8,v+23,u-12,v+29,S[1],2)
 }
 f.poly([307,296,330,304,340,313,342,364,339,381,341,418,345,444,332,451,306,449,299,443,307,397,305,352],A[2],A[0],4)
 f.poly([310,304,325,313,324,425,332,447,307,446,310,394],A[4])
 f.path([184,222,317,295,328,305,328,373],A[5],2)
 f.path([182,234,314,307,314,395,310,431],A[1])
 for(const [x,y,h] of [[320,312,31],[325,351,41],[333,323,47],[318,369,23],[331,387,15]])f.line(x,y,x,y+h,A[5])
 f.path([306,292,330,301,341,309],S[1],5)
 f.path([306,290,330,298,341,305],S[5],3)
 f.line(307,304,338,319,A[1],2)
 f.oval(314,448,35,6,A[3],A[4],2)
 for(const [x,y,r] of [[291,445,8],[301,441,8],[310,444,7],[315,438,8],[325,442,8],[334,440,6],[339,446,8]]){
  f.oval(x,y,r,6,A[4]);f.oval(x-1,y-2,r-2,4,A[5])
 }
 f.path([280,447,299,450,316,447,331,450],A[5],3)
 for(const [x,y,w] of [[245,455,15],[263,460,32],[301,455,27],[208,447,10],[294,467,13]]){
  f.line(x,y,x+w,y,A[4],2);f.line(x+3,y-2,x+w-3,y-2,A[5])
 }
 for(const [x,y] of [[292,429],[284,435],[301,431],[336,428],[278,445]])f.oval(x,y,3,2,A[5],A[4])
}

// 断脉岩庭。山体裂纹与双尖碑的矿脉同向，门额使用下折的岩纹。
function riftCourt(p){
 const {path,poly,line,rect,steps,oval}=p
 const f=p.fine
 peak(p,44,17,16,72,K);peak(p,78,7,26,78,N);peak(p,102,38,14,62,B)
 path([79,10,65,32,74,29,64,46,82,37,74,54],K[0],5)
 path([79,10,65,32,74,29,64,46,82,37,74,54],G[3],2)
 f.path([314,40,262,125,298,113,263,172],G[5],2)
 f.path([271,107,254,113,264,93,248,100],G[3],3)
 ledge(p,9,88,110,27,N)
 poly([30,92,30,52,47,35,56,36,64,44,72,36,81,35,98,52,98,92],B[1],I,2)
 for(const [k,r] of [[0,N],[1,B],[2,K]]){
  const d=6*k
  const lintel=[32+d,93,32+d,55+d,47+d,39+d,54+d/2,39+d,64,48+d,74-d/2,39+d,81-d,39+d,96-d,55+d,96-d,93]
  path(lintel,K[0],7);path(lintel,r[2],5)
  path(lintel.map((n,i)=>i%2?n-2:n),r[4],2)
  f.path(lintel.map((n,i)=>4*n+(i%2?4:0)),r[1],2)
  f.path(lintel.map((n,i)=>4*n-(i%2?9:0)),r[5])
  for(const s of [-1,1]){
   const x=256+s*4*(32-d),v=4*(55+d)
   for(let j=0;j<=4;j++){
    f.line(x-8,v+j*21,x+8,v+j*21-3*s,r[1])
    f.line(x-8,v+j*21+2,x+8,v+j*21-3*s+2,r[4])
   }
   const stop=4*(15-2*k)
   for(let q=10;q<stop;q+=16)f.line(x-q*s-6,v-q+5*s,x-q*s+6,v-q-5*s,r[1],2)
  }
 }
 // 主拱的三枚叠片，倒置的矿晶龛顶。
 f.poly([237,197,256,210,275,197,271,218,256,235,241,218],K[1],I,2)
 f.path([238,199,256,212,274,199],N[4])
 jewel(f,256,219,8,11,G)
 const gate=[49,93,49,76,60,64,68,64,79,76,79,93]
 poly(gate,K[0],I);path(gate,N[4],3)
 path([53,93,53,78,61,69,67,69,75,78,75,93],G[2],2)
 poly([58,89,60,81,64,78,68,81,70,89],G[1],I)
 oval(64,80,2,4,G[4]);line(64,77,64,81,G[5])
 f.oval(256,347,22,5,K[0],G[1],2);f.oval(256,345,16,3,G[3],G[2])
 jewel(f,256,317,12,22,G)
 for(const [x,y] of [[235,318],[273,305],[266,332],[241,301]])f.line(x,y-2,x,y+2,G[4])
 steps(64,92,15,28,28,N)
 for(const [x,y,h] of [[22,35,65],[104,42,59],[39,72,30],[89,72,30]]){
  const b=y+h,w=h>40?8:5
  poly([x-w,b,x-w+2,y+13,x,y,x+w-2,y+13,x+w,b],B[1],I,2)
  poly([x-w+2,b-2,x-w+3,y+13,x,y+3,x,b-2],N[3])
  poly([x,y,x+5,y+12,x,y+20,x-5,y+12],G[2],I)
  path([x-3,y+12,x,y+4,x,y+16],G[5])
  rect(x-w-2,b-5,x+w+2,b+4,N[2],I);line(x-w,b-4,x+w,b-4,N[5],2)
  line(x-w+1,b-8,x+w-1,b-8,G[3],2)
  const u=4*x,t=4*y+47
  jewel(f,u,t,18,34,G)
  const edge=4*w-10
  for(const s of [-1,1]){
   f.line(u+s*(edge-6),t+17,u+s*edge,4*b-38,s===1?B[3]:N[5],2)
   f.line(u+s*(edge-1),t+10,u+s*(edge+4),4*b-37,s===1?B[0]:N[2])
  }
  if(h>40){
   f.path([u-13,t+15,u,t+39,u+13,t+15],K[1],2)
   f.line(u,t+38,u,t+49,G[4],2)
   for(const s of [-1,1])f.path([u+s*23,t+106,u+s*17,t+126,u+s*23,t+119,u+s*19,t+135],s===1?B[3]:N[1])
  }
 }
 for(const [x,y] of [[22,68],[104,75]]){
  poly([x-4,y,x,y-9,x+4,y,x,y+9],B[1],I)
  poly([x-2,y,x,y-5,x+2,y,x,y+5],G[3],G[0]);line(x,y-2,x,y+1,G[5])
  jewel(f,4*x,4*y,9,20,G)
  for(let j=0;j<3;j++){
   const t=(x===22?81:84)+j*3
   path([x-4,t,x,t+2,x+4,t],N[1]);line(x-4,t+1,x-1,t+2,N[4])
  }
 }
 for(const x of [22,39,89,104]){
  const y=x===22?96:x===104?97:98
  rect(x-7,y,x+7,y+3,K[1],I)
  line(x-6,y+1,x+6,y+1,N[4])
  for(const z of [-3,0,3])line(x+z,y+5,x+z,y+7,B[0])
 }
 for(let j=0;j<7;j++){
  const y=374+j*16
  for(let i=-1;i<=1;i++){
   const x=256+i*(35+j*4)+(j%2?11:-5)
   f.line(x,y,x+i*2,y+12,N[1])
   f.line(x+1,y,x+i*2+1,y+11,N[4])
  }
 }
 for(const x of [52,76])oval(x,75,1,1,G[4])
 for(const [x,y] of [[18,109],[103,113],[113,108],[28,114]])poly([x-4,y+3,x,y-4,x+5,y+2],K[2],I)
}

// 红崖半腰的上下两层列柱廊。坡道绕石嘴转过两道弯，门楼压在最高处。
function cliffPalace(p){
 const {line,rect,poly,path,arch,pillar,window,bush,oval}=p
 const f=p.fine
 ledge(p,11,29,54,82,T);ledge(p,23,18,44,75,T);ledge(p,53,58,60,51,T)
 for(const [x,y,k] of [[19,44,4],[28,39,7],[13,73,5],[40,92,7],[86,100,6],[100,74,8]])bush(x,y,k,L)
 function gallery(x,y,n,dy){
  const right=x+12*n
  poly([x-3,y,x-3,y+29,right+3,y+n*dy+(dy>0?20:29),right+3,y+n*dy],S[3],I,2)
  for(let i=0;i<n;i++){
   const a=x+12*i,b=y+i*dy
   arch(a+6,b+5,5,b+25,W[0],S[2],2)
   const u=4*a+24,v=4*b
   f.arch(u,v+21,19,v+98,null,S[4],2)
   f.arch(u,v+31,11,v+95,T[1],R[0],2)
   f.line(u-8,v+45,u-8,v+93,T[3],2)
   f.path([u-10,v+57,u,v+63,u+10,v+57],G[3],2)
   jewel(f,u,v+50,4,6,G)
   f.line(u,v+65,u,v+92,T[0])
  }
  for(let i=0;i<=n;i++){
   const u=x+12*i,v=y+i*dy
   const foot=dy>0&&i===n?18:26
   pillar(u,v+4,2,v+foot)
   // 柱头涡卷、细凹槽、受光的石柱脚。
   for(const s of [-1,1]){
    const cx=4*u+s*8,cy=4*v+22
    f.oval(cx,cy,5,5,S[4],S[0]);f.oval(cx,cy,2,2,S[1])
    f.dot(cx-1,cy-1,S[5])
   }
   for(let j=-4;j<=4;j+=4){
    f.line(4*u+j,4*v+29,4*u+j,4*v+foot*4-11,S[1])
    f.line(4*u+j+1,4*v+29,4*u+j+1,4*v+foot*4-11,S[4])
   }
  }
  for(const off of [2,27]){
   const inset=off===27&&dy>0?8:0
   const edge=[x-4,y+off,right+4-inset,y+off+n*dy-inset*dy/12]
   path(edge,S[0],5);path(edge,S[3],3);path(edge.map((v,i)=>i%2?v-1:v),S[5])
   for(let i=0;i<3*n;i++){
    const u=x*4+i*16,v=(y+off)*4+i*dy*4/3
    f.line(u,v,u,v+4,S[1],2);f.line(u+1,v,u+1,v+4,S[4])
    if(off===2)f.line(u+5,v+2,u+11,v+3,G[1])
   }
  }
 }
 // 台前石砌壁面，列柱内侧的阴影连成一线。
 poly([34,51,114,65,110,73,43,85,29,69],T[1],W[0])
 stonework(f,157,220,241,89,T,36,16)
 gallery(41,30,6,2)
 gallery(51,70,5,-2)
 poly([34,29,61,14,83,17,118,41,79,33],T[2],I,2)
 for(let i=0;i<6;i++){
  const x=258+i*12,y=63+i*2,dx=65+11*i,dy=64+3*i
  f.line(x,y,x+dx,y+dy,T[1],3)
  f.line(x,y+2,x+dx,y+dy+2,T[4])
  for(let j=1;j<6;j++){
   const u=x+dx*j/6,v=y+dy*j/6
   f.line(u,v,u+12+j*1.8,v+2+j/2,T[1])
  }
 }
 poly([32,31,56,14,83,36],S[3],I,2)
 poly([43,29,56,19,72,33],R[1],S[5],2)
 poly([49,26,56,28,65,26,58,31,54,31],G[4],G[1])
 for(const s of [-1,1]){
  f.path([224,78,224+72*s,130+s*6,224+9*s,122],S[2],2)
  for(let j=0;j<4;j++){
   const u=224+s*(27-4*j),v=101+j*4
   f.poly([u,v,u-s*13,v+4,u-s*17,v+10,u-s*7,v+7],G[3],G[0])
  }
 }
 jewel(f,224,111,8,11,R)
 path([47,10,54,13,56,7,58,13,65,9,60,16,52,16,47,10],D,4)
 path([47,10,54,13,56,7,58,13,65,9,60,16,52,16,47,10],G[3],2)
 // 由下段连续的石坡接入下廊。石墩承住两处外挑的转角。
 poly([20,72,39,77,73,84,74,108,55,114,39,122,27,110],T[0],I,2)
 poly([22,73,54,83,49,105,39,107,32,94,28,86],T[2])
 poly([34,90,44,94,40,107,32,113],T[1])
 for(const [x,b] of [[28,96],[33,99],[41,101],[46,100],[53,98],[60,97],[68,93]]){
  line(x,82,x,b,T[3]);line(x+2,84,x+1,b+3,T[1])
 }
 path([29,79,39,85,63,88,72,93],W[0],3)
 path([36,107,49,101,68,98],S[1],2)
 const way=[43,56,30,61,25,70,28,77,39,81,59,82,72,87,78,96,75,102,63,108,46,111,39,116]
 path(way,W[0],12);path(way,S[3],10);path(way,S[4],6)
 path(way.map((v,i)=>i%2?v-3:v-1),S[5],2)
 pavement(f,way.map(v=>4*v),16,30)
 // 两次转角处用矮柱扶栏压住盘道边缘。
 for(const rail of [[158,207,116,226,85,264,88,303,120,323,160,337,237,342],[312,368,328,389,309,420,263,445,196,456]]){
  f.path(rail,W[0],5);f.path(rail,S[3],3)
  f.path(rail.map((v,i)=>i%2?v-2:v),S[5])
  for(let i=0;i<rail.length;i+=2){
   const u=rail[i],v=rail[i+1]
   f.rect(u-4,v-4,u+4,v+10,S[2],D)
   f.line(u-2,v-3,u-2,v+8,S[5],2)
   f.oval(u,v-5,6,3,S[4],W[1])
  }
 }
 for(let i=0;i<7;i++)line(43+i*11,34+i*1.8,43+i*11,37+i*1.8,S[1])
 p.steps(39,115,5,8,6,S)
 bush(86,104,7,L);bush(98,98,4,L);bush(26,108,7,L)
}
export default {
 'crags-c1':fanHall,'crags-c2':weighPass,'crags-c3':aqueduct,'crags-sanctuary':riftCourt,
 'gorge-c1':cliffPalace,'gorge-c3':ropeCourt,'gorge-sanctuary':galleryShrine,
 'mesa-c2':calderaGate,'mesa-c3':market,'mesa-sanctuary':emberFont
}

// 换索阶院。岩隙中悬挂小厢，辘轳压在两岸高处。
function ropeCourt(p){
 const {line,path,poly,rect,oval,arch,window,bush,roof,wheel,water}=p
 const f=p.fine
 water(61,114,30,6,A)
 peak(p,32,24,20,87,S);peak(p,95,32,23,78,W)
 poly([9,106,13,68,24,36,34,18,50,20,42,50,48,62,33,92,39,111],S[2],I,2)
 poly([78,61,98,38,111,41,119,97,112,111,77,114,85,88],T[1],I,2)
 path([15,99,19,70,34,36,36,23],S[4],5)
 path([19,89,23,77,20,87,26,65,35,53,31,64,41,41],S[1],3)
 path([34,103,28,90,34,71,45,59],W[1],3)
 line(96,69,84,105,T[3],5)
 // 崖隙两壁的斜层方向相反，露出的浅石芯比外沿窄。
 for(const [u,v,h] of [[139,327,62],[88,362,39],[410,298,38],[431,323,58]]){
  const s=u>250?1:-1
  f.path([u,v,u+s*11,v+20,u+s*7,v+18,u+s*18,v+h],W[0],2)
  f.path([u-3,v+7,u+s*7-3,v+26,u+s*10,v+h-6],S[3],2)
 }
 for(const [x,y,r] of [[26,32,7],[21,48,5],[16,94,6],[108,73,7],[99,39,9]])bush(x,y,r)
 // 右壁两次折阶，沿内侧升高。
 const trail=[98,110,91,104,86,96,96,88,111,80,106,73,93,68,90,59]
 path(trail,I,10);path(trail,S[3],7);path(trail,S[4],4)
 pavement(f,trail.map(k=>4*k),12,18)
 poly([87,107,96,108,107,107,109,110,102,113,89,113,82,117,75,116],W[3],I)
 for(let x=88;x<106;x+=4)line(x,109,x-1,112,W[1],.5)
 for(const x of [87,104]){
  line(x,107,x,111,I,2);line(x,107,x,111,W[3])
  oval(x,107,1,.5,S[4],W[0],.5)
 }
 poly([80,38,104,37,110,56,109,66,80,61],S[3],I,2)
 stonework(f,324,179,103,61,S,27,13)
 // 山道从门洞出发，上口不被整扇窗堵住。
 arch(91,46,6,63,S[2],D)
 arch(91,48,4,63,W[0],I)
 line(89,52,89,62,W[2]);line(91,51,91,62,W[2])
 line(86,63,96,64,S[4],2)
 window(102,47,3,62,S)
 roof(94,30,7,19,13,T)
 // 锚架和嵌在左壁的手绞台。
 for(const [x,y] of [[19,77],[28,60],[36,40],[16,85]]){
  path([x-3,y+4,x,y,x+2,y+1,x+4,y-2],S[1])
  line(x-2,y+2,x,y-1,S[4])
 }
 rect(25,56,47,60,W[2],I);line(26,57,46,57,G[4])
 path([29,56,34,28,44,28,44,56],I,5)
 path([29,56,34,28,44,28,44,56],W[3],3)
 path([31,54,44,41,32,31],I,3);path([31,54,44,41,32,31],G[3])
 path([32,61,42,73,46,60],W[0],3);path([32,61,42,73,46,60],W[4])
 const towpath=[27,61,24,69,16,75,20,86,34,93,35,102,30,108]
 path(towpath,W[0],7)
 path(towpath,S[2],5)
 pavement(f,towpath.map(k=>4*k),9,14)
 poly([21,106,34,106,44,110,39,113,22,110],W[3],I)
 for(let x=24;x<36;x+=3)line(x,107,x+2,110,W[1],.5)
 for(const x of [23,34]){
  line(x,105,x,110,I,2);line(x,105,x,110,W[3])
  oval(x,105,1,.5,S[4],W[0],.5)
 }
 // 井架的副绞盘与卷绳。
 f.rect(103,201,172,220,W[1],I,2)
 for(let i=0;i<11;i++){
  const x=115+i*4
  f.line(x,202,x-5,219,W[4],3)
  f.line(x-1,204,x-4,214,S[4])
 }
 for(const x of [106,159])f.rect(x,198,x+7,223,K[3],I,2)
 f.line(164,201,165,179,G[2],4);rivet(f,165,178,4)
 // 绞台的卷绳向上绕到绞盘，另一端收进轴毂。
 f.path([143,202,188,122,222,59],I,6)
 f.path([143,202,188,122,222,59],W[4],3)
 // 右立柱落在山墙前的岩座上，斜撑下端以铁箍固定。
 rect(75,27,81,63,W[1],I,2)
 rect(76,27,78,62,W[3]);line(76,28,76,61,W[4])
 poly([72,61,81,61,83,65,77,80,72,88,69,84],T[1],I,1.5)
 poly([72,63,76,64,71,84,70,82],T[3])
 rect(73,58,82,63,K[2],I);line(74,59,81,59,N[3])
 rivet(f,311,242,3,N)
 // 轮架及受力斜撑。
 rect(43,13,83,23,W[1],I,2);rect(43,14,82,17,W[3])
 for(const x of [46,77]){
  rect(x-3,12,x+3,34,W[2],I)
  line(x-2,13,x-2,33,W[4]);rect(x-4,28,x+4,32,K[2],I)
 }
 const struts=[43,40,57,20,66,20,78,40]
 path(struts,I,6);path(struts,W[3],4)
 for(const x of [43,78]){
  rect(x-3,38,x+3,42,K[2],I)
  line(x-2,39,x+2,39,N[3],.5);rivet(f,x*4,161,3,N)
 }
 wheel(62,22,13,W);oval(62,22,4,4,G[3],D);oval(61,21,1,1,G[5])
 // 大轮的分段铁箍与十字定位销。
 for(let i=0;i<20;i++){
  const a=Math.PI*i/10,u=Math.cos(a),v=Math.sin(a)
  f.line(248+u*41,88+v*41,248+u*50,88+v*50,W[0],2)
  if(i%2)rivet(f,248+u*46,88+v*46,2,N)
 }
 f.oval(248,88,12,12,null,G[1],2)
 f.rect(241,81,255,95,K[2],D,2)
 f.line(242,82,253,82,N[3]);rivet(f,248,88,3)
 for(const x of [56,68]){
  line(x,34,x,65,I,3);line(x,34,x,65,S[2])
  for(let v=140;v<248;v+=8){
   f.line(x*4-3,v,x*4+3,v+6,W[0],2)
   f.line(x*4-3,v-1,x*4+3,v+5,S[4])
   f.dot(x*4-2,v+2,G[5])
  }
 }
 rect(50,67,74,87,W[1],I,2)
 for(let x=52;x<=72;x+=5)rect(x,68,x+2,85,W[3],W[0])
 roof(62,61,8,15,9,T)
 rect(49,77,75,81,K[2],I);line(50,78,74,78,N[3])
 for(const x of [51,58,66,73])oval(x,79,1,1,G[4])
 rect(49,85,75,89,W[2],I);line(50,86,74,86,W[5])
 path([46,19,63,9,78,18],W[0],5);path([46,19,63,9,78,18],G[2],2)
 line(32,31,39,20,S[4],2)
 line(56,72,66,72,G[2],2);oval(62,81,3,3,G[2],I);oval(61,80,1,1,G[5])
 for(const x of [206,224,271,289]){
  f.rect(x-3,284,x+3,343,W[2],I)
  f.line(x-2,285,x-2,342,S[3])
  for(const v of [288,313,340])rivet(f,x,v,3,N)
 }
 f.path([209,294,223,307,236,294,249,307,262,294,275,307,288,294],G[2],3)
 f.rect(233,309,263,337,K[2],I,2);f.rect(236,312,260,334,W[1],G[2])
 jewel(f,248,323,8,10,G)
 f.path([204,353,211,359,284,359,292,353],D,2)
 for(const [u,v] of [[213,444],[247,462],[273,449]])f.line(u,v,u+15,v,A[5])
 line(44,114,48,114,A[4]);line(68,117,76,117,A[5])
}

// 阴廊石龛。一整片倾斜的页岩伸出崖壁，石廊向右隐入暗面。
function galleryShrine(p){
 const {line,path,poly,rect,oval,arch,pillar}=p
 const f=p.fine
 poly([8,66,12,40,31,24,51,21,104,51,118,69,111,87,93,90,105,103,73,117,41,114,10,103],T[0],I,2)
 poly([8,84,18,43,33,36,107,59,107,90,14,98],K[0],I,2)
 poly([7,84,14,64,12,48,24,40,27,63,20,87],T[2],I)
 path([11,80,17,65,15,53,23,43],T[4],3)
 poly([8,87,46,81,113,88,92,98,54,98,25,107,9,99],T[2],I)
 line(10,90,41,84,T[4],3)
 for(const [x,y,w] of [[39,41,14],[66,51,11],[87,60,8],[104,69,6]]){
  arch(x,y,w,86,D,T[1],3);arch(x,y+5,w-3,85,K[0],T[3],2)
  arch(x,y+10,Math.max(2,w-6),84,T[1],I)
  line(x,68+(y-41)*.42,x,82,F[3],2)
  oval(x,80,Math.max(2,w-9),2,F[4])
  pillar(x-w,y+w+3,2,87,T)
  // 石龛侧面向远处逐渐压短，拱圈刻上砌石接缝。
  const cx=4*x,cy=(y+w)*4,r=4*w
  f.arch(cx,4*y+2,r-3,338,null,T[3])
  for(let i=0;i<=10;i++){
   const a=i*Math.PI/10,c=Math.cos(a),s=Math.sin(a)
   f.line(cx+c*(r+3),cy-s*(r+3),cx+c*(r-9),cy-s*(r-9),W[0],2)
  }
  for(const d of [-1,1]){
   const a=cx+d*(r-11)
   f.line(a,cy+3,a,337,T[4])
   for(let j=cy+13;j<333;j+=15)f.line(a-4,j,a+4,j,T[1])
  }
 }
 // 主龛前灯坛和石柱，拱形向内逐层缩小。
 rect(32,80,47,84,T[3],D);rect(35,75,44,80,G[2],D)
 poly([34,74,38,66,39,59,42,68,46,72,43,76,36,76],F[2],T[0])
 line(39,68,40,74,F[5],2)
 // 斜岩流线顺层理延伸，顶部保留两处崩角。
 poly([11,41,23,30,35,17,53,14,61,19,72,19,92,32,95,39,107,41,120,65,116,71,97,66,56,44,34,36,23,42],T[2],I,2)
 poly([20,36,38,18,52,16,61,21,71,21,92,35,93,40,106,42,114,57,96,47,81,43,48,28,36,29],T[3])
 path([32,24,48,20,61,25,74,28,89,39],S[4],2)
 path([15,40,33,31,45,32,77,47,97,54,117,65],R[0],4)
 path([17,38,33,29,46,30,77,45,99,53,116,63],T[4],2)
 // 页岩沿岩层薄处散开，在拱廊上方形成连续挑檐。
 for(const fold of [[123,104,164,82,191,80,213,86],[193,98,239,119,251,117,314,142,379,185],
                    [134,129,168,132,196,142,231,156],[214,151,272,171,304,185,329,192],[336,188,353,198,381,202,420,226]]){
  f.path(fold,T[1],3);f.path(fold.map((n,i)=>i%2?n-2:n),T[4])
 }
 f.path([40,253,56,223,50,237,51,212],S[4],2)
 f.path([53,299,73,258,71,275,86,228],T[1],3)
 path([86,33,82,35,86,39,81,39,76,37],T[1],1)
 // 凿在崖缘上的细阶。
 const stair=[39,86,32,94,38,99,66,102,77,108,69,114,61,116]
 path(stair,I,11);path(stair,T[2],9);path(stair,T[4],6)
 pavement(f,stair.map(k=>k*4),15,17,T)
 path([25,111,34,108,55,113],T[3],3)
 path([41,16,50,15,61,21,70,21],S[4])
 path([46,25,57,28,66,33,74,35],T[2],2)
 path([51,26,67,32,70,32],T[5])
 path([19,95,25,89,31,88],T[0],2)
 for(const [x,y] of [[16,67],[20,57],[101,53],[107,58],[73,91],[61,90],[84,95]]){
  line(x-3,y,x+2,y+1,S[1]);line(x-2,y-1,x+2,y,T[4])
 }
 for(const [x,y,r] of [[39,62,4],[66,72,3],[87,77,2]]){
  path([x-r,y,x,y-5,x+r,y,x,y+5,x-r,y],G[3],2)
  line(x,y-3,x,y+2,G[5])
  const u=x*4,v=y*4
  f.line(u,v-4*r-5,u,v-9*r,G[3],2)
  f.path([u-10,v-6*r,u,v-7*r,u+10,v-6*r],G[3],2)
  f.oval(u,v+5*r+4,4*r,r+2,T[2],G[0])
  f.oval(u,v+5*r+2,3*r,r,F[4])
  jewel(f,u,v,r+3,3*r,F)
 }
 f.rect(139,302,178,319,T[1],G[1])
 for(let i=0;i<3;i++)jewel(f,146+12*i,310,4,6,G)
 f.path([178,343,203,345,213,355,310,358,359,350,407,350],T[1],2)
 for(const [x,y] of [[20,101],[86,101],[21,91]])poly([x-4,y+3,x-1,y-2,x+4,y,x+6,y+4],T[1],W[0])
 p.steps(61,115,4,7,6,T)
}

// 南坡驮门。缺口环脊双烟囱排汽，斜坡驮道在岩层中穿过。
function calderaGate(p){
 const {poly,path,line,rect,oval,arch,window}=p
 const f=p.fine
 function steam(x,y,s){
  for(const [dx,dy,r] of [[3,-21,3],[-2,-17,5],[2,-12,5],[0,-6,3],[0,-1,2]]){
   oval(x+dx*s,y+dy,r,r,N[3],K[2]);oval(x+dx*s-1,y+dy-1,r-1,r-1,N[5])
  }
 }
 steam(33,31,1);steam(65,39,-1)
 for(const [x,y] of [[33,29],[65,37]]){
  poly([x-8,y+41,x-4,y,x+6,y,x+10,y+41],K[2],I,2)
  line(x-3,y+3,x-6,y+37,T[3],3)
  for(let j=0;j<3;j++){
   rect(x-7,y+9*j,x+8,y+4+9*j,W[1],I)
   line(x-6,y+9*j+1,x+7,y+9*j+1,T[4])
  }
  oval(x,y,8,3,G[2],I);oval(x,y,5,2,K[0])
  const cx=4*x
  f.oval(cx,4*y,26,9,null,W[0],2)
  f.path([cx-24,y*4-3,cx-16,y*4-8,cx,y*4-10,cx+11,y*4-9],G[5])
  for(const v of [y*4+36,y*4+72]){
   f.rect(cx-23,v-3,cx+27,v+11,K[2],I,2)
   f.line(cx-22,v-2,cx+24,v-2,N[4],2)
   for(let j=-18;j<26;j+=13)rivet(f,cx+j,v+5,2,N)
   for(const d of [-1,1])f.line(cx+13*d,v-21,cx+14*d,v-6,K[0])
  }
 }
 // 风化玄武岩管柱。
 for(const [x,y,b] of [[14,65,103],[25,56,104],[39,51,106],[52,58,109],[66,64,106],[77,53,103],[88,49,101],[100,51,103],[111,59,102]]){
  poly([x-7,y+6,x-6,y,x+1,y-4,x+8,y+2,x+8,b-7,x+2,b,x-6,b-5],K[1],I,2)
  poly([x-5,y+5,x+1,y+3,x,b-4,x-5,b-8],W[2])
  poly([x-5,y,x+1,y-2,x+6,y+1,x,y+5],T[3],W[0])
  line(x+2,y+7,x+4,b-10,R[1],2)
  path([x+6,y+4,x+5,y+18,x+3,y+23,x+4,b-9],F[2])
  const u=x*4,v=y*4
  f.path([u-17,v+1,u+2,v-10,u+19,v+1],T[4])
  f.line(u+8,v+23,u+8,b*4-34,W[0])
  f.path([u-14,v+24,u-9,v+58,u-17,v+50,u-11,v+95],W[1],2)
  f.path([u+24,v+24,u+20,v+71,u+13,v+92],F[4])
 }
 // 厚石炉室，铁管弯过岩坎。
 const pipe=[14,67,14,56,21,49,44,49,53,57,53,69,59,74,76,74]
 path(pipe,I,8);path(pipe,K[3],6);path(pipe.map((v,i)=>i%2?v-1:v),G[3],2)
 for(const x of [24,39])rect(x-2,44,x+2,54,K[3],I)
 for(const x of [96,156]){
  f.rect(x-5,179,x+5,213,null,K[4])
  for(const v of [183,209])rivet(f,x,v,3,N)
 }
 f.path([51,242,51,221,82,189,177,189,207,217],S[4])
 for(const x of [22,45]){
  arch(x,61,10,87,K[2],D,2);arch(x,65,7,84,F[1],I,2)
  // 炉火位于铸铁格栅后方，轮廓错开，亮线不能横穿铁条。
  const cx=x*4
  f.poly([cx-21,317,cx-17,300,cx-9,309,cx-6,288,cx-1,294,cx+4,309,cx+15,294,cx+15,305,cx+21,315,cx+16,326,cx-13,327],F[2])
  f.poly([cx-14,319,cx-8,308,cx-6,314,cx-2,304,cx+2,311,cx+7,315,cx+11,310,cx+14,321,cx+9,327,cx-10,327],F[4])
  f.poly([cx-8,325,cx-2,315,cx+4,319,cx+6,324,cx,329],F[5])
  for(const [dx,y] of [[6,291],[-11,288],[9,302],[-19,298]])f.oval(cx+dx,y,1,2,F[3])
  for(const j of [-4,0,4])line(x+j,68,x+j,84,W[0])
  const u=x*4
  f.arch(u,249,35,346,null,K[4],2)
  f.arch(u,253,31,342,null,K[1])
  for(let i=0;i<=8;i++){
   const a=Math.PI*i/8
   f.line(u+37*Math.cos(a),284-37*Math.sin(a),u+29*Math.cos(a),284-29*Math.sin(a),K[0],2)
  }
  f.rect(u-42,337,u+41,350,K[2],I,2)
  f.line(u-39,338,u+38,338,K[4])
  for(let i=-32;i<=32;i+=16)rivet(f,u+i,344,3,N)
  for(let i=-16;i<=16;i+=16)f.line(u+i-1,275,u+i-1,333,T[2])
 }
 // 环口的主门。
 arch(85,63,21,104,K[3],I,2);arch(85,68,16,104,T[2],K[0],2)
 arch(85,73,12,104,F[1],I,2)
 for(let i=0;i<6;i++){
  const x=75+i*4;line(x,81,x,102,K[0],2)
 }
 for(const y of [83,91,98])line(73,y,97,y,K[0],2)
 poly([78,64,85,58,92,64,88,74,82,74],G[2],I);oval(85,66,2,3,F[5])
 f.arch(340,257,78,402,null,K[4],2)
 f.arch(340,263,72,403,null,K[1])
 for(let i=0;i<16;i++){
  const a=i*Math.PI/15
  if(Math.abs(Math.cos(a))<.37)continue
  const u=Math.cos(a),v=Math.sin(a)
  f.line(340+u*81,335-v*81,340+u*69,335-v*69,K[0],2)
  rivet(f,340+u*74,335-v*74,2,N)
 }
 for(const x of [266,414])for(let v=346;v<392;v+=16){
  f.rect(x-7,v,x+7,v+13,K[3],K[1])
  f.line(x-6,v+1,x+5,v+1,K[4])
 }
 for(let i=0;i<6;i++)for(const v of [333,364,392])rivet(f,300+16*i,v,2,K)
 f.poly([322,258,340,242,358,258,349,283,331,283],G[1],G[4],2)
 jewel(f,340,264,10,18,F)
 poly([73,101,98,101,106,110,99,118,39,119,25,113,24,103,45,99],K[2],I,2)
 path([85,104,78,106,61,109,48,116],W[0],13);path([85,104,78,106,61,109,48,116],S[2],9)
 path([18,91,27,94,41,92,46,98,36,104,14,109,20,114],F[0],6)
 path([18,91,27,94,41,92,46,98,36,104,14,109,20,114],F[2],3)
 path([19,91,28,94,40,92,45,98,28,105],F[4])
 pavement(f,[340,416,312,424,244,436,192,464],16,17)
 f.path([179,452,232,423,305,411,315,408],W[1],3)
 p.steps(48,115,5,7,6,S)
 f.rect(295,399,384,408,K[2],K[0],2)
 f.line(298,401,381,401,K[5],2)
 for(const x of [304,341,376])rivet(f,x,404,2,N)
 f.path([217,468,249,452,312,441,346,431],S[4],2)
 for(const [x,y] of [[349,445],[216,393],[381,423],[109,434],[148,380],[238,405]]){
  f.poly([x-10,y,x-4,y-8,x+6,y-6,x+9,y+1,x+4,y+4],K[3],K[0])
  f.line(x-8,y-2,x-3,y-7,T[3],2)
 }
 for(const [x,y] of [[100,378],[139,372],[138,403],[69,429],[73,451],[168,400]]){
  f.line(x,y,x+7,y-1,F[4],2);f.dot(x+2,y-4,F[3])
 }
 for(const [x,y] of [[29,38],[32,45],[69,55],[109,70],[110,81],[102,60],[97,105]]){
  line(x-2,y,x+3,y,K[0]);line(x-1,y+1,x+2,y+1,T[3])
 }
 for(const [x,y] of [[81,79],[89,79],[78,89],[85,95],[93,95]])line(x,y,x+2,y,F[3])
}

// 驼队歇脚的脊顶市集。主帐的布褶向四边下坠，商棚围着青瓷蓄水井。
function market(p){
 const {poly,path,line,oval,rect,flag,bush}=p
 const f=p.fine
 function canopy(x,y,w,h,r,v){
  const b=y+h
  for(const a of [x-w+3,x+w-3]){
   const base=b+32
   rect(a-1,b-4,a+1,base,W[3],I);line(a,b,a,base-1,G[4])
   line(a-1,base-4,a+1,base-4,G[2],1)
  }
  for(let sign of [-1,1]){
   const u=t=>x+t*sign
   const edge=[x,y,u(w*.28),y+h*.55,u(w*.63),b-3,u(w),b-7,u(w)-sign,b+3,u(w*.52),b+5,x,b]
   poly(edge,sign<0?r[3]:r[2],I,2)
   poly([x,y+2,u(w*.23),b-5,u(w*.55),b+2,u(w*.34),b+3,u(w*.13),b-4],sign<0?v[4]:v[3],v[1])
   path([u(w*.28),y+h*.55,u(w*.63),b-3,u(w),b-7],G[2],2)
   path([x,y+3,u(w*.29),y+h*.55+2,u(w*.58),b-2,u(w*.86),b-3],r[4])
   path([x,b,u(w*.48),b+5,u(w)-sign,b+3],W[0],3)
   path([x,b-1,u(w*.48),b+4,u(w)-sign,b+2],G[4])
   // 沿受力方向织两道细线，帐檐的三角卷边配缀珠。
   f.path([x*4+sign*5,y*4+8,4*u(w*.28),4*b-h*1.75,4*u(w*.58),4*b-8,4*u(w*.86),4*b-14],r[5])
   f.path([x*4+sign*4,y*4+17,4*u(w*.13),4*b-20,4*u(w*.33),4*b+7],v[0],2)
   for(let j=7;j<w*4-10;j+=10){
    const k=j/(4*w),cx=x*4+j*sign,cy=Math.round(b*4+(k<.48?32*k:18-8*k))
    f.path([cx-4,cy-5,cx,cy-1,cx+4,cy-5],G[4]);f.dot(cx,cy-4,G[5])
   }
   for(let i=5;i<w;i+=7){
    const z=u(i),t=b+Math.min(5,Math.round(i*.4))
    poly([z-2,t,z+2,t,z,t+5],v[2],D);line(z,t+1,z,t+3,G[4])
    f.line(z*4,t*4+5,z*4,t*4+14,v[5])
    rivet(f,z*4,t*4+18,2,G)
   }
  }
  line(x,y-2,x,y+h,G[2],2);oval(x,y,2,3,G[4],D)
 }
 ledge(p,9,81,109,33,S)
 poly([10,87,11,49,32,42,52,48,75,45,102,37,117,46,117,86,89,101,28,105],W[2],I,2)
 flag(64,6,17,R);flag(26,12,18,A);flag(101,9,17,R)
 canopy(26,29,20,21,A,T);canopy(101,25,20,22,A,G)
 for(const x of [15,23,106]){
  const y=x===15?55:x===23?52:50
  const end=x===106?60:63
  line(x,y,x,end,G[2],.75);oval(x,end,2,4,G[4],W[0])
  line(x,end+4,x,end+6,R[3],.75);rivet(f,x*4,4*end+25,2,G)
 }
 // 前帐背布收在主檐下，留出两侧帐顶的斜边。
 rect(36,52,92,87,R[0],I)
 for(const x of [40,48,81,88]){
  rect(x,49,x+3,84,R[2],D)
  f.line(x*4+3,224,x*4+3,334,T[4])
  for(const v of [253,269,285,301,317])jewel(f,x*4+7,v,4,6,G)
 }
 for(const x of [221,294]){
  f.line(x,201,x,255,G[3],2)
  f.oval(x,269,10,16,T[3],I,2);f.oval(x,270,4,13,G[5])
  for(const y of [255,283])f.rect(x-7,y-2,x+7,y+2,G[3],D)
  f.line(x,286,x,298,R[3],2);rivet(f,x,298,2)
 }
 canopy(64,19,38,35,R,G)
 // 织毯摊。
 for(const [x,y,r] of [[9,81,A],[27,88,T],[88,87,R],[102,77,A]]){
  rect(x,y,x+14,y+19,S[2],I,2)
  rect(x+2,y+2,x+12,y+17,r[2],D)
  poly([x+7,y+3,x+11,y+9,x+7,y+15,x+3,y+9],G[3],r[0])
  oval(x+7,y+9,1,2,r[1])
  for(let i=1;i<14;i+=3)line(x+i,y+18,x+i,y+21,G[4])
  const u=x*4,v=y*4
  f.rect(u+5,v+5,u+51,v+71,null,S[4])
  f.rect(u+8,v+8,u+48,v+68,null,G[2])
  f.poly([u+28,v+17,u+41,v+36,u+28,v+56,u+15,v+36],null,r[0])
  jewel(f,u+28,v+36,6,10,r)
  for(const a of [u+14,u+42])for(const z of [v+17,v+56]){
   f.path([a-3,z,a,z-4,a+3,z,a,z+4,a-3,z],G[4]);f.dot(a,z,G[5])
  }
  for(let j=4;j<55;j+=6)f.line(u+j,v+75,u+j,v+84,G[5])
 }
 // 库口石圈、出水嘴与彩砖。
 rect(52,76,76,82,W[2],I);line(54,77,74,77,G[4])
 oval(64,101,24,12,S[2],I,2)
 oval(64,96,24,11,S[4],W[1],2)
 oval(64,95,19,7,A[1],I)
 oval(64,96,16,5,A[3]);line(51,96,59,96,A[5]);line(65,99,75,99,A[4])
 for(let x=47;x<85;x+=6)line(x,105,x,110,S[1])
 rect(59,74,69,91,S[3],D);oval(64,74,7,4,G[2],D)
 poly([57,74,64,65,71,74],A[3],D);oval(64,66,2,2,G[4],D)
 f.oval(256,384,81,31,null,G[0],2)
 f.oval(256,385,89,36,null,S[5],2)
 for(let j=0;j<=16;j++){
  const u=Math.cos(Math.PI*j/16),v=Math.sin(Math.PI*j/16)
  f.line(256+81*u,384+31*v,256+95*u,384+40*v,S[2],2)
  if(j%2)jewel(f,256+90*u,396+40*v,4,5,A)
 }
 f.oval(264,378,17,4,null,A[5],2)
 f.oval(264,381,25,7,null,A[4])
 f.path([239,303,243,309,269,309,274,303],G[5])
 f.rect(239,316,273,350,null,W[0],2)
 f.oval(256,331,13,10,G[3],G[0],2);f.oval(256,331,8,5,A[0])
 f.path([255,332,263,337,266,344,266,376],A[1],13)
 f.path([255,332,263,337,266,344,266,375],A[4],10)
 f.path([253,333,261,338,264,347,264,375],A[5],2)
 f.oval(265,377,8,3,A[5])
 for(const [x,y] of [[253,374],[276,372],[273,378]])f.oval(x,y,2,2,A[5])
 for(const [x,y,r] of [[17,79,T],[29,85,R],[94,84,G],[109,74,T]]){
  rect(x-7,y+2,x+7,y+4,W[2],I,.5);line(x-6,y+3,x+6,y+3,W[4],.5)
  oval(x,y,7,3,W[2],I)
  for(const [u,v] of [[-4,-2],[0,-3],[4,-2],[-1,-6]]){
   oval(x+u,y+v,2,2,r[3],r[0])
   f.oval((x+u)*4-2,(y+v)*4-2,2,1,r[5]);f.dot((x+u)*4,(y+v)*4-4,r[4])
  }
 }
}

// 热谷火坛。卷焰套焰，炉腹用锤纹铜片收住，中间留出熔亮的一线。
function emberFont(p){
 const {poly,path,line,rect,oval,arch}=p
 const f=p.fine
 for(const sign of [-1,1]){
  const x=n=>64+sign*n
  const rocks=[x(14),108,x(25),74,x(36),61,x(45),65,x(49),78,x(57),83,x(55),97,x(46),108,x(28),113]
  poly(rocks,K[1],I,2)
  for(const [d,y] of [[34,77],[39,96],[50,88]]){
   poly([x(d-4),y,x(d),y-8,x(d+6),y-1,x(d+5),y+9,x(d-5),y+10],K[2],I)
   poly([x(d-3),y,x(d),y-7,x(d+5),y-1,x(d),y+1],N[2])
   const cx=4*x(d),v=4*y
   f.path([cx-12*sign,v+1,cx,v-27,cx+14*sign,v-7],N[4],2)
   f.path([cx+2,v+7,cx+9,v+13,cx+5,v+19,cx+10,v+25],K[1],2)
  }
  const lava=[x(24),81,x(36),80,x(38),91,x(47),93,x(44),99,x(51),102]
  path(lava,R[0],7);path(lava,F[2],4);path(lava,F[4])
  f.path(lava.map((n,i)=>4*n+(i%2?-6:0)),F[3],2)
  for(const [d,v] of [[36,82],[39,91],[43,91],[50,101]])f.line(4*x(d),v*4,4*x(d+1),v*4+4,F[5],2)
  for(const [n,y,r] of [[42,62,5],[46,56,4],[43,51,3],[47,46,2]]){
   oval(x(n),y,r,r+1,N[2],I);oval(x(n)-1,y-1,r-1,r-1,N[4])
  }
 }
 for(const [y,w] of [[105,37],[96,33],[87,30],[78,26]]){
  poly([64-w,y,46,y-9,82,y-9,64+w,y,64+w,y+7,85,y+11,44,y+11,64-w,y+7],K[2],I,2)
  path([64-w,y+2,44,y+6,84,y+6,64+w,y+1],T[2],2)
  line(45,y+5,83,y+5,G[3])
  const cy=y*4
  f.line(178,cy+18,335,cy+18,G[4])
  for(let i=48;i<83;i+=6){
   const u=i*4
   f.path([u-8,cy+29,u,cy+37,u+8,cy+29],K[0],3)
   f.path([u-8,cy+27,u,cy+35,u+8,cy+27],N[2])
   if(i%4===0)f.rect(u-1,cy+28,u+1,cy+30,F[2])
  }
 }
 // 铜炉与两侧耳环。
 for(const x of [36,92]){
  oval(x,64,10,9,null,D,5);oval(x,64,10,9,null,G[2],3)
  path([x-8,59,x-6,57,x-1,56],G[4])
  f.oval(x*4,256,43,40,null,G[1],2)
  for(const a of [-1,1]){
   const u=x*4+a*39
   f.rect(u-7,247,u+7,264,G[2],W[0],2)
   f.line(u-6,248,u+5,248,G[5]);rivet(f,u,255,3)
  }
 }
 poly([35,57,40,78,49,86,79,86,88,78,93,57],W[1],I,2)
 for(let i=0;i<7;i++){
  const x=38+7*i
  poly([x,64,x+9,64,55+4*i,84,50+4*i,84],i<3?T[2]:T[1],W[0])
  line(x+2,65,52+4*i,82,T[4])
 }
 oval(64,57,31,9,G[2],I,2)
 oval(64,55,31,8,G[4],D)
 oval(64,54,27,6,F[2],F[0],2)
 poly([54,71,64,65,74,71,72,81,64,85,56,81],G[3],I,2)
 poly([59,75,64,69,69,75,64,81],R[2],D);line(62,74,64,71,G[5])
 jewel(f,256,300,18,24,R)
 f.path([222,284,256,265,290,284,283,322,256,335,228,322,222,284],G[1],2)
 for(const [x,y] of [[228,288],[284,288],[233,318],[279,318]])rivet(f,x,y,3,G)
 for(const s of [-1,1]){
  const x=n=>256+s*n
  const flame=[x(60),319,x(52),306,x(52),288,x(71),266,x(60),296,x(76),284,x(70),311]
  f.poly(flame,G[2],W[0],2)
  f.path([x(60),315,x(57),303,x(60),292],G[5],2)
  f.path([x(82),268,x(77),293,x(96),268,x(75),318],G[3],2)
 }
 // 缺口和反卷浪头保持负形，缩小后也能读到火焰。
 poly([45,57,36,50,31,38,33,26,39,36,45,37,43,28,49,18,60,15,64,6,77,13,82,23,79,28,86,25,90,17,96,28,97,42,89,53,79,58,63,61],F[1],I,2)
 poly([46,55,36,43,35,36,42,42,51,40,48,27,56,21,66,12,73,15,77,24,72,34,81,34,93,26,92,40,82,53,66,59],F[2])
 poly([51,56,43,46,53,47,57,38,53,30,63,24,67,17,70,28,65,37,72,41,86,34,83,44,73,55,62,58],F[4])
 poly([59,56,55,49,60,43,62,32,68,44,71,48,67,55],F[5])
 path([49,26,54,20,60,19],F[5],2)
 f.path([151,174,180,204,210,215,173,183,185,186],F[3],3)
 f.path([202,146,195,102,221,84,209,104,213,116],F[3],2)
 f.path([258,62,274,77,279,99,266,84],F[5],3)
 f.path([295,194,331,163,319,179,353,145],F[3],3)
 f.path([230,210,224,190,244,166,245,147,267,185],F[4],2)
 f.path([169,227,213,235,255,239,307,234,347,225],F[4],2)
 for(const [x,y,w] of [[161,123,3],[225,112,2],[296,107,4],[342,116,2],[186,195,2],[318,201,3],[253,86,2]]){
  f.poly([x-w,y,x,y-w*2,x+w,y,x,y+w*2],F[5])
 }
 for(const [x,y] of [[35,16],[52,9],[94,10],[104,28],[26,43]])poly([x,y-3,x+2,y,x,y+3,x-2,y],F[4],F[0])
}
