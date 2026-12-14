// 九国图的草木。画布为 grid(128)，索引 0 透明，所有树和岸石从左上方受光。
import {palette} from '../地点图记/绘制图记/pen.mjs'

const ramp=s=>s.split(' ').map(k=>palette.push(k)-1)
const [ink,soil,bark,wood,ochre,straw,dew]=ramp('33272a 523733 7b4d34 ac7144 d49b54 e8be71 ffe3a4')
const fir=ramp('243038 23413c 305748 45735a 6b935d 98b75f c6d87c')
const leaf=ramp('292f26 384525 515f28 738434 95a83e bdd355 e2e978')
const chill=ramp('273247 2e4857 376067 568087 779ca4 95b9b8 bce0cd')
const snow=ramp('62789a 88a3bc afcada d6e8ed fffbec')
const water=ramp('34484b 376065 528481 71a19b 93bdb1 b0d7c7 e0ede0')
const round=Math.round

// 每棵树按自己在图层中的实际大小落笔，避免先绘一株再作位图缩放。
function painter(p,x=0,y=0,s=1,w=s) {
  const X=u=>round(x+u*w),Y=v=>round(y+v*s)
  const xy=pts=>pts.map((n,i)=>(i%2?Y:X)(n))
  const width=v=>Math.max(1,round(v*Math.min(s,w)))
  return {
    poly:(pts,c,o=null,t=1)=>p.poly(xy(pts),c,o,width(t)),
    line:(pts,c,t=1)=>p.path(xy(pts),c,width(t)),
    oval:(u,v,a,b,c,o=null,t=1)=>p.oval(X(u),Y(v),round(a*w),round(b*s),c,o,width(t))
  }
}
function tuft(p,x,y,h,c=leaf) {
  p.poly([x-2,y,x-h*.65,y-h*.7,x-1,y-h*.42,x,y-h,x+1,y-h*.33,x+h*.55,y-h*.58,x+2,y],c[2])
  p.line(x-1,y-1,x-3,y-h*.46,c[5])
}
function root(p,x,y,w,ice=false) {
  const hue=ice?snow:leaf
  p.oval(x,y,w,Math.max(2,w*.14),hue[1])
  p.oval(x-w*.1,y-1,w*.88,Math.max(1,w*.12),hue[3])
  p.oval(x-w*.47,y-1,w*.26,1,ice?hue[4]:hue[5])
  p.line(x+w*.15,y+1,x+w*.73,y+1,ice?hue[0]:hue[1])
}

