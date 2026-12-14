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
function grid(size){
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
  // 窗拱、窗棂和窗内烛光都留有单格的明暗转折。
  function window(x,y,b,v,t=S,lit=true){
    const X=at(x),Y=at(y),B=at(b),V=at(v)
    fine.arch(X,Y,B,V,t[4],D,3)
    fine.arch(X,Y+3,B-3,V-2,t[2])
    fine.arch(X,Y+5,B-5,V-3,I)
    if(B>=8&&V-Y>14){
      const a=max(1,B-8)
      fine.arch(X,Y+8,a,V-3,lit?G[2]:W[0])
      fine.line(X-a,Y+8+a,X-a,V-4,lit?G[5]:t[1],2)
      fine.line(X-a+1,Y+8+a,X-a+1,V-5,lit?G[4]:t[1])
      fine.line(X+a,Y+8+a,X+a,V-4,lit?G[1]:I)
      if(a>2){
        fine.line(X-1,Y+9,X+1,Y+9,lit?G[4]:W[1])
        if(lit){
          fine.line(X-a+2,Y+10+a,X+1,Y+10,G[3],2)
          fine.line(X+1,V-5,X+a-1,V-4,G[4])
        }
      }
      if(a>=7)fine.line(X,Y+6,X,V-1,D,3)
      if(V-Y>=42)fine.line(X-a,Y+15+a,X+a,Y+15+a,D,3)
      if(B>=12){
        fine.line(X-B+2,Y+B,X-B+4,Y+B,t[5])
        fine.line(X+B-4,Y+B,X+B-2,Y+B,t[1])
        fine.poly([X-3,Y,X+3,Y,X+2,Y+5,X-2,Y+5],t[4],t[1])
      }
    }
    fine.rect(X-B,V-2,X+B,V+1,t[3])
    fine.line(X-B,V-2,X+2,V-2,t[5],2)
    fine.line(X-B-3,V+3,X+B+3,V+3,t[0],3)
  }
  function flag(x,y,h,t=R,s=1){
    line(x,y+1,x,y+h,I,1.75);line(x,y+1,x,y+h,G[3],.75)
    line(x-.25,y+2,x-.25,y+h-1,G[5],.25)
    const q=z=>x+s*z*h/16
    const m=z=>y+z*h/16
    poly([q(1.25),m(2),q(5.5),m(1.25),q(9),m(3),q(14.5),m(2.5),q(11),m(6),q(14.5),m(8.75),q(9),m(9.5),q(6),m(8),q(1.25),m(8.5)],t[2],I,.75)
    poly([q(2),m(3),q(5.5),m(2),q(7),m(3),q(6),m(7),q(2),m(7.5)],t[3])
    path([q(2),m(3),q(5),m(2.5),q(7.5),m(3.5)],t[4],.5)
    path([q(8),m(3.25),q(7.5),m(7.25),q(9),m(8.5),q(12),m(8.25)],t[1],.75)
    line(q(9),m(4),q(12),m(3.5),t[4],.5)
    path([q(2),m(7.5),q(5),m(7),q(9),m(8.75),q(13),m(8.25)],G[3],.25)
    oval(x,y+1,1.75,1.75,G[2],I,.75)
    oval(x-.5,y+.5,.75,.75,G[4]);fine.dot(at(x)-3,at(y)+1,G[5])
  }
  function steps(x,y,a,b,h,t=S){
    const H=at(h),X=at(x),Y=at(y)
    for(let j=0;j<=H;j++){
      let u=at(a+(b-a)*j/H),k=j%14
      fine.line(X-u,Y+j,X+u,Y+j,t[k===0?5:k<4?4:k<7?3:k<12?2:1])
      if(k<7&&j>2&&j<H-3){
        const seam=(Math.floor(j/14)%3-1)*19
        for(let z=seam-50;z<u-4;z+=50)if(z>4-u)fine.dot(X+z-(k>>1),Y+j,t[2])
      }
    }
    for(const s of [-1,1]){
      line(x+s*a,y,x+s*b,y+h,D,3)
      line(x+s*a,y,x+s*b,y+h,t[3],1.5)
      line(x+s*a-.5,y,x+s*b-.5,y+h,t[5],.5)
      rect(x+s*b-2,y+h-3,x+s*b+2,y+h,t[2],D)
      line(x+s*b-1,y+h-2,x+s*b+1,y+h-2,t[5])
    }
    line(x-b,y+h+1,x+b,y+h+1,D)
  }
  function pillar(x,y,b,v,t=S){
    rect(x-b,y,x+b,v,t[2],D)
    if(b>=2){
      rect(x-b+1,y+1,x,y===v?y:v-1,t[4])
      line(x+b-.75,y+2,x+b-.75,v-1,t[1],.5)
      line(x+.25,y+2,x+.25,v-1,t[3],.5)
      for(let i=at(x-b)+5;i<at(x+b)-3;i+=5){
        fine.line(i,at(y)+17,i,at(v)-12,t[i<at(x)?3:1])
        fine.line(i-1,at(y)+18,i-1,at(v)-12,t[i<at(x)?5:3])
      }
    }
    for(let j of [y,v-2]){
      rect(x-b-1,j,x+b+1,j+2,t[2],t[0],.75)
      line(x-b,j+.75,x+b,j+.75,t[4],.75)
      fine.line(at(x-b),at(j)+2,at(x),at(j)+2,t[5])
      fine.line(at(x-b)+2,at(j)+6,at(x+b)-2,at(j)+6,t[1])
    }
    line(x-b+.5,y+3,x+b-.5,y+3,t[1],.75)
  }
  function roof(x,y,a,b,h,t=T){
    const X=at(x),Y=at(y),H=at(h),B=at(b)
    // 每排瓦随坡度错缝，阴坡另铺暗瓦。檐口不将轮廓切碎。
    for(let j=0;j<=H;j++){
      const u=at(a+(b-a)*j/H),row=Math.floor(j/12),k=j%12
      const offset=(row%2)*8,split=X+r(u*.28)
      const color=k>=10?2:3
      fine.line(X-u,Y+j,X+u,Y+j,t[color])
      fine.line(split,Y+j,X+u,Y+j,t[color-2])
      fine.line(X+r(u*.14),Y+j,split,Y+j,t[color-1])
      for(let i=X-B-10+offset;i<X+u-4;i+=17){
        const p=i+Math.trunc((i-X)*k/(H+50)),shade=p>split-3?2:0
        if(p<=X-u+3)continue
        if(k<=8)fine.dot(p,Y+j,t[2-shade])
        if(k===2||k===3)fine.line(p+2,Y+j,min(p+8,X+u-3),Y+j,t[4-shade])
        if(k===9)fine.line(p-1,Y+j,p+3,Y+j,t[2-shade])
        if(k===8&&p<X-u/3)fine.line(p+2,Y+j,min(p+8,X+u-3),Y+j,t[4])
      }
    }
    path([x-b,y+h,x-a,y,x+a,y,x+b,y+h],I)
    line(x-b+1,y+h,x-a+1,y+1,t[4],.75)
    if(h>4)line(x+a-1,y+1,x+b-1,y+h,t[0],.75)
    rect(x-b,y+h-1,x+b,y+h+1,t[0],I,.75)
    line(x-b+1,y+h-1,x+b-1,y+h-1,t[2],.75)
    line(x-b+2,y+h-1,x+b*.2,y+h-1,t[4],.75)
    if(a>3)line(x-a,y+1,x+a-1,y+1,t[4],.5)
    for(let i=X-B+6;i<X+B-4;i+=10){
      fine.line(i,Y+H,i+5,Y+H,t[i<X+6?2:1],2)
      fine.dot(i,Y+H,t[3])
    }
  }
  function spire(x,y,b,h,t=T){
    roof(x,y+3,1,b,h-3,t)
    path([x-b,y+h-2,x-b+2,y+h-4,x-b*.3,y+h*.45,x,y+2],t[4],.75)
    if(b>7)line(x-1,y+4,x-b*.32,y+h-2,t[2],.75)
    oval(x,y+2,2,2,G[2],I,.75);oval(x-.5,y+1.5,1,1,G[3]);dot(x-.75,y+1.25,G[5])
  }
  function dome(x,y,b,h,t=A){
    const X=at(x),Y=at(y),B=at(b),H=at(h)
    const curve=j=>B*sqrt(1-(1-j/H)**2)
    for(let j=0;j<=H;j++){
      const u=curve(j),v=Y+j
      const f=n=>X+r(n*u)
      fine.line(f(-1),v,f(1),v,t[1])
      fine.line(f(-1),v,f(.42),v,t[2])
      fine.line(f(-.92),v,f(.12),v,t[3])
      if(j<H*.53)fine.line(f(-.7),v,f(-.29),v,t[4])
      if(j===r(H*.39)||j===r(H*.68)||j===r(H*.88)){
        fine.line(f(-.91),v,f(.12),v,t[2])
        fine.line(f(.12),v,f(.92),v,t[1])
        fine.line(f(-.81),v+1,f(-.21),v+1,t[4])
      }
    }
    for(const k of [-1,-.78,-.46,0,.46,.78,1]){
      const arc=[]
      for(let j=0;j<=H;j++)arc.push(X+k*curve(j),Y+j)
      if(abs(k)===1){fine.path(arc,I,4);continue}
      const light=k<=0
      fine.path(arc,t[light?2:0],5)
      fine.path(arc,G[light?3:2],3)
      fine.path(arc.map((v,i)=>i%2?v:v-1),G[light?5:4])
      fine.oval(X+k*B,Y+H-6,2,2,G[3],G[1])
    }
    rect(x-b-1,y+h-1,x+b+1,y+h+2,G[2],D,.75)
    line(x-b,y+h,x+b-1,y+h,G[4],.75)
    for(let j=X-B+4;j<X+B-3;j+=9)fine.rect(j,Y+H+2,j+3,Y+H+5,G[1])
    oval(x,y,2,2,G[3],D,.75);dot(x-.5,y-.75,G[5])
  }
  function bush(x,y,radius,t=L){
    let a=radius
    for(const [dx,dy,f] of [[-.49,.07,.55],[.45,.12,.56],[0,.25,.64],[.01,-.31,.62]]){
      let u=x+dx*a,v=y+dy*a,b=max(1,r(f*a))
      oval(u,v,b,b,t[1],t[0])
      oval(u-1,v-1,max(1,b-1),max(1,b-2),t[2])
      if(b>=3){
        line(u-b+1,v-1,u-1,v-b+1,t[3],2)
        line(u-2,v-b+1,u,v-b+1,t[4])
        dot(u+1,v,t[3])
        const X=at(u),Y=at(v)
        for(const [i,j] of [[-6,-3],[3,-7],[1,3]]){
          fine.path([X+i-2,Y+j+2,X+i-2,Y+j,X+i,Y+j-2,X+i+3,Y+j-2],t[j>0?3:4],2)
          fine.line(X+i,Y+j+1,X+i+2,Y+j,t[1])
        }
      }
    }
  }
  function tree(x,y,h,snow=false){
    rect(x-1,y-h*.62,x+1,y,W[1],D)
    for(let j=0;j<3;j++){
      let b=r(h*(.25-.045*j)),a=y-h*(.66+.17*j),z=y-h*(.14+.20*j)
      poly([x,a,x+b,z-1,x+b*.4,z-2,x,z+1,x-b*.4,z-2,x-b,z-1],L[1],I)
      poly([x,a+1,x-1,z-3,x-b+2,z-3],snow?N[3]:L[2])
      path([x-b+2,z-3,x,a+1,x+b-2,z-4],snow?N[4]:L[3])
      if(snow)line(x-b+2,z-4,x,a+1,N[5],1.25)
      if(b>=4){
        for(let s of [-1,1]){
          const v=x+s*b*.55,w=z-(z-a)*.49
          poly([x+s*.25,w-1,v,w+(z-w)*.54,x+s*b*.38,w+(z-w)*.49,v,z-2,x+s*1.5,z-3],snow?N[s>0?3:4]:L[s>0?2:3])
          path([x+s*.5,w,v,w+(z-w)*.54,v-s*1.5,w+(z-w)*.54],snow?N[s>0?4:5]:L[3],.5)
          path([x+s*1.5,z-3,x+s*b*.51,z-2,x+s*b*.44,z-3],L[0],.5)
        }
      }
    }
  }
  function water(x,y,b,h,t=A){
    oval(x,y,b,h,t[1],t[0]);oval(x,y-1,b-2,h-2,t[2])
    for(let i=0;i<r(b*h*.055);i++){
      const u=((i*37)%97/97*2-1),v=((i*23)%47/47*2-1)
      if(u*u+v*v>.84)continue
      const k=x+u*(b-4),z=y+v*(h-2)
      line(k-2,z,k+2,z,t[i%5===1?4:3],.75)
      if(i%3!==1)line(k+2.5,z-.5,k+3.5,z-.5,t[3],.25)
      if(i%5===1)line(k-1.75,z-.25,k+.5,z-.25,t[5],.25)
      if(i%4===0)line(k-1,z+1,k+3,z+1,t[1])
    }
  }
  function wheel(x,y,b,t=W){
    for(let i=0;i<5;i++){
      let k=PI*i/5,u=cos(k)*(b-1),v=sin(k)*(b-1)
      line(x-u,y-v,x+u,y+v,t[0],3);line(x-u,y-v,x+u,y+v,t[3])
    }
    oval(x,y,b,b,null,I,3);oval(x,y,b-2,b-2,null,t[2],3)
    oval(x,y,b-3,b-3,null,t[4]);oval(x,y,b-4,b-4,null,D)
    oval(x,y,r(b*.26),r(b*.26),G[2],I);dot(x-1,y-1,G[5])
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
