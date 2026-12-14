// 城标与角色共用深葡萄棕外轮廓。每组固定六阶，不在像素间插色。
export const palette=['000000','291820','542c2c']
export const I=1,D=2
function ramp(swatches){
  return swatches.split(' ').map(hex=>palette.push(hex)-1)
}
export const W=ramp('432329 65372e 89523d b17b56 d99760 f8ce9a')
export const S=ramp('663937 97604a bd855e e2af79 f7d9a1 fff0ca')
export const T=ramp('68272d 973d30 c45932 e47c3d fcab53 ffdb82')
export const R=ramp('501e30 7f2031 ab2936 d84242 f97155 ffbb75')
export const G=ramp('713626 a75725 db8524 f6b938 ffdf69 fff3b3')
export const B=ramp('2b2940 384269 465d8b 6488af 97c6de dbf5f5')
export const N=ramp('43334a 615772 867f98 acb3c8 d2e4eb fff8e8')
export const A=ramp('24313d 20515d 24787c 3ca4a0 81d6bd d8f2d5')
export const L=ramp('29312b 40502d 63762e 89a137 bdd451 e4ee8e')
export const P=ramp('382540 503057 73467e 975ba1 cc87c4 fac4da')
export const K=ramp('2e2332 44374a 5b5060 796d75 9a8d89 c8b4a1')
export const F=ramp('731f2b c53520 f66719 ff9b1a ffdb41 ffffb7')

export const SIZE=256
const DESIGN=512
const {round:r,min,max,abs,sqrt,sin,cos,PI}=Math

// 整张画只分配一块索引画布。圆笔的每行跨度预先计算，奇数宽居中，偶数宽向右下偏半格。
export function grid(size){
  const pixels=new Uint8Array(size*size)
  const brushes=new Map()
  function span(x,u,y,c){
    if(y<0||y>=size||u<0||x>=size)return
    if(!Number.isInteger(c)||c<0||c>=palette.length)throw Error('Unknown ink '+c)
    pixels.fill(c,y*size+max(0,x),y*size+min(size,u+1))
  }
  function get(x,y){
    x=r(x);y=r(y)
    return x<0||x>=size||y<0||y>=size?0:pixels[y*size+x]
  }
  function dot(x,y,c){
    x=r(x);y=r(y)
    if(!Number.isInteger(c)||c<0||c>=palette.length)throw Error('Unknown ink '+c)
    if(x>=0&&y>=0&&x<size&&y<size)pixels[y*size+x]=c
  }
  function nib(w){
    if(brushes.has(w))return brushes.get(w)
    const rows=[],offset=(w-1)>>1
    for(let j=0;j<w;j++){
      const dy=j-(w-1)/2
      const left=Math.max(0,Math.ceil((w-1)/2-sqrt(w*w/4-dy*dy)))
      rows.push([j-offset,left-offset,w-1-left-offset])
    }
    brushes.set(w,rows)
    return rows
  }
  function brush(x,y,c,w){
    if(w<=1)return dot(x,y,c)
    for(const [k,l,h] of nib(w))span(x+l,x+h,y+k,c)
  }
  function line(x,y,u,v,c,w=1){
    x=r(x);y=r(y);u=r(u);v=r(v)
    if(!Number.isFinite(x+y+u+v))throw Error('Invalid endpoint')
    w=max(1,r(w))
    if(y===v){
      if(w===1)return span(min(x,u),max(x,u),y,c)
      for(const [k,l,h] of nib(w))span(min(x,u)+l,max(x,u)+h,y+k,c)
      return
    }
    const dx=abs(u-x),dy=-abs(v-y),sx=x<u?1:-1,sy=y<v?1:-1
    let e=dx+dy
    while(true){
      brush(x,y,c,w)
      if(x===u&&y===v)break
      let a=2*e
      if(a>=dy){e+=dy;x+=sx}
      if(a<=dx){e+=dx;y+=sy}
    }
  }
  function path(pts,c,w=1){
    for(let i=2;i<pts.length;i+=2)line(pts[i-2],pts[i-1],pts[i],pts[i+1],c,w)
  }
  function rect(x,y,u,v,c,o=null,w=1){
    x=r(x);y=r(y);u=r(u);v=r(v)
    if(c!=null)for(let j=min(y,v);j<=max(y,v);j++)line(x,j,u,j,c)
    if(o!=null)path([x,y,u,y,u,v,x,v,x,y],o,w)
  }
  function poly(pts,c,o=null,w=1){
    const xy=pts.map(r),ys=xy.filter((_,i)=>i%2)
    if(c!=null){
      for(let y=min(...ys);y<=max(...ys);y++){
        let cuts=[]
        for(let i=0,j=xy.length-2;i<xy.length;j=i,i+=2){
          let a=xy[i+1],b=xy[j+1]
          if((a<=y)!==(b<=y))cuts.push(xy[i]+(xy[j]-xy[i])*(y-a)/(b-a))
        }
        cuts.sort((a,b)=>a-b)
        for(let i=1;i<cuts.length;i+=2)line(cuts[i-1],y,cuts[i],y,c)
      }
    }
    if(o!=null||c!=null)path([...xy,xy[0],xy[1]],o??c,o==null?1:w)
  }
  function oval(x,y,rx,ry,c,o=null,w=1){
    x=r(x);y=r(y);w=max(1,r(w))
    rx=abs(r(rx));ry=abs(r(ry))
    if(!rx||!ry)return line(x-rx,y-ry,x+rx,y+ry,o??c,w)
    for(let j=-ry;j<=ry;j++){
      let a=r(rx*sqrt(1-(j/ry)**2))
      if(c!=null)span(x-a,x+a,y+j,c)
      if(o!=null){brush(x-a,y+j,o,w);brush(x+a,y+j,o,w)}
    }
    if(o!=null)for(let j=-rx;j<=rx;j++){
      let a=r(ry*sqrt(1-(j/rx)**2))
      brush(x+j,y-a,o,w);brush(x+j,y+a,o,w)
    }
  }
  function arch(x,y,b,end,c,o=null,w=1){
    b=abs(r(b))
    const h=min(b,max(0,end-y)),pts=[x-b,end],n=max(12,Math.ceil(PI*b))
    for(let i=0;i<=n;i++)pts.push(x-b*cos(PI*i/n),y+h-h*sin(PI*i/n))
    poly([...pts,x+b,end],c,o,w)
  }
  return {pixels,get,dot,line,path,rect,poly,oval,arch}
}

