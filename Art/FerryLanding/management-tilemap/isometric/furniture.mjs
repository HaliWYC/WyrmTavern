// U and V here are measured in half-diamond widths (50 px per battle cell).
// Each prop's ground centre is (200,245), independent of its silhouette.
import {make} from './ink.mjs'

const ink='291820', seam='49252a', umber='62342e', red='814331',
  oak='a85d3a', maple='c47a45', glow='e5a05b',
  brass='b16a2c', gold='f3b844', flash='ffe49c', cream='fff1c8',
  iron='433241', steel='80666a', tin='c5a491', teal='26615d', jade='49a092'
const project=(u,v,z=0)=>[200+u-v,245+(u+v)/2-z]

export function furnishing(name){
  const img=make(400,400)
  const {rect,dot,line,oval,path,poly}=img
  const edge=(a,b,c,w=1)=>line(...project(...a),...project(...b),c,w)
  function surface(l,b,r,f,z,c,o=ink){
    poly([...project(l,b,z),...project(r,b,z),...project(r,f,z),...project(l,f,z)],c,o)
  }
  function box(l,b,r,f,z,h,top,side,end,outline=ink){
    const a=project(l,f,z), q=project(r,f,z), e=project(r,b,z)
    const A=project(l,f,z+h), Q=project(r,f,z+h), E=project(r,b,z+h)
    poly([...a,...q,...Q,...A],side,outline)
    poly([...q,...e,...E,...Q],end,outline)
    surface(l,b,r,f,z+h,top,outline)
  }
  function peg(x,y,metal=gold){
    rect(x-1,y-1,x+1,y+1,umber);rect(x-1,y-1,x,y,metal);dot(x-1,y-1,flash)
  }
  // Local sprites stay upright in projection. The underside of each rests on the top plane.
  function shade(x,y,rx,ry){oval(x+2,y+1,rx,ry,'683631')}
  function mug(x,y,ale=true){
    shade(x,y,8,3)
    oval(x+5,y-6,4,4,flash,ink);oval(x+5,y-6,2,2,red,seam)
    oval(x,y-3,5,3,red,ink)
    rect(x-5,y-12,x+5,y-3,oak,ink)
    rect(x-3,y-10,x-2,y-4,glow);rect(x+2,y-10,x+4,y-4,red)
    for(const k of [-9,-4])path([x-4,y+k,x-2,y+k+1,x+2,y+k+1,x+4,y+k],tin)
    oval(x,y-12,6,3,tin,ink);oval(x,y-12,4,2,'6a3125')
    if(ale){
      oval(x+1,y-13,4,2,cream);oval(x-2,y-14,3,2,cream)
      rect(x-4,y-13,x-3,y-9,cream);dot(x+1,y-16,cream)
    }
  }
  function bottle(x,y,body,lit,shine){
    shade(x,y,6,3)
    poly([x-5,y-3,x-5,y-13,x-2,y-17,x-2,y-23,x+2,y-23,x+2,y-17,x+5,y-13,x+5,y-3,x+2,y-1,x-2,y-1],body,ink)
    rect(x-4,y-12,x-1,y-4,lit)
    path([x-4,y-12,x-2,y-15,x-1,y-15],shine)
    rect(x-3,y-23,x+3,y-20,lit,ink);rect(x-1,y-24,x+1,y-23,maple)
    rect(x-4,y-10,x+3,y-6,'cb955a');rect(x-3,y-10,x,y-6,flash);dot(x,y-8,red)
    line(x-3,y-12,x-3,y-11,cream)
  }
  function taper(x,y){
    shade(x,y,9,3)
    oval(x,y-3,8,4,brass,ink);oval(x-1,y-4,6,2,gold,umber)
    rect(x-3,y-18,x+3,y-4,glow,umber)
    rect(x-2,y-17,x,y-6,cream)
    oval(x,y-18,3,1,flash);line(x+2,y-17,x+2,y-12,flash)
    line(x,y-22,x,y-18,umber)
    poly([x,y-33,x+1,y-29,x+4,y-24,x+3,y-21,x,y-20,x-3,y-21,x-4,y-25],gold,'da5925')
    oval(x,y-24,2,3,'fff895');rect(x,y-24,x+1,y-22,'fffcea')
    dot(x-3,y-33,gold);dot(x+1,y-36,flash)
  }
  function book(u,v){
    surface(u-10,v-6,u+16,v+10,40,red,null)
    box(u-12,v-8,u+12,v+8,40,3,'913630','e5bd7d','bb8755')
    surface(u-12,v-8,u+12,v+8,44,'902839')
    for(const k of [-11,1]){
      surface(u+k,v-7,u+k+10,v+7,45,cream,glow)
      for(const a of [-4,-1,2,5])
        edge([u+k+2,v+a,45],[u+k+(a===5?5:8),v+a,45],a===-4?'b3492d':'956044')
    }
    edge([u,v-8,45],[u,v+7,45],red)
    const [x,y]=project(u,v+7,45)
    path([x,y,x-3,y+2,x-3,y+7],'aa2633',2)
    const [a,b]=project(u+15,v-5,40)
    rect(a-4,b-5,a+3,b-1,'343447',ink);rect(a-3,b-4,a-2,b-2,jade)
    poly([a,b-6,a+4,b-18,a+11,b-23,a+9,b-14],flash,umber)
    line(a,b-4,a+8,b-19,cream)
  }
  function counter(){
    box(-124,-23,124,24,0,5,maple,red,seam)
    edge([-123,24,4],[123,24,4],glow)
    box(-122,-21,122,21,5,30,oak,red,umber)
    for(let u=-120;u<120;u+=10){
      edge([u,21,3],[u,21,31],seam)
      edge([u+1,21,6],[u+1,21,30],oak)
      edge([u+6,21,11],[u+6,21,22],umber)
    }
    for(let v=-17;v<=17;v+=8){
      edge([122,v,5],[122,v,32],seam)
      edge([122,v+1,5],[122,v+1,32],red)
    }
    edge([123,19,7],[123,-17,27],seam,6)
    edge([123,19,7],[123,-17,27],red,4)
    edge([123,19,9],[123,-17,29],oak)
    for(const [v,h] of [[17,8],[-15,26]])peg(...project(123,v,h),brass)
    // Raised panels flanked with mortised supports.
    for(let u=-96;u<=96;u+=48){
      box(u-19,21,u+19,22,7,20,red,umber,red,seam)
      box(u-17,22,u+17,23,9,16,glow,oak,umber,red)
      edge([u-15,23,11],[u+15,23,11],maple)
      edge([u-16,23,23],[u+13,23,23],red)
      for(const s of [-12,-7,6,13])edge([u+s,23,13],[u+s,23,20],s<0?'b7693d':'91472e')
      const [x,y]=project(u,23,17)
      poly([x-7,y-3,x,y-6,x+7,y+3,x,y+6],red,seam)
      line(x-4,y-3,x,y-5,glow);peg(x,y)
    }
    for(let u=-120;u<=120;u+=48){
      box(u-3,20,u+3,24,5,28,oak,maple,red)
      edge([u-2,24,6],[u-2,24,29],glow)
      for(const z of [6,25])box(u-4,20,u+4,25,z,3,glow,brass,red,seam)
      peg(...project(u,25,27))
    }
    box(-124,-24,124,24,29,5,red,umber,seam)
    edge([-123,24,30],[123,24,30],oak)
    box(-125,-25,125,25,34,6,maple,red,umber)
    for(let k=-24;k<24;k+=8){
      const n=(k+24)/8, cut=[-49,24,86,-21,47,-65][n]
      surface(-124,k,124,k+7,40,[oak,maple,'cd8047',maple,'b76637','cc7b40'][n],null)
      edge([-124,k,40],[124,k,40],red)
      edge([-122,k+1,40],[120,k+1,40],glow)
      for(const u of [-55,112]){
        edge([u-9,k+3,40],[u+7,k+3,40],glow)
        edge([u-4,k+1,40],[u+2,k+1,40],flash)
      }
      edge([cut,k,40],[cut,k+7,40],red)
      for(let j=0;j<6;j++){
        const a=-122+40*j+(j*17+n*7)%16
        edge([a,k+4,40],[a+12+j*2,k+4,40],j%2===0?'e18a4b':'a85733')
      }
    }
    edge([-125,25,40],[125,25,40],glow,2)
    edge([-124,25,35],[124,25,35],brass)
    edge([125,-24,39],[125,24,39],maple)
    for(let u=-120;u<125;u+=24)peg(...project(u,25,37),brass)
    bottle(...project(-104,-12,40), '304c3f',teal,jade)
    bottle(...project(-90,-14,40),'591f32','903642','ef7362')
    mug(...project(-97,6,40));mug(...project(-79,7,40),false)
    taper(...project(-55,-12,40))
    book(-25,2)
    for(let k=0;k<4;k++){
      const [x,y]=project(10+k*4,k%2?8:2,40)
      oval(x,y,3,2,gold,brass);line(x-1,y-1,x+1,y-1,flash)
    }
    // Narrow woven runner droops over the front lip.
    surface(40,-24,66,25,41,teal,seam)
    for(let u=40;u<=66;u++){
      const z=18+Math.floor(Math.abs(53-u)*.6)
      edge([u,25,z-1],[u,25,40],u===40||u===66?seam:'20454b')
      edge([u,25,z+1],[u,25,39],teal)
      dot(...project(u,25,z+1),gold)
    }
    for(const u of [42,64]){
      edge([u,-23,41],[u,25,41],gold)
      edge([u,25,40],[u,25,28],gold)
    }
    for(const u of [45,50,55,60])edge([u,25,39],[u,25,36],jade)
    const [x,y]=project(53,25,31)
    poly([x-6,y-3,x,y-6,x+6,y+3,x,y+6],brass,flash)
    oval(x,y,2,3,teal)
    mug(...project(51,-8,41));mug(...project(55,7,41))
    bottle(...project(91,-8,40),'23403e',teal,'77bd91')
    taper(...project(112,-13,40));mug(...project(104,8,40))
  }
  function stairs(){
    // Seven risers, with newels on the actual landing and lowest step.
    const landing=-31, run=8, rise=11, height=7*rise
    function rail(u){
      const first=landing+6*run+4, last=landing-4
      // Keep balusters on the tread centres. The rail follows the stair pitch,
      // then levels over the landing for the last four pixels.
      for(let i=1;i<=5;i+=2){
        const v=landing+i*run+4,z=height-i*rise
        box(u-2,v-2,u+2,v+2,z,25,maple,oak,umber)
        edge([u-1,v+2,z+5],[u-1,v+2,z+21],glow)
        box(u-3,v-3,u+3,v+3,z+10,4,maple,red,seam)
      }
      function runner(h,w){
        const [x,y]=project(u,landing+4,height+h),[X,Y]=project(u,first,rise+h)
        poly([x-w,y,x,y-w/2,x+w,y,X+w,Y,X,Y+w/2,X-w,Y],oak,ink)
        poly([x+w,y,x+w,y+5,X+w,Y+5,X,Y+7,X,Y+w/2],red,ink)
        line(x-w+1,y,X-w+1,Y,maple,2)
        line(x-w+1,y+2,X-w+1,Y+2,glow)
        box(u-w/2,last,u+w/2,landing+4,height+h-5,5,maple,red,umber)
      }
      runner(2,3);runner(28,4)
      for(const [v,z] of [[last,height],[first,rise]]){
        const foot=z===rise?0:z-2
        box(u-4,v-4,u+4,v+4,foot,z+30-foot,oak,oak,umber)
        edge([u-3,v+4,foot+1],[u-3,v+4,z+26],maple,2)
        edge([u+2,v+4,foot+1],[u+2,v+4,z+24],red)
        for(const h of [foot+1,z+23]){
          box(u-5,v-5,u+5,v+5,h,4,iron,iron,seam)
          edge([u-4,v+5,h+3],[u+4,v+5,h+3],steel)
          dot(...project(u,v+5,h+2),gold)
        }
        box(u-5,v-5,u+5,v+5,z+29,3,maple,oak,red)
        box(u-4,v-4,u+4,v+4,z+32,2,gold,brass,red)
        const [x,y]=project(u,v,z+36)
        oval(x,y,4,5,brass,ink);oval(x-1,y-1,2,3,gold);dot(x-2,y-2,cream)
      }
    }
    box(-49,-55,49,-31,0,77,oak,red,seam)
    edge([-49,-42,77],[49,-42,77],umber);edge([-49,-41,77],[49,-41,77],maple)
    for(const v of [-54,-48,-39,-34]){
      edge([-41,v,77],[-14,v,77],maple)
      edge([4,v,77],[29,v,77],v%2?red:maple)
    }
    for(let i=0;i<7;i++){
      const v=landing+i*run, z=height-i*rise
      // Broad, dark risers and a single bright, worn nose. The backs stay in shade.
      box(-49,v,49,v+run,0,z-2,oak,umber,seam)
      edge([-48,v+run,z-9],[47,v+run,z-9],red,3)
      edge([-47,v+run,z-4],[48,v+run,z-4],seam,2)
      box(-49,v,49,v+run,z-2,2,i%3===1?oak:'b56c40',red,umber,seam)
      edge([-46,v+1,z],[45,v+1,z],red)
      edge([-47,v+7,z],[47,v+7,z],maple)
      const wear=i*13%15-7
      edge([-28+wear,v+4,z],[23+wear,v+4,z],maple,2)
      edge([-21+wear,v+7,z],[16+wear,v+7,z],glow,2)
      edge([-11+wear,v+7,z],[5+wear,v+7,z],'f9ca83')
      edge([13-wear,v+run,z-7],[25-wear,v+run,z-7],red)
      for(const u of [-37,37]){
        dot(...project(u,v+4,z),umber)
        dot(...project(u,v+4,z+1),maple)
      }
    }
    rail(-45)
    // Braced side panel with brass bolts.
    poly([...project(49,24,0),...project(49,24,8),...project(49,-38,77),...project(49,-53,77),...project(49,-53,0)],umber,ink)
    for(let v=-48;v<20;v+=13){
      const h=Math.min(73,Math.floor((24-v)*1.15))
      edge([49,v,1],[49,v,h],seam);edge([49,v+1,1],[49,v+1,h],red)
    }
    for(const [v,h] of [[-48,76],[-24,52]]){
      box(47,v-3,50,v+3,2,h-2,maple,red,red)
      edge([50,v+2,6],[50,v+2,h-2],oak)
      dot(...project(50,v,h-7),gold)
    }
    edge([50,-39,74],[50,23,5],seam,7)
    edge([50,-39,74],[50,23,5],red,4)
    edge([50,-39,76],[50,23,7],oak)
    box(43,-55,50,24,0,5,maple,red,red)
    rail(45)
  }
  function table(setting=feast){
    function stool(x,y){
      for(const i of [-9,9]){
        line(x+i,y-17,x+i*1.3,y-2,ink,6);line(x+i,y-17,x+i*1.3,y-2,red,4)
      }
      line(x-9,y-6,x+10,y-6,umber,3)
      rect(x-2,y-13,x+2,y+2,oak,ink)
      oval(x,y-13,15,7,red,ink);oval(x,y-17,15,7,maple,ink)
      line(x-9,y-21,x+9,y-12,red);line(x-11,y-20,x+7,y-11,glow)
      line(x-12,y-15,x-5,y-12,oak);line(x-4,y-22,x+5,y-22,glow)
    }
    stool(137,241)
    for(const [x,y] of [[200,234],[173,245],[227,245],[199,259]]){
      rect(x-5,y-33,x+5,y,red,ink)
      rect(x-3,y-26,x,y-3,maple)
      rect(x-5,y-7,x+5,y-5,brass,seam)
    }
    oval(200,220,45,22,umber,ink);oval(200,217,46,22,oak,ink)
    oval(200,213,47,23,maple,ink)
    oval(200,212,45,22,'b7623d',glow)
    for(let k=-7;k<=7;k++){
      const r=43,d=6*k,t=Math.sqrt(r*r-d*d)
      const [a,b]=[(d-t)*.707,(d+t)*.707]
      line(200+a,212+b*.5,200+b,212+a*.5,red)
      line(200+a+2,213+b*.5,200+b,213+a*.5,maple)
    }
    setting()
    stool(262,250)
  }
  function feast(){
    // A narrow red woven cloth around the near side.
    poly([186,191,210,189,221,191,179,232,172,230,163,224],'943739','5c2c33')
    poly([179,232,179,246,164,240,162,224],'712333',seam)
    path([191,191,165,226,166,238,176,242,176,231,216,191],gold)
    for(let x=164;x<179;x+=3)line(x,240+(x-164)/2,x,243+(x-164)/2,glow)
    bottle(204,205,'285259',teal,jade);taper(226,210)
    mug(167,215)
    for(const k of [0,4,7]){
      const [x,y]=[180+k,221-k/3]
      oval(x,y,4,2,glow,umber)
      line(x-2,y-1,x,y-2,flash)
    }
    shade(201,219,16,6);oval(200,218,16,7,tin,ink);oval(200,216,16,7,cream,umber)
    oval(200,216,12,5,tin,brass)
    for(const [x,y] of [[198,215],[187,217],[204,220]]){
      oval(x,y,3,2,'638447',teal);line(x-2,y,x,y-1,'a3b34d')
    }
    oval(196,213,9,5,'ae4e2f',red);oval(194,212,6,3,'e08442')
    path([199,214,202,211,208,209],cream,3);dot(207,208,cream)
    oval(210,215,4,3,'b7302e',red);dot(208,214,glow);dot(209,212,jade)
    mug(229,222,false)
  }
  function cards(){
    // Green felt and a two-thread gold border, with the rim left clear for drinks.
    const pine='193a37',felt='27634f',border='d4ad57'
    oval(200,212,41,20,felt,pine)
    oval(200,212,38,18,null,border)
    oval(200,212,35,16,null,'448266')
    for(const x of [165,235])poly([x-3,212,x,210,x+3,212,x,214],flash,brass)
    function card(x,y,s,c){
      poly([x-9,y+2*s,x+1,y-5*s,x+9,y-2*s,x-1,y+5*s],cream,ink)
      poly([x-3,y,x,y-2,x+3,y,x,y+2],c)
      dot(x-6,y+2*s,c);dot(x+6,y-2*s,c)
    }
    mug(182,204)
    card(188,213,1,iron)
    card(198,216,1,'ad2837')
    card(216,206,-1,'ad2837')
    for(const [x,y] of [[201,203],[208,201],[204,206]]){
      oval(x,y,3,2,gold,umber);line(x-2,y-1,x+1,y-1,flash)
    }
    mug(223,222,false)
  }
  function supper(){
    // Glazed jug and scored loaf on a bare board.
    shade(212,209,14,5)
    oval(222,197,7,8,oak,ink);oval(222,197,4,5,red,seam)
    oval(212,198,11,12,red,ink)
    oval(210,197,9,10,'cb6638');oval(207,196,5,8,glow)
    rect(207,182,217,189,'ae4933',seam)
    rect(208,183,210,189,glow)
    oval(212,182,7,3,glow,ink);oval(212,182,5,2,seam)
    poly([202,196,209,198,217,198,222,196,222,200,217,202,209,202,202,200],teal,'193a37')
    line(204,197,210,199,jade);line(205,192,207,190,cream,2)
    shade(189,219,18,6)
    oval(188,218,18,8,umber,seam);oval(188,216,18,8,glow,red)
    oval(188,216,15,6,maple,red)
    oval(188,213,14,7,'a95529',umber)
    oval(187,211,12,5,'f3a547')
    for(let x=179;x<=191;x+=6){
      path([x,208,x+2,210,x+4,214],oak,2)
      path([x+1,208,x+3,210,x+4,213],flash)
    }
    dot(201,220,flash);dot(207,218,glow)
  }
  function cask(x,y,r,h){
    const ry=Math.round(r*.4),w=r-3
    // Curved staves and hoops follow an elliptical cylinder.
    for(let d=0;d<=h;d++){
      const rx=w+Math.round(3*Math.sin(Math.PI*d/h))
      const ironBand= d<4 || d>=h-3 || Math.abs(d-h*.68)<2 || Math.abs(d-h*.28)<2
      for(let i=-rx;i<=rx;i++){
        const t=i/rx, a=Math.asin(t)
        const v=y-d+Math.round(ry*Math.sqrt(1-t*t))
        const gap=((a+.2)*4+20)%2
        let c= t<-.88?red:t<-.25?maple:t<.08?oak:t<.63?red:umber
        if(gap<.27)c=seam
        else if(gap<.57)c=t<.05?glow:oak
        if(ironBand)c=t<-.85?iron:t<-.5?tin:t<.12?steel:iron
        if(Math.abs(i)===rx||d===0)c=ink
        line(x+i,v-1,x+i,v,c)
      }
    }
    oval(x,y-h,w+1,ry+1,steel,ink)
    oval(x,y-h,w-1,ry-1,oak,glow)
    for(let i=-w+4;i<w-2;i+=5){
      const t=i/(w-1),d=Math.floor((ry-2)*Math.sqrt(1-t*t))
      line(x+i,y-h-d,x+i,y-h+d,red)
      line(x+i+1,y-h-d,x+i+1,y-h+d,maple)
    }
    oval(x-3,y-h+2,3,2,maple,umber)
    for(const d of [.68,.28])for(const u of [-.74,.12,.72])
      peg(Math.round(x+u*r),Math.round(y-d*h+ry*Math.sqrt(1-u*u)),steel)
  }
  function barrels(){
    cask(182,235,21,43)
    cask(218,255,17,32)
  }
  const draw={bar:counter,stairs,table,barrels,cards:()=>table(cards),supper:()=>table(supper)}[name]
  if(!draw)throw Error('Unknown tavern furniture '+name)
  draw()
  return img
}
