// Ground motifs are drawn in floor coordinates. The exposed edge and the posts
// use elevation in screen pixels so that their sides stay vertical.
import {make} from './ink.mjs';
const {round,abs,min,max}=Math;
const ink='291b25',coal='472833',bark='653733',oak='995436',amber='cb7941',edge='f0b86b';
export const project=(u,v,z=0)=>[590+(u-v)*50,144+(u+v)*25-z];
const rng=s=>n=>((s=(Math.imul(1664525,s)+1013904223)>>>0)>>>8)%n;
function plane(g){
 const path=(p,z=0)=>p.flatMap(([u,v])=>project(u,v,z));
 const patch=(a,b,c,d,col,outline=null,z=0)=>g.poly(path([[a,b],[c,b],[c,d],[a,d]],z),col,outline);
 const stroke=(a,b,c,d,col,w=1,z=0)=>g.line(...project(a,b,z),...project(c,d,z),col,w);
 return {path,patch,stroke};
}
// Each stone occupies exactly 400 texels, including its own half of each joint.
// Crop the odd half-Tile strip along the edges of the 32.5 × 27.5 Tile room.
export function flagstone(index){
 const g=make(40,20),random=rng(91+index*91);
 const tones=['b49576','bb9a78','a8886e','b79779','c1a383','b8987e','ad8b73','b19378'];
 const base=tones[index%8];
 function shade(n){
  return [0,2,4].map((k,i)=>max(0,min(255,parseInt(base.slice(k,k+2),16)+round(n*[1,.86,.66][i]))).toString(16).padStart(2,'0')).join('');
 }
 const cache=new Map();
 for(let y=0;y<20;y++)for(let x=0;x<40;x++){
  const u=x+.5-20+2*(y+.5),v=20-(x+.5)+2*(y+.5);
  if(min(u,v)<0||max(u,v)>=40)continue;
  if((index===8||index===10)&&u>=20 || (index===9||index===10)&&v>=20)continue;
  let n=0;
  if(min(u,v)<1)n=-40;
  else if(min(u,v)<3)n=13+random(8);
  else if(max(u,v)>39)n=-26;
  else if(max(u,v)>37)n=-7;
  else if(min(u,v)<5&&max(u,v)>34)n=-11;
  else {
   n=(u+v>49?-4:2)+(v-u>11?2:0);
   if((u+2*v+index*13)%53<6)n+=3;
   if(random(64)<2)n-=8;
   if(index===3&&abs(2*u-v-8)<1.8&&v<14)n=-18;
  }
  if(!cache.has(n))cache.set(n,shade(n));
  g.dot(x,y,cache.get(n));
 }
 return g;
}
export function foundation(){
 const g=make(1280,800),{patch,path}=plane(g);
 patch(0,0,13,11,'60433d');
 for(const d of [1,-1]){
  const end=d===1?13:11;
  const pt=(t,z=0)=>d===1?project(t,11,z):project(13,t,z);
  const face=(a,b,h,l,c,o)=>g.poly([...pt(a,h),...pt(b,h),...pt(b,l),...pt(a,l)],c,o);
  face(0,end,0,-37,coal,ink);
  for(let k=0;k<end*2;k++){
   const i=k*.5,j=i+.5;
   face(i,j,-5,-32,['754947','80524a','6d4748','83594f'][(k*7+end)%4],ink);
   face(i+.03,j-.03,-7,-10,'aa7253');
   face(i+.02,j-.02,-23,-31,'57353b');
   if(k%2)face(i+.13,j-.11,-16,-18,'603e3e');
  }
  for(const [h,l,c] of [[0,-6,oak],[-3,-4,amber],[-31,-37,bark],[-31,-32,oak]]){
   face(0,end,h,l,c);
  }
  g.line(...pt(0,-37),...pt(end,-37),ink,2);
 }
 return g;
}
export function trim(){
 const g=make(1280,800);
 const {patch}=plane(g);
 // Cutaway at the near edge, with a two-cell opening in the front rail.
 for(const d of [1,-1]){
  const pt=(t,z=0,j=0)=>d===1?project(t,11-j,z):project(13-j,t,z);
  function trimSection(a,b){
   const board=(h,l,c)=>g.poly([...pt(a,h),...pt(b,h),...pt(b,l),...pt(a,l)],c);
   board(10,-4,ink);board(8,-1,bark);board(5,2,oak);
   g.poly([...pt(a,9),...pt(a,9,.13),...pt(b,9,.13),...pt(b,9)],amber,ink);
   g.line(...pt(a,9),...pt(b,9),edge);
  }
  const posts=d===1?[0,1,3,5.5,8,10.5,13]:[0,2.75,5.5,8.25,11];
  if(d===1){
   trimSection(0,1);trimSection(3,13);
   patch(1,10.91,3,11,amber,ink,1);
  }else trimSection(0,11);
  for(const t of posts){
   const [x,y]=pt(t),tall=d===1&&(t===1||t===3),z=tall?34:17;
   g.poly([x-9,y-z,x-9,y+13,x,y+18,x+9,y+13,x+9,y-z],bark,ink,2);
   g.poly([x+1,y-z,x+8,y-z,x+8,y+12,x+1,y+16],oak);
   for(const h of [9,3-z])g.path([x-9,y+h,x,y+h+5,x+9,y+h],h>0?'4d3440':coal,3);
   g.poly([x-11,y-z,x,y-z-6,x+11,y-z,x,y-z+6],amber,ink,2);
   g.path([x-9,y-z,x,y-z+5,x+9,y-z],edge,1);
   if(tall){
    const Y=y-z;
    g.rect(x-5,Y-14,x+5,Y,'58302c',ink,2);g.rect(x-3,Y-12,x+3,Y-2,'ffc34e');
    g.rect(x-2,Y-9,x+1,Y-3,'fff4be');g.line(x,Y-12,x,Y-2,oak);
    g.poly([x-7,Y-13,x,Y-21,x+7,Y-13],coal,ink);
    g.dot(x,Y-20,'ffdb8d');
   }
  }
 }
 return g;
}
export function carpets(){
 const g=make(1280,800),{stroke,patch,path}=plane(g);
 function carpet(u,v,w,h,dark,face,border){
  const a=u-w/2,b=v-h/2,c=u+w/2,d=v+h/2;
  patch(a+.02,b+.04,c+.02,d+.05,'4f3333');patch(a,b,c,d,dark,ink);
  for(let t=a+.05;t<c;t+=.09)for(const side of [b,d])
   stroke(t,side,t,side+(side===b?-.055:.055),border);
  patch(a+.035,b+.035,c-.035,d-.035,face,border);
  patch(a+.09,b+.09,c-.09,d-.09,dark);
  patch(a+.16,b+.16,c-.16,d-.16,face,border);
  for(let i=a+.27;i<c-.23;i+=.24)for(const j of [b+.115,d-.115])
   g.poly(path([[i-.065,j],[i,j-.045],[i+.065,j],[i,j+.045]]),border);
  for(const i of [a+.105,c-.105])for(const j of [b+.105,d-.105]){
   patch(i-.065,j-.065,i+.065,j+.065,border);patch(i-.02,j-.02,i+.02,j+.02,dark);
  }
 }
 carpet(2,10.55,1.86,.84,'512437','8f3740','e2a65d');
 carpet(6.5,.5,.94,.84,'253b3d','356353','d9b071');
 carpet(8.5,.5,.94,.84,'302a45','3c4668','e0b576');
 carpet(12,1.5,2,1,'481f30','702e3a','ce8846');
 const milk='ffe09a';
 for(const [u,v,sign] of [[6.5,.5,'bowl'],[8.5,.5,'crate'],[12,1.5,'stairs'],[2,10.55,'exit']]){
   const [x,y]=project(u,v);
   if(sign==='bowl'){
    g.oval(x,y,10,5,milk);g.oval(x,y-2,8,2,'375547');g.line(x+3,y,x+12,y-7,milk,2);
   } else if(sign==='crate'){
    g.path([x-9,y-5,x+8,y-5,x+8,y+5,x-9,y+5,x-9,y-5,x+8,y+5],milk,2);
   } else if(sign==='stairs'){
    const a=x-12,b=y+7;
    for(let k=0;k<4;k++){
     const left=a+6*k,base=b-k*4;
     g.path([left,base,left+6,base,left+6,base-4],milk,2);
    }
    g.line(a+24,b-16,a+30,b-16,milk,2);
   } else {
    stroke(u,v-.23,u,v+.23,milk,3);
    for(const q of [-1,1])stroke(u,v+.23,u+.18*q,v+.02,milk,2);
   }
 }
 // Woven centrepiece, copper knots and a gold two-winged dragon around a tankard.
 const a=6.9,b=5.66;
 carpet(a,b,4.6,4.1,'372331','813541','d69a53');
 patch(a-2.01,b-1.76,a+2.01,b+1.76,'53283a','cf8a50');
 patch(a-1.94,b-1.69,a+1.94,b+1.69,'184044','352333');
 patch(a-1.84,b-1.59,a+1.84,b+1.59,'285457','bd8048');
 for(let i=-7;i<=7;i++)for(let j=-6;j<=6;j++){
  const u=a+i*.24,v=b+j*.24;
  g.poly(path([[u-.08,v],[u,v-.08],[u+.08,v],[u,v+.08]]),((i+j)&1)?'305957':'254e50');
 }
 const [x,y]=project(a,b);
 for(const q of [1,-1]){
  const points=p=>p.map((n,i)=>i%2?y+n:x+q*n);
  g.path(points([9,-35,51,-14,81,0,51,15,0,39]),'b38751',2);
  g.poly(points([8,-6,25,-21,64,-9,47,-6,35,5,36,-7,24,10,23,-4,10,7]),'cf9452','573239',2);
  g.path(points([11,-4,26,-17,54,-9]),'f1c875',2);
  g.path(points([9,9,22,17,37,13,43,7]),'cd9054',2);
  for(let i=0;i<3;i++)g.oval(x+(89+14*i)*q,y,4,2,'c39652');
 }
 g.rect(x-9,y-9,x+9,y+10,'d0954d',coal,2);
 g.rect(x-11,y-11,x+11,y-7,'fbd481',coal);
 g.rect(x-10,y+7,x+10,y+10,'f1c273',coal);
 g.path([x+10,y-4,x+16,y-4,x+16,y+3,x+10,y+3],'d69752',2);
 g.line(x-5,y-6,x-5,y+5,'fbdb93',2);
 return g;
}