// 松枝自底向上分层相叠。主枝上扬，末端向下转折，积雪在主枝上聚成厚檐。
function spruce(p,x,y,s,w,ice=false,variant=0) {
  const c=ice?chill:fir
  const {poly,line,oval}=painter(p,x,y,s,w)
  root(p,x,y,24*w,ice)
  poly([-6,-43,-5,-11,-8,-5,-16,-1,-8,-1,-5,-2,-6,0,2,0,4,-3,12,-1,7,-7,5,-20,5,-43],bark,ink,2)
  poly([-4,-22,0,-23,0,-6,-4,-4,-2,-9],wood)
  line([-3,-13,-4,-8,-6,-5],ochre,2)
  line([3,-11,4,-6,7,-4],soil,2)
  const tiers=[
    [-14,48,39, 1],[-33,40,34,-1],[-50,32,30,1],[-66,24,28,-1],[-81,16,28,1]
  ]
  for (let i=0;i<tiers.length;i++){
    const [base,r,h,d]=tiers[i]
    const a=d*((variant%2?-.08:.06)*r),b=base+(i>0&&i<4?(variant-1)*1.4:0)
    const move=pts=>pts.map((v,j)=>j%2 ? b+v*h/40 : (v*r/48+a*(1-Math.abs(v)/62)))
    const draw=(pts,k,edge=null,t=1)=>poly(move(pts),k,edge,t)
    const brush=(pts,k,t=1)=>line(move(pts),k,t)
    const outline=[0,-40,-8,-30,-21,-22,-19,-18,-35,-11,-31,-9,-48,-1,-40,0,-42,4,-27,1,-29,6,-18,4,-12,7,-5,3,2,9,12,4,21,6,21,2,35,5,32,0,44,2,42,-2,48,-4,35,-9,36,-11,22,-17,26,-18,11,-29]
    draw(outline,c[1],c[0],2)
    draw([0,-38,11,-28,23,-18,18,-18,32,-10,26,-10,41,-4,34,-4,34,-2,23,-4,26,0,12,-6,14,0,2,-6,-7,-3,-13,-10],c[2])
    draw([-2,-35,-8,-29,-19,-22,-16,-19,-32,-12,-26,-10,-43,-1,-32,-3,-35,0,-22,-5,-24,0,-11,-4,-7,1,1,-4,6,1,12,-1,9,-9,23,-6,14,-16,17,-17,4,-27],c[3])
    draw([-3,-32,-16,-22,-13,-20,-28,-12,-18,-14,-35,-5,-22,-9,-22,-6,-13,-10,-10,-8,-6,-15,1,-11,0,-16,7,-12,3,-22],c[4])
    if(i<4){
      brush([-8,-14,-15,-9,-14,-12,-21,-10],c[5],2)
      brush([-4,-9,-8,-5,-10,-6,-12,-4],c[4],2)
      brush([18,-8,23,-5,22,-4,28,-2],c[3],2)
      brush([-19,0,-15,-1,-17,2],c[2],2)
    }
    if(ice) {
      const mantle=[0,-38,-10,-29,-22,-22,-19,-19,-34,-12,-30,-10,-45,-2,-35,-2,-31,-4,-27,-3,-20,-7,-15,-6,-9,-10,-8,-7,-5,-6,0,-8,6,-5,12,-6,14,-9,19,-6,24,-7,32,-4,36,-5,42,-4,34,-10,34,-12,21,-18,23,-20,9,-30]
      draw(mantle,snow[1],c[0],1.5)
      draw([1,-37,-11,-28,-21,-22,-17,-20,-33,-12,-26,-11,-42,-3,-32,-5,-29,-7,-25,-6,-21,-10,-15,-8,-11,-13,-4,-9,-1,-11,3,-10,9,-12,15,-11,11,-16,22,-13,15,-19,20,-20,6,-30],snow[3])
      draw([-2,-34,-13,-26,-18,-22,-12,-23,-23,-16,-26,-14,-17,-15,-20,-13,-12,-14,-7,-18,-1,-16,1,-20,7,-16,3,-25],snow[4])
      brush([-25,-8,-31,-6,-34,-6],snow[4],2)
      if(i<3)brush([10,-10,15,-10,17,-9],snow[2],2)
    }
    if(i===4){
      poly([-8,-99,-5,-109,-3,-108,1,-118,4,-106,9,-98,4,-99,9,-92,2,-96,-2,-93,-2,-97,-10,-93,-4,-100],ice?snow[2]:c[3],c[0],2)
      poly([-6,-100,0,-113,1,-104,4,-100,0,-101,-2,-98],ice?snow[4]:c[5])
    }
  }
  if(ice){
    oval(10,-3,7,3,snow[2],snow[0])
    oval(8,-4,5,2,snow[4])
    oval(-16,-1,5,2,snow[3],snow[0])
  }
}
function woodland(p,ice) {
  spruce(p,42,85,.65,.54,ice,1)
  spruce(p,85,90,.72,.57,ice,2)
  spruce(p,61,103,.83,.74,ice)
  spruce(p,27,107,.47,.46,ice,2)
  spruce(p,94,115,.56,.57,ice,1)
}
// 橡树各棵都有向阳的散叶和厚实的背光下沿。枝干先穿过暗冠，再由前景树团局部遮住。
function crown(q,x,y,r,k=0,c=leaf) {
  const {oval,line,poly}=q
  const buds=[[-.61,.13,.41,.5],[-.43,-.23,.48,.48],[.04,-.4,.58,.46],[.52,-.18,.42,.5],
    [.7,.14,.36,.38],[.42,.4,.45,.35],[-.03,.32,.48,.46],[-.48,.32,.37,.32]]
  for(const pass of [-1,0,1,2,3]){
    for(const [i,b] of buds.entries()){
      const [dx,dy,rx,ry]=b
      if(pass>0 && dy>.16)continue
      if(pass>1 && dx>.22)continue
      if(pass===3&&dy>.1)continue
      const f=[1,1,.87,.68,.41][pass+1],d=k?-.1:.025
      oval(x+r*(dx+Math.max(0,pass)*-.045),
        y+r*(dy+Math.max(0,pass)*-.068 + (i%2?d:0)),
        rx*r*f+(pass===-1?2:0),ry*r*f+(pass===-1?2:0),c[[0,2,3,4,5][pass+1]])
    }
  }
  if(r>12){
    const p=points=>points.map((v,i)=>(i%2?y:x)+v*r/19)
    line(p([-13,6,-9,7,-8,4,-6,6,-4,6,-3,4]),c[3],2)
    line(p([-11,-9,-9,-11,-6,-11]),c[6],2)
    poly(p([1,-4,4,-5,7,-9,7,-5,4,-3,1,-3]),c[5])
    poly(p([4,7,8,6,10,2,11,6,7,8,4,8]),c[3])
    line(p([-4,-13,-2,-15,2,-15]),c[6],2)
  }
}
function oakTree(p,x,y,s,w=s,variant=0){
  root(p,x,y,34*w)
  const q=painter(p,x,y,s,w),{line,poly}=q
  poly([-45,-72,-18,-86,20,-84,51,-60,40,-40,19,-32,-27,-36,-43,-47],leaf[1],ink,2)
  for(const [u,v,r] of [[-32,-51,22],[-6,-50,22],[23,-47,21],[39,-52,15],[-20,-73,25],[26,-78,24]])crown(q,u,v,r,variant)
  poly([-10,-17,-12,-27,-18,-36,-25,-37,-33,-45,-31,-44,-24,-41,-19,-41,-26,-55,-23,-55,-13,-39,-6,-35,-7,-60,4,-59,6,-38,24,-52,29,-61,30,-57,28,-51,36,-54,33,-50,22,-45,11,-32,7,-23,8,-10,13,-5,24,-1,15,0,4,-3,7,1,0,0,-3,-3,-11,0,-21,0,-14,-5,-26,-4,-19,-7,-14,-8],bark,ink,2)
  poly([-9,-33,-4,-28,-1,-12,-3,-5,-12,-2,-7,-9],wood)
  line([-12,-34,-7,-28,-5,-21],ochre,2)
  line([-12,-6,-6,-9,-5,-14],ochre,2)
  line([2,-10,3,-22,7,-30,15,-40],soil,2)
  line([4,-12,6,-9,9,-6],wood,2)
  if(!variant)crown(q,-42,-60,13)
  for(const [u,v,r] of [[37,-65,17],[-31,-68,22],[11,-69,24],[-5,-90,27],[-11,-63,17]])crown(q,u,v,r,variant)
  tuft(p,round(x+21*w),y-3,8*s)
}
function grove(p){
  oakTree(p,67,68,.57,.58,1)
  oakTree(p,34,84,.54,.51)
  oakTree(p,93,91,.54,.51,1)
  oakTree(p,60,114,.59,.61)
  tuft(p,21,99,9)
  tuft(p,103,102,7)
}
function shore(p) {
  for(const [x,y,w] of [[5,103,21],[18,98,33],[90,97,22],[74,104,47],[8,113,67],[61,111,55],[31,120,63],[18,118,11],[101,117,10]]){
    p.line(x,y,x+w,y,water[2],2)
    p.line(x+1,y-1,x+Math.floor(w*.62),y-1,water[4])
    p.line(x+2,y-2,x+Math.floor(w*.36),y-2,water[6])
  }
  p.poly([19,108,29,101,60,96,92,100,105,106,94,111,44,111],water[1])
  p.line(29,110,77,110,water[3])
  p.line(33,112,59,112,water[5])
}
function willow(p) {
  shore(p)
  const q=painter(p),{poly,line}=q
  poly([23,105,40,99,49,89,74,92,95,103,89,106,45,108],leaf[3],ink,2)
  for(const [a,b,w,h] of [[39,48,28,41],[85,42,26,42],[70,31,27,48]])curtain(q,a,b,w,h,false)
  poly([38,105,49,97,53,88,50,71,38,56,43,50,58,67,64,61,65,37,78,46,69,63,96,43,95,50,71,71,66,83,69,94,77,102,84,106,66,105,60,102,53,105],bark,ink,2)
  line([44,103,54,96,58,87,56,72,49,65],wood,4)
  line([48,100,53,95,55,90],ochre,2)
  line([64,102,61,92,62,84,68,69,83,56],soil,2)
  for(const [a,b,w,h] of [[29,45,23,54],[99,37,22,65],[50,32,26,46],[81,32,23,37],[65,24,20,41]])curtain(q,a,b,w,h,true)
  tuft(p,31,104,13);tuft(p,91,104,9)
}
function curtain(q,x,y,w,h,lit){
  const c=lit?leaf:fir
  for(let i=-2;i<=2;i++){
    const dx=i*w*.36,dir=dx>0?1:-1,L=h*(.76+.12*Math.sin(4*i)+.1*Math.sin(x*i))
    const ring=[]
    for(let t=0;t<=1;t+=.125) ring.push(x+dx*(.7+.35*Math.sin(t*2))+dir*2*t*t,y+t*L)
    const pts=ring.slice(0)
    for(let j=ring.length-4;j>=0;j-=2)pts.push(ring[j]+w*.34*(1-j/21),ring[j+1])
    q.poly(pts,c[i>0?2:3],c[0])
    q.line(ring.slice(0,-4),c[i>0?3:4],3)
  }
  crown(q,x,y,w*.88,1,c)
}
function reeds(p){
  shore(p)
  const reeds=[[21,52,37],[100,43,82],[49,25,54],[77,31,68],[110,65,95]]
  for(const [x,t,b] of reeds){
    p.path([b,103,x+(b-x)*.22,t+30,x,t],leaf[0],4)
    p.path([b-1,103,x-1+(b-x)*.22,t+30,x-1,t],leaf[4],2)
    const end=x+round((x-b)*.12)
    p.line(x,t+10,end,t-12,ink,8)
    p.line(x,t+10,end,t-12,bark,6)
    p.line(x-1,t+8,end-1,t-12,ochre,3)
    p.line(end,t-16,end,t-19,soil)
  }
  for(let i=0;i<16;i++){
    const x=22+i*5,y=102+i%3,dx=round(26*Math.sin(i*4.2)),h=round(30+Math.sin(i*1.5)*18+10*(i%2))
    const pts=[x,y,x+round(dx*.3)-4,y-h*.6,x+dx,y-h,x+round(dx*.45)+4,y-h*.62,x+5,y]
    p.poly(pts,leaf[3-i%2],leaf[0],1)
    p.path(pts.slice(0,6),leaf[5-i%2],2)
  }
  for(const [x,y,s] of [[22,104,8],[37,102,6],[59,109,8],[86,104,10],[88,89,6],[19,94,5]]){
    p.oval(x,y,s,3,fir[2],water[0])
    p.oval(x-2,y-1,s-3,2,leaf[4])
    p.line(x-1,y-2,x+2,y-2,leaf[6])
  }
}