// 128 个构图单位，每单位 4 个细部坐标。落笔之前换算到目标网格，笔宽至少为一个实色像素。
// 256 试稿和 512 对照稿分别在自己的索引画布上栅格化，互不读取对方的位图。
export function make(size=SIZE){
  if (size!==256 && size!==512) throw Error('图记只支持 256 或 512 网格')
  const native=grid(size),{pixels}=native
  const atPixel=n=>n*size/DESIGN
  const weight=(n=1)=>max(1,r(atPixel(n)))
  const fine=size===DESIGN?native:{
    get:(x,y)=>native.get(atPixel(x),atPixel(y)),
    dot:(x,y,c)=>native.dot(atPixel(x),atPixel(y),c),
    line:(x,y,u,v,c,w)=>native.line(atPixel(x),atPixel(y),atPixel(u),atPixel(v),c,weight(w)),
    path:(pts,c,w)=>native.path(pts.map(atPixel),c,weight(w)),
    poly:(pts,c,o,w)=>native.poly(pts.map(atPixel),c,o,weight(w)),
    rect:(x,y,u,v,c,o,w)=>native.rect(atPixel(x),atPixel(y),atPixel(u),atPixel(v),c,o,weight(w)),
    oval:(x,y,a,b,c,o,w)=>native.oval(atPixel(x),atPixel(y),atPixel(a),atPixel(b),c,o,weight(w)),
    arch:(x,y,b,v,c,o,w)=>native.arch(atPixel(x),atPixel(y),atPixel(b),atPixel(v),c,o,weight(w))
  }
  const rowAt=y=>r(atPixel(y))*size
  const at=n=>r(4*n),width=w=>max(1,at(w))
  const dot=(x,y,c)=>fine.line(at(x),at(y),at(x),at(y),c,3)
  const line=(x,y,u,v,c,w=1)=>fine.line(at(x),at(y),at(u),at(v),c,width(w))
  const path=(pts,c,w=1)=>fine.path(pts.map(at),c,width(w))
  const poly=(pts,c,o=null,w=1)=>fine.poly(pts.map(at),c,o,width(w))
  const oval=(x,y,a,b,c,o=null,w=1)=>fine.oval(at(x),at(y),at(a),at(b),c,o,width(w))
  function arch(x,y,b,v,c,o=null,w=1){
    if(!b)return line(x,y,x,v,o??c,w)
    fine.arch(at(x),at(y),at(b),at(v),c,o,width(w))
  }
  function rect(x,y,u,v,c,o=null,w=1){
    if(c!=null)fine.rect(at(min(x,u))-1,at(min(y,v))-1,at(max(x,u))+2,at(max(y,v))+2,c)
    if(o!=null)fine.rect(at(x),at(y),at(u),at(v),null,o,width(w))
  }
  // 小窗只保留拱框和整块灯色，宽窗才分窗格。
  function window(x,y,b,v,t=S,lit=true){
    const a=max(.5,b-1.25)
    arch(x,y,b,v,t[3],t[0])
    arch(x,y+1.5,a,v-.5,lit?G[2]:W[0],I,.75)
    if(lit&&b>=3)line(x-a+.75,y+2+a,x-a+.75,v-1,G[4],1)
    if(b>=5&&v-y>=9){
      line(x,y+2,x,v,t[0])
      line(x-a,y+.6*(v-y),x+a,y+.6*(v-y),t[0])
    }
    line(x-b-.5,v+.5,x+b+.5,v+.5,t[0],1.5)
    line(x-b,v,x+b,v,t[4],.75)
  }
  function flag(x,y,h,t=R,s=1){
    line(x,y+1,x,y+h,I,2);line(x,y+1,x,y+h,G[3],1)
    const q=z=>x+s*z*h/16,m=z=>y+z*h/16
    poly([q(1),m(2),q(6),m(1),q(10),m(3),q(15),m(2.5),q(11),m(6),q(15),m(9),q(9),m(9.5),q(6),m(8),q(1),m(8.5)],t[2],I)
    poly([q(1.5),m(2.5),q(6),m(1.5),q(8),m(2.75),q(6),m(7.5),q(1.5),m(8)],t[3])
    oval(x,y+1,1.75,1.75,G[3],I,.75)
  }
  function steps(x,y,a,b,h,t=S){
    const n=max(2,r(h/4.5))
    poly([x-a,y,x+a,y,x+b,y+h,x-b,y+h],t[3],D)
    for(let j=0;j<n;j++){
      const u=a+(b-a)*j/n,v=y+h*j/n
      line(x-u,v,x+u,v,t[4],1.5)
      const w=a+(b-a)*(j+1)/n,z=y+h*(j+1)/n
      line(x-w,z-1,x+w,z-1,t[2],1.5)
    }
    for(const s of [-1,1]){
      line(x+s*a,y,x+s*b,y+h,D,3)
      line(x+s*a,y,x+s*b,y+h,t[3],1.5)
      rect(x+s*b-2,y+h-3,x+s*b+2,y+h,t[2],D)
    }
    line(x-b,y+h+1,x+b,y+h+1,D)
  }
  function pillar(x,y,b,v,t=S){
    rect(x-b,y,x+b,v,t[2],t[0])
    if(b>=2)rect(x-b+1,y+1,x,v-1,t[4])
    if(v-y>=6)for(const j of [y,v-2]){
      rect(x-b-1,j,x+b+1,j+2,t[3],t[0],.75)
      line(x-b,j+.75,x,j+.75,t[4],.75)
    }
  }
  // 斜屋面只分受光、过渡和背光三块，檐口连续。
  function roof(x,y,a,b,h,t=T){
    const v=y+h
    poly([x-b,v,x-a,y,x+a,y,x+b,v],t[3],I)
    poly([x+a*.12,y+1,x+a,y+1,x+b-1,v,x+b*.28,v],t[1])
    poly([x,y+1,x+a*.45,y+1,x+b*.36,v,x+b*.13,v],t[2])
    line(x-b+1,v-1,x-a+1,y+1,t[4],1.25)
    if(a>3)line(x-a+1,y+1,x+a-1,y+1,t[4],1)
    rect(x-b,v-1,x+b,v+1,t[1],I,.75)
    line(x-b+1,v-1,x+b*.18,v-1,t[3],.75)
  }
  function spire(x,y,b,h,t=T){
    roof(x,y+3,1,b,h-3,t)
    oval(x,y+2,2,2,G[3],I,.75)
  }
  function dome(x,y,b,h,t=A){
    const H=at(h),X=at(x),Y=at(y),B=at(b)
    const curve=j=>B*sqrt(1-(1-j/H)**2)
    for(let j=0;j<=H;j++){
      const u=curve(j),v=Y+j
      fine.line(X-u,v,X+u,v,t[1])
      fine.line(X-u,v,X+.4*u,v,t[2])
      fine.line(X-.9*u,v,X-.1*u,v,t[3])
      if(j<H*.55)fine.line(X-.7*u,v,X-.36*u,v,t[4])
    }
    for(const k of (b>=13?[-1,-.57,0,.57,1]:[-1,0,1])){
      const arc=[]
      for(let j=0;j<=H;j++)arc.push(X+k*curve(j),Y+j)
      fine.path(arc,abs(k)===1?I:G[k<=0?3:2],4)
    }
    rect(x-b-1,y+h-1,x+b+1,y+h+2,G[2],D,.75)
    line(x-b,y+h,x+b*.35,y+h,G[4],.75)
    oval(x,y,2,2,G[3],D,.75)
  }
  function bush(x,y,a,t=L){
    for(const [i,j,b] of [[-.4,.16,.62],[.42,.18,.62],[0,-.27,.68]]){
      const u=x+i*a,v=y+j*a,w=max(1,a*b)
      oval(u,v,w,w,t[1],t[0],.75)
      oval(u-.15*w,v-.24*w,.72*w,.65*w,t[2])
      if(w>3)oval(u-.3*w,v-.43*w,.4*w,.25*w,t[3])
    }
  }
  function tree(x,y,h,snow=false){
    rect(x-1,y-h*.62,x+1,y,W[1],D)
    for(let j=0;j<3;j++){
      const b=r(h*(.25-.045*j)),a=y-h*(.66+.17*j),z=y-h*(.14+.2*j)
      poly([x,a,x+b,z-1,x+b*.4,z-2,x,z+1,x-b*.4,z-2,x-b,z-1],L[1],I)
      poly([x,a+1,x+b*.67,z-3,x,z-2,x-b*.72,z-3],snow?N[3]:L[2])
      poly([x,a+1,x-.5,z-3,x-b*.72,z-3],snow?N[5]:L[3])
    }
  }
  function water(x,y,b,h,t=A){
    oval(x,y,b,h,t[1],t[0]);oval(x,y-1,b-2,h-2,t[2])
    if(b>12&&h>5)for(const [i,j,w] of [[-.6,-.24,.23],[.49,.28,.22],[-.24,.54,.31]]){
      line(x+i*b,y+j*h,x+(i+w)*b,y+j*h,t[3],1)
    }
  }
  function wheel(x,y,b,t=W,spoke=t[3]){
    // 四道通梁构成八根辐条，压在整圈木箍和轮毂之下。小绞轮缩窄梁宽。
    const rim=max(2,r(b*.16)),beam=max(1.5,r(b*.11))
    for(let i=0;i<4;i++){
      const a=PI*i/4,u=cos(a)*(b-rim*.5),v=sin(a)*(b-rim*.5)
      line(x-u,y-v,x+u,y+v,I,beam+2)
      line(x-u,y-v,x+u,y+v,spoke,beam)
    }
    const radius=b-rim*.45
    oval(x,y,radius,radius,null,I,rim+2)
    oval(x,y,radius,radius,null,t[2],rim)
    const hub=max(3,r(b*.24))
    oval(x,y,hub,hub,G[3],I,1.25)
    oval(x,y,hub*.45,hub*.45,W[1],D,.75)
  }
  function star(x,y,b,t=G,n=4){
    let pts=[]
    for(let j=0;j<2*n;j++){
      let z=j*PI/n-PI/2,m=b*(j%2?.33:j%4?.79:1)
      pts.push(x+m*cos(z),y+m*sin(z))
    }
    poly(pts,t[2],I)
    for(let j=0;j<n;j++){
      const z=j*2*PI/n-PI/2,m=b*(j%2?.79:1)-2
      poly([x,y,x+m*cos(z),y+m*sin(z),x+.21*b*cos(z-PI/n),y+.21*b*sin(z-PI/n)],t[4])
    }
    if(b>=6){
      for(let j=0;j<n;j++){
        const z=j*2*PI/n-PI/2,m=b*(j%2?.79:1)-1.5
        const u=x+m*cos(z),v=y+m*sin(z)
        line(x,y,u,v,t[3],.5)
        line(x+cos(z)*b*.23,y+sin(z)*b*.23,u,v,t[5],.25)
      }
      oval(x,y,1.5,1.5,t[4],t[1],.5)
    }
    dot(x,y,t[5])
  }
  return {fine,pixels,rowAt,dot,line,path,rect,poly,oval,arch,window,flag,steps,spire,dome,pillar,roof,tree,bush,water,wheel,star}
}
