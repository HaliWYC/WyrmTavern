// 三层画布只占用当前视口。山系在河网之下，地块在城图之下，石阶与路灯在街巷上方。
function createTerrainRenderer({bands,groveSources},sheet){
 const viewports=base.querySelectorAll('#terrain-viewport,#regional-viewport');
 const region=get('.terrain-region').getContext('2d');
 const ground=get('.terrain-ground').getContext('2d');
 const canopy=get('.terrain-canopy').getContext('2d');
 const contexts=[region,ground,canopy];
 for(const band of bands){
  // 铺设数据按由北到南的遮挡关系给出，入画时直接定位第一行。手动添加的未排序笔迹仍按原顺序绘制。
  band.sorted=true;
  for(let i=6;i<band.icons.length;i+=4){
   if(band.icons[i]<band.icons[i-4]){band.sorted=false;break;}
  }
  band.groups=[];
  for(const path of band.paths){
   const p=path.points;
   let l=p[0],r=l,t=p[1],b=t;
   for(let i=2;i<p.length;i+=2){
    l=Math.min(l,p[i]);r=Math.max(r,p[i]);
    t=Math.min(t,p[i+1]);b=Math.max(b,p[i+1]);
   }
   path.box={l,r,t,b};
   let group=band.groups.at(-1);
   if(!group||group.list.length===64){
    group={list:[],l,r,t,b,w:0,px:0};band.groups.push(group);
   }
   group.list.push(path);
   group.l=Math.min(l,group.l);group.r=Math.max(r,group.r);
   group.t=Math.min(t,group.t);group.b=Math.max(b,group.b);
   group.w=Math.max(path.width,group.w);group.px=Math.max(path.minPx,group.px);
   path.color='#'+path.rgb.toString(16).padStart(6,'0');
  }
 }
 // 只绘制进入视口的整片林地，复用同一幅像素原稿的两个层次。
 const cached=new Map()
 function grove(id,level){
   if(!cached.has(id)){
     const plot=groveSources[id]
     const levels=woodcut(plot).map((colors,i)=>{
       const canvas=document.createElement('canvas')
       canvas.width=plot.width/(i?1:4);canvas.height=plot.height/(i?1:4)
       const data=new ImageData(new Uint8ClampedArray(colors.buffer),canvas.width,canvas.height)
       canvas.getContext('2d').putImageData(data,0,0)
       return canvas
     })
     cached.set(id,levels)
   }
   return cached.get(id)[level]
 }
 let previous='';
 return (v,z)=>{
  const ratio=Math.min(window.devicePixelRatio||1,3,Math.sqrt(16e6/(width*height)));
  const w=Math.max(1,Math.round(width*ratio)),h=Math.max(1,Math.round(height*ratio));
  const key=[v.x,v.y,v.w,v.h,width,height,w,h].join('/');
  if(key===previous)return;
  previous=key;
  // 将画布的物理像素一一投回相机窗口，避免随 SVG 缩放把图层本身放大。
  for(const viewport of viewports){
   viewport.setAttribute('width',w);viewport.setAttribute('height',h);
   viewport.setAttribute('transform','translate('+v.x+' '+v.y+') scale('+v.w/w+' '+v.h/h+')');
  }
  for(const c of contexts){
   if(c.canvas.width!==w||c.canvas.height!==h){
    c.canvas.width=w;c.canvas.height=h;
   }else c.clearRect(0,0,w,h);
   c.lineCap=c.lineJoin='round';
   c.imageSmoothingEnabled=false;
  }
  const px=width/v.w,sx=w/v.w,sy=h/v.h,right=v.x+v.w,bottom=v.y+v.h;
  for(const band of bands){
   const {start,end,fade,stop,opacity,icons}=band;
   const alpha=opacity*(end?zoomFade(z,start,end):1)*(stop?1-zoomFade(z,fade,stop):1);
   if(alpha<=0)continue;
   const c=band.underWater?region:band.above?canopy:ground;
   if(band.plots){
    c.globalAlpha=alpha
    for(const id of band.plots){
     const plot=groveSources[id]
     if(plot.x+plot.w<v.x||plot.y+plot.h<v.y||plot.x>right||plot.y>bottom)continue
     c.drawImage(grove(id,band.level),(plot.x-v.x)*sx,(plot.y-v.y)*sy,plot.w*sx,plot.h*sy)
    }
    continue
   }
   for(const group of band.groups){
    const pad=Math.max(group.w,group.px/px);
    if(group.r+pad<v.x||group.b+pad<v.y||group.l-pad>right||group.t-pad>bottom)continue;
    for(const path of group.list){
     const {l,r,t,b}=path.box;
     const stroke=path.closed?0:clamp(path.width*px,path.minPx,path.maxPx||Infinity)/px;
     const margin=stroke/2;
     if(r+margin<v.x||b+margin<v.y||l-margin>right||t-margin>bottom)continue;
     const p=path.points;
     c.globalAlpha=alpha*path.alpha;
     c.beginPath();
     c.moveTo((p[0]-v.x)*sx,(p[1]-v.y)*sy);
     for(let j=2;j<p.length;j+=2)c.lineTo((p[j]-v.x)*sx,(p[j+1]-v.y)*sy);
     if(path.closed){
      c.fillStyle=path.color;c.fill();
     }else{
      c.strokeStyle=path.color;c.lineWidth=stroke*sx;c.stroke();
     }
    }
   }
   let flipped=false,first=0,last=icons.length/4;
   if(band.sorted){
    while(first<last){
     const mid=(first+last)>>1;
     if(icons[4*mid+2]<v.y-56/px)first=mid+1;
     else last=mid;
    }
   }
   for(let i=4*first;i<icons.length;i+=4){
    const x=icons[i+1],y=icons[i+2],size=icons[i+3];
    if(band.sorted&&y>bottom+56/px)break;
    const span=Math.min(112,Math.abs(size)*px);
    if(span<=2)continue;
    const margin=span/(2*px);
    if(x+margin<v.x||x-margin>right||y+margin<v.y||y-margin>bottom)continue;
    const cell=icons[i],n=Math.round(span*w/width);
    const left=Math.round((x-v.x)*sx-n/2),top=Math.round((y-v.y)*sy-n/2);
    if(flipped!==(size<0)){c.scale(-1,1);flipped=!flipped;}
    c.globalAlpha=span<6?alpha*zoomFade(span,2,6):alpha;
    c.drawImage(sheet,cell%8*128,Math.floor(cell/8)*128,128,128,flipped?-left-n:left,top,n,n);
   }
   if(flipped)c.scale(-1,1);
  }
 };
}
