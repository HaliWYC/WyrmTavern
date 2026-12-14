// 手绘水面、田畴和沿途物件。索引色，不用半透明描边，水纹之间透出原河面。
import {palette,N,W,G,S,R,B,L} from '../地点图记/绘制图记/pen.mjs'
const colors=s=>s.split(' ').map(x=>palette.push(x)-1)
const [deep,blue,aqua,sea,spray,foam]=colors('325157 3e747a 519395 71b6b3 a0d8cb f0f8dc')
const [ink,rock,ash,clay,sand,cream]=colors('393144 565063 776972 a18c83 d2ba91 f3dca7')
const [fir,moss,hay,wheat]=colors('364435 718144 c1a044 f2d273')
const [dusk,ice,frost,lit]=colors('65819e 99bed1 d6e9f0 fffdf0')
function ripples(p,x,y,r,c=sea){
  p.path([x-r,y,x-8,y,x-4,y-2,x+7,y-2,x+12,y,x+r,y],c,2)
  p.line(x-r+9,y+3,x+5,y+3,spray)
}
function stack(p,x,y,k,wet=false){
 const fill=(pts,c,o=null)=>p.poly(pts.map((a,i)=>(i%2?y:x)+a*k),c,o,2)
 fill([-25,0,-22,-9,-13,-15,-8,-30,4,-34,16,-27,17,-14,26,-5,23,0,14,3,-10,3],rock,ink)
 fill([-23,-2,-20,-9,-12,-14,-7,-29,4,-33,14,-27,1,-26,-4,-14,-9,-8,-11,-3],wet?ash:clay)
 fill([-11,-18,-7,-29,4,-33,12,-28,0,-28,-5,-23],wet?sand:cream)
 fill([10,-7,16,-15,24,-5,16,-6,11,0],ash)
 fill([-8,2,-1,-11,1,-22,3,-8,8,-10,6,1],ink)
 fill([-20,-5,-12,-12,-15,-6],sand)
}
function grass(p,x,y,k=1){
 for(const [dx,dy,c] of [[-11,-12,fir],[10,-16,fir],[5,-10,moss],[-2,-20,moss],[-6,-11,L[4]],[12,-7,L[3]]])
  p.poly([x-3*k,y,x+dx*k,y+dy*k,x+3*k,y],c)
}
function wave(p,x,y,k){
 const fill=(pts,c)=>p.poly(pts.map((a,i)=>(i%2?y:x)+a*k),c)
 fill([-52,2,-32,-1,-11,-12,4,-24,18,-28,30,-22,35,-13,26,-16,20,-10,32,-4,54,1,32,5,-8,4],blue)
 fill([-41,0,-14,-9,1,-19,16,-22,21,-18,12,-12,20,-5,40,1,1,-2],aqua)
 fill([-32,-4,-7,-15,1,-22,18,-27,30,-20,33,-14,23,-16,14,-12,6,-15,-4,-10,-14,-10],spray)
 fill([-23,-9,-10,-14,4,-26,15,-30,24,-28,34,-19,26,-21,29,-17,18,-23,8,-20,4,-22,-3,-16],foam)
 fill([-27,6,-20,4,15,5,28,4,45,7,9,8],spray)
 p.line(x-11*k,y+7*k,x+13*k,y+7*k,foam,2)
 for (const [u,v] of [[-4,-31],[6,-37],[31,-28],[37,-21]])p.oval(x+u*k,y+v*k,1.5*k,1.5*k,foam)
}
function breakers(p){
 ripples(p,38,24,26);wave(p,74,51,.75);wave(p,58,83,1);ripples(p,88,97,32,aqua);ripples(p,40,107,18)
}
function floes(p){
 function shelf(x,y,k){
  const rim=[-43,-3,-28,-13,0,-20,24,-16,44,-6,39,4,4,12,-28,9]
  const edge=off=>rim.map((a,i)=>(i%2?y+off:x)+a*k)
  p.poly(edge(7*k),dusk,deep,2);p.poly(edge(0),ice,dusk,2)
  p.poly(edge(-3*k),lit,dusk)
  p.poly([x-32*k,y-4*k,x+3*k,y-8*k,x+14*k,y-14*k,x+34*k,y-9*k,x+4*k,y+4*k],frost)
  p.path([x+4*k,y+8*k,x-6*k,y-2*k,x+6*k,y-7*k],ice,2)
  ripples(p,x,y+21*k,42*k,aqua)
 }
 shelf(82,27,.73);shelf(48,58,1);shelf(89,90,.72);shelf(28,99,.42)
}
function shoal(p){
 ripples(p,71,29,31);stack(p,77,54,.76,true);wave(p,78,61,.54)
 stack(p,42,72,1.03,true);stack(p,84,79,.52,true)
 for(const [x,y,r] of [[57,76,52],[35,86,23],[88,84,32],[69,98,33],[29,107,20]])ripples(p,x,y,r,y===76?foam:aqua)
}
function stacks(p){
 ripples(p,75,55,41);stack(p,88,72,1.15,true);stack(p,51,87,1.72,true)
 grass(p,49,33,.8);grass(p,57,34,.55)
 ripples(p,61,92,53,blue);wave(p,84,96,.68);ripples(p,47,102,34,aqua);ripples(p,51,111,18)
}
function spring(p){
 p.oval(63,98,56,15,aqua,deep,2);p.oval(65,95,54,12,sea)
 stack(p,48,73,1.84);stack(p,81,81,1.53)
 p.poly([33,28,58,24,69,29,88,25,90,37,68,45,46,42,38,40],moss,fir,2)
 grass(p,37,33);grass(p,85,34,.9)
 p.poly([45,36,71,36,69,48,75,64,76,80,88,96,33,96,42,80,46,56],aqua,blue,2)
 p.poly([46,35,60,35,56,58,58,79,54,91,37,93,44,73],spray)
 p.path([42,37,65,35,71,38],foam,4);p.path([49,38,48,58,44,71],foam,3)
 p.path([63,38,60,57,63,74,62,85],spray,3)
 stack(p,25,93,.72);stack(p,101,95,.84)
 for(const [x,y,r] of [[89,91,6],[72,88,9],[53,86,10],[41,89,6],[64,93,14],[81,94,7]])p.oval(x,y,r,r*.67,foam)
 ripples(p,60,103,35);p.line(43,104,64,104,foam,2)
}
function riffle(p){
 for(const [x,y,k] of [[45,29,.8],[83,58,1],[36,82,.7],[78,98,.61]]){
  p.oval(x,y,35*k,9*k,aqua)
  p.poly([x-38*k,y,x-14*k,y-5*k,x+13*k,y-7*k,x+40*k,y,x+17*k,y+3*k,x-10*k,y+1*k],blue)
  p.path([x-32*k,y,x-9*k,y-6*k,x+12*k,y-5*k,x+22*k,y-2*k,x+34*k,y-2*k],spray,3)
  p.line(x-6*k,y-5*k,x+8*k,y-5*k,foam,2)
  ripples(p,x,y+9*k,32*k)
 }
}
function field(p){
 p.poly([5,70,44,33,108,33,122,77,87,94,31,92],hay,fir,2)
 for(let j=0;j<7;j++){
  const x=42+j*10,u=x-34+j*7,y=70+Math.min(17,j*5)
  p.path([x,35,u,y,u+5,y+1],W[2],5)
  p.line(x+2,35,u+1,y-2,wheat,4)
  p.line(x+1,35,u,y-5,cream)
 }
 for(const [x,y] of [[9,69],[15,60],[24,51],[35,42],[44,33],[55,33],[65,33],[73,33],[83,33],[97,33],[107,33]]){
  p.oval(x+1,y-4,6,6,moss,fir,2);p.oval(x,y-7,4,3,L[4])
 }
 for(const [x,y,k] of [[76,65,.8],[93,71,1],[49,89,1]]){
  p.poly([x-12*k,y,x-4*k,y-16*k,x,y-24*k,x+6*k,y-14*k,x+12*k,y,x,y+4*k],S[2],W[0],2)
  p.poly([x-10*k,y,x,y-21*k,x+4*k,y-11*k,x-2*k,y+1*k],wheat)
  p.path([x-6*k,y-11*k,x,y-9*k,x+6*k,y-10*k],W[1],3)
  p.line(x-3*k,y-17*k,x,y-21*k,cream,2)
 }
 grass(p,27,93,.85);grass(p,88,96,.6)
}
function pasture(p){
 p.oval(63,89,57,13,moss);p.oval(57,83,49,10,L[4])
 for(const y of [59,75]){
  p.path([16,y-8,44,y,75,y-5,111,y-14],W[0],7)
  p.path([16,y-9,44,y-1,75,y-6,111,y-15],S[2],4)
  p.path([16,y-10,44,y-2,75,y-7,111,y-16],S[4],2)
 }
 for(const [x,y] of [[18,84],[47,93],[78,87],[106,79]]){
  p.rect(x-4,y-43,x+4,y,W[2],W[0],2);p.line(x-2,y-42,x-2,y-10,S[3],2)
  p.oval(x,y-43,4,2,cream,W[0]);p.oval(x,y-32,1,1,N[0]);grass(p,x,y+3)
 }
 grass(p,32,85,.7);grass(p,98,95,.8);grass(p,67,95,.5)
}
function heather(p){
 p.oval(61,93,53,10,moss);stack(p,79,84,1.44);stack(p,35,91,.78)
 for(const [x,y,k] of [[21,92,.83],[47,99,.64],[64,94,1.1],[99,97,.88],[107,89,1]]){
  grass(p,x,y,k);grass(p,x-5,y+1,.55)
  p.line(x,y-7,x-6*k,y-23*k,fir,2)
  for(let j=0;j<3;j++)p.oval(x+(j%2?-2:-8)*k,y-(17+4*j)*k,3,3,[R[1],R[3],R[4]][j])
 }
}
function post(p){
 p.oval(64,112,39,7,moss);p.rect(57,11,71,112,W[2],W[0],3)
 p.line(60,14,60,103,S[3],3);p.oval(64,12,8,4,S[4],W[0],2)
 for(const [a,b,d] of [[28,83,1],[58,71,-1]]){
  const x=64+d*(b-44),u=64-d*26
  p.poly([u,a,x,a,x+d*13,a+11,x,a+22,u,a+22],W[2],W[0],3)
  p.path([u+2*d,a+18,u+2*d,a+3,x,a+3,x+9*d,a+11],S[3],3)
  p.line(70,a+16,x,a+16,W[1],2)
  p.oval(64,a+11,3,3,N[3],N[0],2)
 }
 stack(p,48,113,.53);grass(p,79,114,1);grass(p,31,115,.68)
}
function cairn(p){
 p.oval(62,104,54,10,ice);p.oval(57,99,48,9,lit)
 for(const [x,y,w,h] of [[62,94,35,20],[58,75,27,16],[65,58,20,12],[61,45,14,12],[65,32,9,12]]){
  p.poly([x-w,y-6,x-w+6,y-h,x+w-6,y-h-2,x+w,y-4,x+6,y,x-w+6,y-1],rock,ink,2)
  p.poly([x-w+2,y-7,x-w+7,y-h,x+5,y-h-1,x+1,y-4,x-w+8,y-3],N[2])
  p.poly([x-w,y-h+5,x-w+8,y-h-4,x+w-7,y-h-6,x+w,y-h+4,x+2,y-h+1,x-9,y-h+6],lit,dusk,1)
 }
 p.path([40,61,63,64,84,60,92,65,105,58,119,61],R[0],7)
 p.path([40,60,63,63,84,59,92,64,105,57,119,60],R[3],4)
 p.path([16,103,31,96,53,99,72,96],frost,4)
}
function lantern(p){
 p.oval(63,111,37,8,ice);p.oval(60,108,34,6,lit)
 p.rect(58,20,69,107,W[2],ink,3);p.line(61,24,61,103,W[4],2)
 p.poly([44,73,40,34,87,34,83,73,64,83],G[2],ink,4)
 p.poly([47,39,79,39,76,68,63,75,49,68],G[4]);p.oval(60,53,8,14,G[5])
 for(const x of [47,64,80])p.line(x,36,x,70,rock,3)
 p.rect(41,68,86,74,rock,ink,2)
 p.poly([33,35,52,22,64,6,75,21,95,35],dusk,ink,3)
 p.poly([33,30,49,20,62,6,69,7,81,21,95,30,76,27,63,32,50,27],lit,dusk,2)
 p.path([42,85,55,81,78,87,90,92,98,89],R[0],7);p.path([42,84,55,80,78,86,90,91,98,88],R[3],4)
}
function steps(p){
 p.poly([6,102,33,48,47,27,87,27,119,96,91,110,24,110],ice,dusk,2)
 for(let i=0;i<8;i++){
  const x=44-i*3,y=31+i*10,u=128-x
  p.poly([x,y-9,u,y-9,u+3,y+3,x-3,y+3],ash,ink,2)
  p.poly([x,y-8,u,y-8,u+2,y-2,x-2,y-2],frost)
  p.line(x,y-3,u,y-3,lit,2);const j=52+20*(i%2);p.line(j,y-8,j-1,y-1,dusk)
 }
 for(const [x,y] of [[34,47],[94,47],[14,104],[114,104]]){
  p.rect(x-6,y-30,x+6,y,rock,ink,2);p.rect(x-5,y-24,x,y-4,ash)
  p.rect(x-9,y-33,x+9,y-26,dusk,ink,2)
  p.oval(x,y-34,10,5,lit,dusk,1)
 }
}
export default {breakers,floes,shoal,stacks,spring,riffle,field,pasture,heather,post,cairn,lantern,steps}