// 高柏生在碎石阳坡，枝梢穿插，纵向笔触留出暗面。
function cypress(p) {
  p.poly([6,105,31,94,83,89,102,95,119,106,110,111,69,114,26,112],leaf[2],ink,2)
  p.poly([9,105,31,96,60,96,45,104,29,108],leaf[4])
  p.line(26,110,47,110,leaf[3],2)
  p.line(84,108,105,107,leaf[4],2)
  for(const [x,y,s,w] of [[37,94,.68,.65],[65,104,.99,.94],[96,100,.73,.63],[20,105,.38,.47],[80,113,.51,.55]]){
    const {poly,line}=painter(p,x,y,s,w)
    poly([-3,-25,3,-25,3,-4,6,0,-5,0,-3,-4],wood,ink,2)
    const body=[-1,-101,-6,-86,-6,-80,-11,-72,-12,-63,-15,-58,-14,-54,-17,-46,-17,-34,-19,-29,-17,-20,-13,-15,-6,-11,1,-10,9,-12,14,-16,16,-22,17,-34,15,-39,16,-49,12,-59,12,-67,9,-71,9,-78,4,-87]
    poly(body,fir[1],fir[0],2)
    poly([-2,-93,-5,-82,-5,-77,-9,-72,-10,-62,-13,-55,-12,-49,-16,-39,-15,-33,-17,-28,-15,-22,-9,-16,-4,-15,1,-20,-1,-27,4,-28,6,-36,2,-34,7,-45,5,-53,9,-56,7,-62,6,-68,2,-76,3,-81],fir[3])
    poly([-2,-90,-5,-78,-6,-68,-8,-70,-8,-59,-11,-62,-10,-51,-13,-48,-14,-40,-12,-33,-15,-29,-13,-24,-10,-24,-9,-33,-6,-38,-6,-45,-4,-47,-4,-56,2,-67,-1,-71,0,-82],fir[4])
    line([-11,-44,-8,-50,-8,-56],fir[5],2)
    line([-11,-33,-13,-39],fir[5],2)
    line([-5,-61,-4,-72],fir[5],2)
    line([2,-17,9,-23,10,-28],fir[2],2)
    line([-7,-20,-4,-27,-4,-31],fir[2],2)
  }
  for(const [x,y,w] of [[9,109,4],[50,110,9],[111,104,8],[100,110,6],[40,115,5]]){
    p.poly([x-w,y,x-w+2,y-w*.6,x+1,y-w*.75,x+w,y-2,x+w,y+1,x-2,y+2],bark,ink)
    p.poly([x-w+1,y-1,x-w+3,y-w*.55,x+1,y-w*.61,x+4,y-2],straw)
  }
  tuft(p,30,111,9);tuft(p,87,111,7)
}

