// 街区建筑的俯视母稿，所有坐标均为原生 96 格。沿用图记的六阶色组。
// 坐标上方为后檐，左上受光。屋面顺实际街道旋转，墙基和落影均收在地契内。
import {grid, W,S,T,R,G,B,N,A,L,P,K,F} from '../地点图记/绘制图记/pen.mjs'

export const nations=['central','crown','crags','gorge','tide','isles','mesa','lakes','green']
const styles=[
 [T,W,R,B,G], [B,N,W,B,G], [K,W,T,K,G], [T,S,W,R,A],
 [A,T,B,A,G], [T,A,S,B,A], [S,W,G,A,G], [W,G,L,A,S], [L,W,K,L,G]
]

export function roofArt(cell){
 const g=grid(96),{line,rect,oval,poly,path,dot,pixels,get}=g
 const realm=Math.floor((cell-1)/8),type=(cell-1)%8
 const [tile,oak,brick,copper,gilt]=styles[realm]||styles[0]
 const ice=realm===1 || (cell>=73&&cell<=76)
 const edge=W[0],shade=K[1]
 const {round:r,min,max,abs}=Math
 function foundation(x,y,w,h){
   rect(x+3,y+4,x+w+2,y+h+4,W[2],W[1])
   rect(x+1,y+1,x+w,y+h+2,S[3],edge,2)
   line(x+2,y+2,x+w-2,y+2,S[4])
   for(let i=x+6;i<x+w-3;i+=10)line(i,y+h-2,i,y+h+1,S[2])
 }
 function flue(x,y){
   rect(x-5,y-4,x+6,y+9,W[1],edge)
   rect(x-5,y-3,x+2,y+6,S[3])
   line(x-5,y+2,x+2,y+2,T[2])
   rect(x-6,y-7,x+6,y+1,S[3],edge,2)
   rect(x-3,y-5,x+3,y-2,K[0])
   line(x-5,y-6,x+4,y-6,ice?N[5]:S[5])
 }
 function dormer(x,y,a,mat){
   rect(x-a,y-1,x+a,y+a,S[3],edge,1)
   poly([x-a-2,y+1,x,y-a,x+a+2,y+1,x,y+3],mat[2],edge)
   path([x-a-1,y,x,y-a+1,x+a,y+1],mat[4],1)
   line(x,y-a,x,y+1,mat[0],1)
   rect(x-a+2,y+3,x+a-2,y+a-1,K[0])
   if(a>5)line(x,y+3,x,y+a-1,S[2])
 }
 // 四坡瓦顶及双坡长屋。瓦垄只在顺坡处断续点亮，远看保留两片主色。
 function roof(x,y,w,h,m,hip=true,snow=ice,metal=false){
   const cx=x+r(w/2),b=y+h,mid=y+r(h*.46),a=x+w
   const bevel=hip?min(r(w*.31),r(h*.43)):2
   const ridge=metal?G:m
   rect(x+2,y+3,a+2,b+3,W[1],edge)
   rect(x+1,b-5,a-2,b+2,S[2],edge)
   for(let i=x+5;i<a-2;i+=9)line(i,b-2,i,b+2,W[1],2)
   rect(x,y,a,b,m[1],edge,2)
   for(let j=y+1;j<b;j++){
     const top=j<mid,f=top?(j-y)/(mid-y):(b-j)/(b-mid)
     const lo=x+r(bevel*f),hi=a-r(bevel*f)
     if(hip){
       line(x+1,j,lo,j,m[3])
       line(hi,j,a-1,j,m[1])
     }
     const t=snow?N:m
     let col=top?3:2
     if(snow)col=top?5:3
     if(f<.11)col--
     line(lo+1,j,hi-1,j,t[col])
     const k=abs(j-mid)
     if(k%6===4&&hi-lo>9){
       for(let q=lo+3+((k*17)%7);q<hi-3;q+=13){
         line(q,j,min(hi-2,q+6),j,t[max(1,col-1)])
         if(q+8<hi-1)line(q+5,j-1,q+8,j-1,t[min(5,col+1)])
       }
     }
     if(snow&&j>b-8){
       const rim=3+r(1.4*Math.sin(j*.8))
       for(let q=lo+2;q<hi-1;q++)if(b-j<rim+2*Math.sin(q*.52))dot(q,j,m[2])
     }
   }
   for(const left of [true,false]){
     const p=left?x:a,v=left?x+bevel:a-bevel
     path([p,y,v,mid,p,b],m[0],2)
     path([p+(left?2:-2),y+1,v,mid-1,p,b-2],snow?N[4]:ridge[left?4:3])
   }
   line(x+1,y+1,a-1,y+1,snow?N[5]:m[4])
   line(x+2,b-1,a-2,b-1,m[0])
   line(x+bevel-1,mid,a-bevel+1,mid,edge,h>23?5:3)
   line(x+bevel-1,mid-1,a-bevel+1,mid-1,ridge[metal?4:3],h>23?3:1)
   if(w>30)for(let i=x+bevel+3;i<a-bevel;i+=11)line(i,mid-1,i+2,mid-1,snow?N[5]:ridge[4])
   if(metal)for(const i of [x+bevel,a-bevel]){oval(i,mid,3,3,G[3],edge);dot(i-1,mid-1,G[5])}
 }
 function bell(x,y,b,m,gold=false){
   const points=[]
   for(let i=0;i<8;i++){
     const a=Math.PI*(i-.5)/4
     points.push(x+r(Math.cos(a)*b),y+r(Math.sin(a)*b))
   }
   oval(x+2,y+3,b,b,W[1],edge)
   for(let i=0;i<8;i++){
     const j=(i*2+2)%16
     const q=points.slice(i*2,i*2+2)
     poly([x,y,...q,points[j],points[j+1]],m[[1,1,2,3,4,4,3,2][i]],m[0])
     if(b>=12)line(x,y,q[0],q[1],gold?G[3]:m[2])
   }
   path([...points,points[0],points[1]],edge,2)
   const t=b>=12?4:2
   oval(x,y,t,t,gold?G[4]:m[4],edge);dot(x-1,y-1,S[5])
 }
 function ribbons(x,y,w,h,m){
   rect(x,y,x+w,y+h+2,W[2],edge,2)
   for(let i=1;i<w;i+=6){
     const d=min(5,w-i-1),sw=(i-1)%12?m:S
     rect(x+i,y+1,x+i+d,y+h-2,sw[3])
     rect(x+i,y+2,x+i+d,y+4,sw[4])
     line(x+i,y+h-1,x+i+d,y+h-1,sw[1],2)
   }
 }
 function court(m,side,jos){
   foundation(6,6,82,81)
   rect(24,27,71,75,S[3],S[2])
   for(let i=30;i<71;i+=9)line(i,30,i,70,S[2])
   for(let j=34;j<74;j+=10)line(25,j,70,j,S[2])
   roof(6,19,20,64,side,true)
   roof(69,22,19,61,side,true)
   roof(4,5,86,31,m,true,ice,jos)
   roof(7,71,26,15,m);roof(63,71,25,15,m)
   if(jos){
     rect(43,34,52,84,S[5],S[2])
     bell(47,24,18,gilt,true)
     for(const x of [16,79])bell(x,76,10,m)
   }else{
     oval(46,53,9,9,S[4],W[1],2)
     oval(46,53,6,6,A[3],A[1])
     path([43,52,45,50,49,50],A[5],2)
     for(const x of [32,62])oval(x,41,4,4,L[2],L[0])
   }
 }
 function terrace(m,col){
   foundation(7,8,80,78)
   rect(7,8,87,82,S[2],edge,2)
   rect(10,11,84,79,S[4],S[1])
   rect(14,16,80,75,S[3],W[1])
   rect(16,18,78,73,S[3],S[4])
   for(let i=18;i<72;i+=8)line(i,18,i+4,18,S[5])
   rect(16,25,51,57,S[1],edge,1)
   rect(18,26,48,54,m[2],m[0])
   line(19,27,47,27,m[4],2)
   for(let j=0;j<6;j++)line(57,46+j*5,76,46+j*5,W[2],2)
   if(col)bell(66,26,13,col,true)
   else ribbons(17,60,34,13,T)
 }
 function gate(m){
   foundation(9,27,76,46)
   for(let x of [34,41,48,55,62])line(x,20,x,80,S[3],4)
   for(let y of [31,61])rect(16,y,80,y+3,K[2],edge)
   roof(15,22,64,27,m,true,ice,true)
   for(let x of [21,74]){
     rect(x-14,25,x+14,72,K[3],edge,2)
     rect(x-11,28,x+11,69,S[3])
     if(realm===5||realm===6){
       // 海岛的双坡门楼与高原的平顶石楼。
       if(realm===5)roof(x-14,24,28,34,tile,false)
       else{
         rect(x-14,25,x+14,56,S[4],edge,2)
         rect(x-10,29,x+10,52,S[2],W[1])
         for(const yy of [25,51])for(const xx of [x-13,x-2,x+9])rect(xx,yy,xx+4,yy+5,S[5],W[1])
       }
     }else bell(x,42,17,realm===7?G:m,true)
     rect(x-6,63,x+6,68,W[1],edge)
   }
   line(37,59,59,59,W[1],3)
   for(let i=0;i<4;i++)line(39+5*i,56,39+5*i,63,G[2])
 }
 if(cell>=73&&cell<=76){
   const m=cell%2?B:W
   if(cell<=74){
     roof(59,10,31,78,m,true)
     roof(4,5,86,49,m,true)
     dormer(33,42,7,m);flue(69,13)
   }else{
     roof(4,37,63,50,m)
     roof(4,5,86,49,m)
     line(37,29,37,58,N[5],3)
     flue(22,16);dormer(50,72,7,m)
   }
 }else if(cell>=81&&cell<=88){
   const m=[B,K,P,G,N,T,A,L][cell-81]
   roof(34,4,27,84,m,true,cell===81,true)
   roof(5,22,85,36,m,true,cell===81,true)
   if([81,82,84,88].includes(cell))for(const x of [17,78])bell(x,42,12,m,true)
   bell(47,36,cell%2?15:20,m,true)
   if(cell===84||cell===86||cell===88)bell(47,68,9,G)
 }else if(cell===77||cell===78){
   roof(5,15,84,56,cell===77?B:T,true,false,true)
   roof(18,66,58,17,T,false,false,true)
   for(const x of [14,81])bell(x,31,11,B,true)
   bell(47,39,23,cell===77?G:A,true)
 }else if(cell===79||cell===80){
   for(let i=0;i<3;i++){
     const x=4+30*i
     roof(x,12,27,57,[T,W,B][(i+cell)%3],false)
     if(cell===79)ribbons(x+1,68,25,14,i===1?A:R)
     else dormer(x+14,54,6,T)
   }
 }else if(cell===101){
   foundation(5,8,84,77)
   for(let i=0;i<5;i++)oval(47,45,40-i*5,37-i*5,i%2?S[4]:S[2],W[1])
   rect(38,53,57,85,S[3],S[2])
   oval(47,45,17,17,A[3],S[1],2)
 }else if(cell===102){
   bell(48,46,40,A,true);bell(48,46,24,G,true)
 }else if(cell===103){
   roof(5,9,85,73,K,true,false)
   roof(14,19,68,52,T,false,false,true)
   for(const x of [18,76])flue(x,31)
 }else if(cell===104){
   roof(4,12,86,65,B,true,false,true)
   for(const x of [23,47,71])dormer(x,58,7,B)
 }else if(type===4||type===5) {
   court(type===5?copper:tile,type===5?tile:oak,type===5)
 }else if(type===7){
   gate(copper)
 }else if(type===6){
   roof(5,6,84,54,tile,true)
   ribbons(11,57,72,22,realm===1?B:realm===4||realm===6?A:R)
   for(const x of [16,78])rect(x,77,x+3,86,W[2],edge)
   if(realm===3)for(const x of [24,72])dormer(x,43,8,tile)
   else if(realm===5)bell(46,26,13,A)
   else flue(68,17)
 }else if((realm===6||realm===3||realm===2)&&type===0){
   terrace(brick,realm===6?A:null)
 }else if(realm===7&&type<2){
   foundation(11,13,70,68);bell(40,43,34,type===1?G:W)
   bell(71,65,19,type===1?L:W)
   line(32,34,44,46,S[4],2)
 }else if((realm===5||realm===6)&&type===1){
   roof(5,7,84,41,realm===5?A:S);roof(6,43,36,42,tile)
   ribbons(49,48,35,13,realm===5?T:B)
   oval(71,76,8,7,A[3],W[0],2)
 }else if(type===3){
   roof(4,9,86,70,copper,false)
   for(let i=0;i<3;i++)dormer(22+i*25,59,7,copper)
   for(const x of [12,77])rect(x,14,x+3,78,oak[1],edge)
 }else if(type===2){
   roof(5,8,83,62,brick)
   roof(9,44,39,42,tile)
   flue(65,25);dormer(28,71,6,tile)
 }else{
   const m=type===1?oak:tile
   roof(5,9,84,69,m,type===0)
   flue(type===0?68:26,22)
   if(type===1)for(let x of [28,67])dormer(x,58,8,m)
   else dormer(46,58,9,m)
   if(realm===5)ribbons(12,69,69,13,A)
   if(realm===2)for(const x of [11,82])line(x,10,x,76,K[1],4)
   if(realm===8)for(const x of [11,82])line(x,10,x,76,W[3],2)
 }
 return pixels
}
