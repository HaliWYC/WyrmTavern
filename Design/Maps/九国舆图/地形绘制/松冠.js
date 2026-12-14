// 逐列把冷杉画入林面。每层枝轮遮住下一层的枝根，雪檐沿枝束起伏。
function fir(x,y,r,snow,shade){
  const {round,min,max,abs,pow}=Math
  x=round(x)
  y=round(y)
  r=max(4,round(r))
  const leaf=snow
    ? [0x435869,0x506978,0x607f85,0x729296,0x86a6a6,0xa3bcb6,0xc2d7c5]
    : [0x3f564c,0x476454,0x56755d,0x638967,0x77a074,0x9cb77c,0xb0c48d]
  const frost=[0x708ba0,0x8daab9,0xb1c7d0,0xd1dfe2,0xe4ebe4,0xf4f4e7]
  const top=y-round(1.46*r), bottom=y+round(1.14*r)
  const n=round(rand(3,3.85)+(r-6)*.09), step=(bottom-top)/(n+.16)
  const sway=rand(-.16,.16), spread=rand(.6,.97), drape=rand(.15,.31)
  const laden=rand(.26,.55)+shade*.074

  for(let i=0;i<n;i++){
    const tip=i===n-1, t=i/(n-1)
    const cx=x+round(r*(sway*t+rand(-.045,.045)))
    const base=bottom-step*(.25+i+(i ? rand(-.13,.13) : 0))
    const w=max(2,r*pow(1-t*.69,spread)*(i ? rand(.9,1.06) : 1))
    const h=tip ? base-top : step*rand(1.34,1.58)
    const left=min(cx-x+r,round(w*rand(.87,1)))
    const right=min(x+r-cx,round(w*rand(.87,1)))
    const drop=rand(-.12,.12)
    const phase=rand(-.42,.42), bundles=max(1,round(w/rand(5.5,8.3)))
    const wet=laden+rand(-.16,.09)+(tip ? .12 : 0)
    const bias=shade*.83+(i===0 ? -.15 : tip ? .37 : 0)+rand(-.31,.31)

    // 外枝向两侧探出，内枝向下垂。长枝分出侧芽，在上下轮廓各留一个错口。
    let lastA,lastB
    for(let j=-left;j<=right;j++){
      const X=cx+j
      const u=j/(j<0 ? left : right), v=abs(u)
      const spoke=u*bundles+phase
      const end=1-abs(spoke-round(spoke))*2
      const nick=(v>.51&&v<.69&&w>=7) ? .13*(1-(v-.51)*5.5) : 0
      const fork=(v>.64&&v<.83) ? .12 : 0
      const shoulder=base-h*(1-pow(v,tip ? .8 : 1.24))
      const a=max(top,round(shoulder+(drop*u-.16*v+nick)*step))
      const b=min(bottom,max(a,round(base+step*(drop*u+drape*(end*end-.26)-.29*v+.13-fork))))

      // 枝束从树心扇出。左肩取亮色，雪檐下缘露出冷蓝的背光和青色针叶。
      const light=bias*.85+(u<0 ? .88 : -.21)
      for(let Y=a+1;Y<b;Y++){
        const z=(base-Y)/step
        const fan=spoke+z*u*1.32
        const side=fan-round(fan)
        const ridge=1-abs(side)*2
        const glow=light+ridge*.84-side*.82
        const height=z+drop*u-.44+.26*v+drape*(ridge-.36)
        if(snow&&height+wet>.53){
          const k=round(glow+height*3.15+(height+wet<.68 ? 0 : 1.17))
          dot(X,Y,frost[min(5,max(0,k))])
        }else{
          const k=round(1.85+glow+height*3.9)
          dot(X,Y,leaf[min(6,max(1,k))])
        }
      }

      // 陡斜的轮廓补齐为连续的单像素墨线。
      if(j>-left){
        if(a>lastA+1)line(X-1,lastA+1,X-1,a-1,leaf[0])
        else if(a<lastA-1)line(X,a+1,X,lastA-1,leaf[0])
        if(b>lastB+1)line(X,lastB+1,X,b-1,leaf[0])
        else if(b<lastB-1)line(X-1,b+1,X-1,lastB-1,leaf[0])
      }
      dot(X,a,leaf[0])
      dot(X,b,leaf[0])
      lastA=a
      lastB=b
    }
  }
}