// 枣椰叶的羽片沿中脉方向逐步变短，树干保留交叉排列的老叶柄。
function palm(p){
  p.poly([9,110,19,105,41,100,68,99,101,105,118,113,91,117,31,115],ochre,soil,2)
  p.poly([11,110,27,105,55,104,64,107,40,109,25,113],straw)
  p.line(22,109,31,107,dew,2)
  p.line(82,114,96,114,straw,2)
  function dateTree(x,y,s,w,lean){
    const {poly,line,oval}=painter(p,x,y,s,w)
    const u=lean
    poly([u-9,71,round(u*.4)-6,43,-5,0,5,-1,6+round(u*.36),39,u+9,71],bark,ink,2)
    poly([u-5,69,u*.4-4,42,-4,5,0,16,2+u*.38,44,u+1,69],wood)
    for(let i=20;i<68;i+=8){
      const xx=u*(i/70)**1.5
      line([xx-5,i-1,xx,i+2,xx+5,i-1],soil,2)
      line([xx-5,i+1,xx-2,i+3],ochre,2)
    }
    for(const [dx,dy,h,lit] of [[-31,34,23,0],[35,27,21,0],[23,-17,18,0],[-14,-31,14,1],[49,7,24,1],[-48,5,23,1],[11,31,19,1],[-20,25,15,1]]){
      const c=lit?leaf:fir
      function spine(t){
        return [dx*t,dy*t-4*h*t*(1-t)]
      }
      const arc=[],tips=[]
      for(let j=0;j<9;j++){
        const t=j/8,[xx,yy]=spine(t),len=10+Math.sin(t*Math.PI)*10-t*10
        arc.push(xx,yy)
        tips.unshift(xx,yy+len*.50)
        tips.unshift(xx+Math.sign(dx)*len*.29,yy+len)
      }
      poly([...arc,...tips],lit?c[4]:c[3],c[0],2)
      line(arc,lit?c[5]:c[4],2)
      if(dx<0&&lit)line(arc.slice(4,-4),c[6])
    }
    for(const [u,v] of [[-11,8],[-8,12],[-12,15],[4,11],[8,15]]){
      oval(u,v,3,4,wood,soil,2)
      oval(u-1,v-1,1,2,ochre)
    }
  }
  dateTree(90,62,.68,.66,-15)
  dateTree(44,39,1.02,.81,14)
  tuft(p,31,106,11);tuft(p,44,110,8)
  tuft(p,90,111,16);tuft(p,96,113,9)
}

export default {
  fir:p=>spruce(p,63,118,.965,1.22),
  pines:p=>woodland(p,false),
  snowFir:p=>spruce(p,63,118,.965,1.22,true),
  frostWood:p=>woodland(p,true),
  oak:p=>oakTree(p,64,116,.96,1),
  grove,willow,reeds,cypress,palm
}
