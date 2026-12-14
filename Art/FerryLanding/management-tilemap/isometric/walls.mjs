// Two wall elevations in the same 2:1 projection as the hall floor.
// u runs along the wall from the far corner, h is elevation, z points into the room.
import {make} from './ink.mjs';

const ink='291820', umber='3e2326', bark='5c3029', cedar='824632',
      oak='a35b38', honey='ca8047', edge='efb45d', brass='ffcf73', cream='fff0ad';
const iron=['282133','49394a','725d5c','b29979','e5c795'];
const stone=['443039','644748','855e54','a67b60','c49973','e8bf8c','f4d4a6'];

function elevation(g,side,span,openMask) {
  const north=side>0;
  const point=(u,h,z=0)=>[590+side*(u-z),144+Math.round((u+z)/2)-h];
  const line=(u,h,v,k,c,z=0,w=1)=>g.line(...point(u,h,z),...point(v,k,z),c,w);
  function poly(a,c,b=null,z=0,w=1){
    const pts=[];
    for(let i=0;i<a.length;i+=2)pts.push(...point(a[i],a[i+1],z));
    g.poly(pts,c,b,w);
  }
  const rect=(u,h,v,k,c,b=null,z=0)=>poly([u,h,v,h,v,k,u,k],c,b,z);
  const dot=(u,h,c,z=0)=>g.dot(...point(u,h,z),c);
  let seed=north?12971:7193;
  function rand(n){seed=(Math.imul(seed,1664525)+1013904223)>>>0;return Math.floor(seed/4294967296*n)}
  // Front, exposed end and top have distinct values. All joints snap onto the same slope.
  function beam(x,a,y,b,from,to,face=cedar,end=bark,top=oak,outline=ink){
    g.poly([...point(y,a,from),...point(y,b,from),...point(y,b,to),...point(y,a,to)],end,outline);
    rect(x,a,y,b,face,outline,to);
    g.poly([...point(x,b,from),...point(y,b,from),...point(y,b,to),...point(x,b,to)],top,outline);
  }
  function grain(x,a,y,b,z,light,dark,n){
    for(let i=0;i<n;i++){
      const j=x+rand(y-x-6),k=a+rand(b-a);
      line(j,k,Math.min(y,j+3+rand(13)),k,rand(2)?light:dark,z);
    }
  }
  function timber(x,a,y,b,from,to){
    beam(x,a,y,b,from,to,north?cedar:bark,umber,honey);
    grain(x+2,a+1,y-1,b-1,to,north?oak:cedar,north?bark:umber,Math.max(1,Math.floor((y-x)/6)));
    line(x+1,b-1,y-1,b-1,oak,to);
    line(x+1,b,y-1,b,honey,from+1);
    line(x+1,a+1,y-1,a+1,umber,to);
  }
  function cap(x,y,h,back,front){
    // Long fibres, scarf joints and iron dogs on the exposed top of the cutaway.
    for(let i=0;i<(y-x)/7;i++){
      const a=x+rand(y-x-7),b=Math.min(y-2,a+5+rand(22));
      line(a,h,b,h,rand(2)?'d78e52':'af663d',back+1+rand(front-back-2));
    }
    line(x,h,y-1,h,'e69a54',front-1);
    for(let i=x+28;i<y-5;i+=80){
      g.line(...point(i,h,back+1),...point(i,h,front-1),cedar);
      g.line(...point(i+2,h,back+1),...point(i+2,h,front-1),edge);
      for(const j of [back+4,front-4]){
        const [a,b]=point(i-4,h,j);
        g.rect(a-1,b-1,a+1,b+1,bark);g.dot(a,b-1,honey);
      }
    }
  }
  function post(x){
    // Splayed braces are housed into the sill beam. A short peg catches the light.
    for(const dir of [-1,1]){
      if(x+dir*28>span||x+dir*28<0)continue;
      const tenon=x+dir*28;
      poly([x,62,tenon,99,tenon+dir*2,103,tenon-dir*10,103,x,81],bark,umber,3);
      poly([x,69,tenon,102,tenon-dir*9,102,x,80],cedar,umber,3);
      line(x,79,tenon-dir*9,101,oak,3,2);
      const [a,b]=point(x+dir*15,92,3);
      g.oval(a,b,1,1,umber);g.dot(a,b-1,honey);
    }
    beam(x-6,4,x+6,104,0,7,north?oak:cedar,umber,honey);
    rect(x-5,15,x-3,92,north?honey:oak,null,7);
    rect(x+3,15,x+5,95,bark,null,7);
    for(let j=0;j<7;j++){
      const h=19+rand(52),i=x-3+rand(6);
      line(i,h,i,h+4+rand(16),rand(2)?bark:cedar,7);
    }
    const knot=30+rand(42);
    poly([x-1,knot,x+1,knot+5,x,knot+8,x-2,knot+4],cedar,bark,7);
    line(x-3,knot+3,x-2,knot+7,honey,7);
    beam(x-8,94,x+8,101,0,9,bark,umber,oak);
    line(x-7,99,x+6,99,honey,9);
    // Socket and iron straps wrap round the end grain. The foot sits at floor level.
    beam(x-8,0,x+8,10,0,10,'947467','61494a','cba485');
    line(x-6,9,x+6,9,stone[5],10);
    line(x-7,2,x+6,2,stone[1],10,2);
    for(const h of [14,91]){
      beam(x-6,h-3,x+6,h+2,0,8,iron[1],iron[0],iron[2]);
      line(x-5,h+1,x+5,h+1,iron[2],8);
      for(const dx of [-3,3]){dot(x+dx,h,iron[4],8);dot(x+dx,h-1,iron[2],8)}
    }
  }
  function arch(u,a,t,r,c,b,z=0,rise=r){
    const p=[u-r,a,u-r,t];
    for(let i=0;i<=20;i++){
      const d=Math.PI*i/20;
      p.push(u-Math.round(Math.cos(d)*r),t+Math.round(Math.sin(d)*rise));
    }
    p.push(u+r,a);poly(p,c,b,z);
  }
  // Wedge-shaped voussoirs share the opening's projected ellipse.
  function surround(u,h,r,rise,z,count){
    const at=(j,extra)=>[u-Math.round((r+extra)*Math.cos(j*Math.PI/count)),
      h+Math.round((rise+extra)*Math.sin(j*Math.PI/count))];
    for(let i=0;i<count;i++){
      const key=i===(count-1)/2;
      const b=key?8:6;
      poly([...at(i,0),...at(i,b),...at(i+1,b),...at(i+1,0)],
        key?stone[5]:stone[[3,4,3,3,4][i%5]],stone[1],z);
      line(...at(i+.1,b-1),...at(i+.85,b-1),key?stone[6]:stone[5],z);
    }
  }
  function windowPane(u){
    arch(u,33,70,22,stone[2],umber,1);
    arch(u,34,70,20,stone[4],stone[5],2);
    surround(u,70,16,16,2,9);
    arch(u,35,70,16,bark,umber,3);
    arch(u,36,70,14,'bc6635',ink,3);
    arch(u,37,70,12,'f8ab46',oak,3);
    for(let i=-11;i<=11;i++){
      const hi=70+Math.floor(Math.sqrt(144-i*i));
      line(u+i,42,u+i,hi-2,'ffcc62',3);
      line(u+i,50+Math.abs(i),u+i,hi-4,'ffe690',3);
      for(let h=39;h<hi;h++){
        if((h+i)%12===0||(h-i)%12===0)dot(u+i,h,'b66234',3);
      }
    }
    for(const h of [51,69]){
      line(u-13,h,u+13,h,umber,3,3);
      line(u-13,h+1,u+13,h+1,oak,3);
    }
    line(u,36,u,83,umber,3,3);
    line(u-1,36,u-1,83,honey,3);
    poly([u,56,u+4,61,u,66,u-4,61],cream,bark,3);
    for(const dir of [-1,1]){
      for(let k=42;k<72;k+=10)line(u+dir*16,k,u+dir*21,k-1,stone[2],3);
      line(u+dir*13,81,u+dir*17,83,stone[2],3);
      beam(u+dir*14-3,33,u+dir*14+3,37,0,6,stone[2],stone[1],stone[4]);
    }
    beam(u-23,35,u+23,39,0,8,stone[3],stone[1],stone[5]);
    line(u-21,39,u+21,39,brass,6);
  }
  function lamp(u,h){
    // Cantilever, curled iron hook and a four-sided oil lantern.
    beam(u-4,h-7,u+4,h+11,5,9,umber,ink,cedar);
    const [x,y]=point(u,h,18);
    g.line(...point(u,h-5,8),x,y-14,ink,3);
    g.line(...point(u,h+10,8),x,y-15,ink,3);
    g.line(...point(u,h+11,8),x,y-16,iron[2]);
    g.oval(x,y-12,2,3,iron[1],ink);g.dot(x-1,y-13,honey);
    g.poly([x-7,y-5,x,y-8,x+7,y-5,x+5,y+7,x,y+10,x-5,y+7],ink,ink,2);
    g.poly([x-5,y-5,x+1,y-4,x,y+7,x-4,y+6],'ff972e');
    g.poly([x+3,y-4,x+5,y-5,x+4,y+5,x+2,y+6],'ec6925');
    g.oval(x-2,y+2,2,4,'ffce4d');g.oval(x-2,y+3,1,3,cream);
    g.poly([x-8,y-5,x-2,y-11,x+2,y-11,x+8,y-5,x,y-3],iron[1],ink);
    g.poly([x-5,y-6,x-2,y-9,x,y-9,x,y-5],iron[2]);
    g.line(x-5,y-6,x-2,y-9,honey);
    g.path([x-5,y+7,x,y+9,x+5,y+7],honey);
    g.oval(x,y+11,2,2,oak,ink);g.dot(x,y+10,brass);
  }
  function banner(u,color,light,shadow){
    const z=4;
    beam(u-20,91,u+20,94,0,z,cedar,umber,honey);
    poly([u-15,92,u+15,92,u+15,44,u+9,47,u,36,u-9,47,u-15,44],color,umber,z);
    for(const i of [-13,-9,4,11])line(u+i,91,u+i,48+(i%3),i<0?shadow:light,z,2);
    line(u-12,50,u-12,88,honey,z);line(u+12,50,u+12,88,honey,z);
    poly([u-10,84,u,81,u+10,84,u+9,63,u,55,u-9,63],shadow,edge,z);
    // Paired wings and a central lozenge, woven into the two drapes.
    for(const d of [-1,1]){
      poly([u,70,u+8*d,77,u+6*d,70,u+4*d,70,u+5*d,67,u,65],honey,edge,z);
      dot(u+d*5,73,cream,z);
    }
    for(let i=0;i<3;i++)line(u+(-12+i*12),92,u+(-12+i*12),95,edge,z,2);
    poly([u,76,u+3,71,u,63,u-3,71],brass,oak,z);
    line(u,38,u,34,honey,z,2);
  }
  function hearth(u){
    // Relief increases towards the floor, with a corbelled chimney and raised hearth.
    beam(u-30,78,u+30,116,-8,6,stone[2],stone[0],stone[4]);
    for(const h of [81,90,99,108]){
      for(let j=-28;j<=24;j+=14){
        rect(u+j,h,u+j+13,h+8,stone[3+rand(2)],stone[1],6);
        line(u+j+1,h+7,u+j+12,h+7,stone[5],6);
      }
    }
    poly([u-49,66,u-26,99,u+26,99,u+49,66],stone[2],stone[0],9);
    poly([u-47,67,u-26,98,u+8,98,u+17,67],stone[4],stone[1],9);
    for(let i=0;i<4;i++)line(u-42+i*10,68,u-25+i*6,96,stone[3],9);
    beam(u-49,6,u+49,65,0,12,stone[2],stone[0],stone[3]);
    for(let j=0;j<5;j++){
      const h=6+j*12;
      for(const d of [-1,1]){
        const v=u+33*d;
        rect(v-15,h,v+15,h+12,stone[2+rand(2)],stone[0],12);
        line(v-14,h+11,v+14,h+11,stone[4],12);
        line(v-13,h+9,v-6,h+9,stone[5],12);
        if(j%2===1)line(v,h+1,v,h+11,stone[1],12);
      }
    }
    arch(u,6,32,36,stone[3],stone[0],13,31);
    surround(u,32,29,24,13,11);
    arch(u,6,32,28,'301d27',ink,13,22);
    arch(u,6,28,25,'65282a',umber,13,18);
    arch(u,6,23,23,'ad3d22','82282b',13,13);
    for(const d of [-1,1]){
      for(let h=8;h<32;h+=8)line(u+d*28,h,u+d*35,h,stone[0],13);
    }
    beam(u-55,0,u+55,12,0,19,stone[2],stone[0],stone[4]);
    line(u-53,10,u+53,10,stone[3],19,2);
    line(u-52,2,u+52,2,stone[1],19,2);
    for(let x=-49;x<=49;x+=14){
      g.line(...point(u+x,12,12),...point(u+x,12,18),stone[2]);
      g.line(...point(u+x+1,12,12),...point(u+x+1,12,18),stone[5]);
    }
    line(u-29,12,u+29,12,edge,18);
    for(const [i,h] of [[-14,16],[12,20],[-3,28],[7,14]]){
      const [x,y]=point(u+i,15,14);
      for(const [r,H,c] of [[9,h,'ea6127'],[6,h*.77,'ffab2a'],[3,h*.48,cream]]){
        g.poly([x-r,y,x-r,y-5,x-r*.7,y-H*.77,x-r*.6,y-H*.4,x+1,y-H,x+4,y-H*.45,x+r,y-H*.58,x+r,y-5,x+r*.6,y],c);
      }
      g.dot(x-2,y-h-4,edge);
    }
    line(u-20,13,u+19,15,ink,17,4);line(u-19,15,u+18,17,oak,17,2);
    line(u+15,12,u-15,20,umber,17,4);line(u+14,14,u-14,22,'dc5724',17);
    for(const dx of [-22,-12,0,12,22])line(u+dx,13,u+dx,21,ink,18,2);
    line(u-24,18,u+24,18,ink,18,2);
    timber(u-55,62,u+55,69,0,16);
    line(u-50,68,u+50,68,edge,16);
    for(const dx of [-38,35]){
      const [x,y]=point(u+dx,70,10);
      g.rect(x-3,y-9,x+3,y,bark,ink);g.rect(x-2,y-9,x+2,y-4,'edc289');
      g.oval(x,y-12,1,3,cream,edge);
    }
    const [x,y]=point(u,84,12);
    g.oval(x,y,11,11,umber,ink,2);g.oval(x,y,9,9,'862b2c',honey);
    for(const d of [-1,1])g.path([x,y+3,x+d*5,y-3,x+d*5,y-6],edge,2);
    g.poly([x,y-7,x+3,y-2,x+2,y+5,x,y+7,x-2,y+5,x-3,y-2],brass,oak);
  }
  function serviceDoor(u,id,open){
    // Recessed threshold behind the jamb. The sign moves away with the leaf.
    // Isolate grain on each leaf so switching another door cannot change it.
    seed=419+id;
    const locked=id===2;
    const r=locked?20:18;
    arch(u,0,62,r+6,locked?stone[3]:bark,ink,1,25);
    arch(u,0,62,r+4,locked?stone[4]:honey,umber,2,23);
    arch(u,0,62,r+2,cedar,umber,3,20);
    if(locked){
      for(const d of [-1,1]){
        const x=u+d*(r+4);
        beam(x-3,2,x+3,63,0,3,stone[3],stone[1],stone[4],stone[1]);
        line(x-2,8,x-2,62,stone[5],3);
      }
      surround(u,62,r+1,20,3,9);
    }
    arch(u,0,62,r,ink,ink,4,18);
    if(open){
      arch(u,3,61,16,'42232a',ink,4,16);
      for(let j=0;j<4;j++)line(u-15,5+j*3,u+15,5+j*3,['693b30','5e332f','53282b','482129'][j],4,3);
      rect(u-16,3,u-12,66,bark,ink,4);
      line(u-12,5,u-12,65,honey,4);
      line(u-11,4,u-11,60,oak,4);
    } else {
      for(let i=-r+1;i<r;i++){
        const hh=60+Math.round(17*Math.sqrt(1-i*i/(r*r)));
        const c=(i+r)%(locked?8:7);
        const grain=[umber,oak,cedar,cedar,cedar,cedar,bark,bark];
        line(u+i,2,u+i,hh,grain[c],4);
        if(c===1)line(u+i,23,u+i,42,honey,4);
        if(c===2||c===4)for(let j=0;j<3;j++){
          const h=8+rand(43);line(u+i,h,u+i,h+1+rand(8),rand(2)?bark:oak,4);
        }
      }
      for(const h of [12,55]){
        rect(u-r+1,h-1,u-3,h+2,iron[1],ink,4);
        line(u-r+2,h+1,u-4,h+1,iron[2],4);
        dot(u-7,h,iron[4],4);dot(u-13,h,iron[4],4);
      }
      const [x,y]=point(u+11,33,4);
      g.rect(x-2,y-3,x+2,y+4,iron[1],ink);
      g.oval(x,y,2,2,honey,ink);g.dot(x-1,y-1,cream);
      if(locked){
        // Keep the low point of the chain visible beside the stair rail.
        for(const d of [-1,1])for(let j=0;j<=6;j++){
          const [a,b]=point(u-6+(d*20+6)*j/6,36+Math.round(j*j*.35),5);
          g.oval(a,b,2,2,iron[1],ink);g.dot(a,b-1,iron[3]);
        }
        const [x,y]=point(u-6,35,6);
        g.oval(x,y-3,4,5,iron[2],ink);
        g.rect(x-5,y-3,x+5,y+6,honey,ink);g.line(x-4,y-2,x+4,y-2,brass);
        g.oval(x,y,1,1,ink);g.line(x,y,x,y+3,ink);
      } else {
        rect(u-10,49,u+10,66,id?'264455':'4e4627',ink,6);
        rect(u-9,50,u+9,65,null,honey,6);
        if(id===0){
          poly([u-7,58,u+7,58,u+3,53,u-3,53],brass,edge,6);
          line(u+1,58,u+5,63,cream,6,2);
          line(u-6,58,u+6,58,cream,6);
        } else {
          rect(u-5,53,u+5,62,null,brass,6);line(u-5,53,u+5,62,brass,6);
          line(u-5,62,u+5,53,edge,6);
        }
      }
    }
    for(const dx of [-1,1]){
      const v=u+dx*(r+4);
      rect(v-3,2,v+3,8,stone[2],ink,4);
      line(v-3,7,v+3,7,stone[4],4);
      if(locked)for(let j=12;j<=64;j+=10)line(v-3,j,v+2,j,stone[1],3);
    }
    line(u-r-1,0,u+r+1,0,stone[2],4,2);
    line(u-r,1,u+r,1,stone[4],4);
    if(!locked){
      poly([u-6,89,u+6,89,u+4,81,u-4,81],oak,umber,4);
      poly([u-2,85,u,87,u+2,85,u,83],brass,bark,4);
    }
  }
  function shelf(u){
    const inks=[
      ['205052','43826c','81c69a'],['683331','af4d32','e5924c'],
      ['325064','547d96','b3cfc7'],['77352f','c88036','edc86a']
    ];
    beam(u-63,18,u+63,88,0,3,umber,bark,cedar);
    for(let i=-60;i<62;i+=9)line(u+i,21,u+i,86,'4c2928',3,2);
    for(const v of [u-62,u+62,u-19,u+19])beam(v-2,16,v+2,88,2,10,cedar,umber,oak);
    for(const h of [19,42,65,88]){
      timber(u-66,h-3,u+66,h,1,12);
      if(h===88)continue;
      for(const i of [-54,-43,-34,-26,-10,0,12,29,38,52]){
        if(rand(7)===0)continue;
        const [x,y]=point(u+i,h+2,8),k=rand(4),v=8+rand(5),[s,m,t]=inks[k];
        g.oval(x,y,4,2,ink);
        g.rect(x-3,y-v+2,x+3,y,s,ink);
        g.oval(x,y-v+2,3,3,s,ink);
        g.rect(x-1,y-v-5,x+1,y-v+1,s,ink);
        g.line(x-2,y-v-4,x+2,y-v-4,honey);
        g.line(x,y-v-3,x,y-v,m);
        g.line(x-1,y-v,x-2,y-v+3,t);g.line(x-2,y-v+3,x-2,y-1,m);
        if(rand(3))g.rect(x-2,y-5,x+1,y-3,'dbad6f');
      }
    }
    for(let i=0;i<2;i++){
      const [x,y]=point(u+70+i*19,68-i*13,4);
      g.line(x,y-25,x,y,ink,2);g.oval(x,y,8,10,cedar,ink);
      g.oval(x,y,6,8,oak,honey);g.line(x-4,y-4,x-1,y-7,brass);
      g.oval(x,y,4,6,bark,cedar);
    }
  }
  function stairOpening(){
    seed=794;
    // The upper landing rises above the ceiling line of the adjoining ground floor.
    beam(551,4,650,168,-21,0,bark,umber,oak);
    rect(557,4,644,161,'211923',ink);
    rect(566,18,643,153,'37202a',ink);
    for(let j=0;j<5;j++){
      const h=79+j*10;
      rect(562,h,641,h+10,j<2?umber:'291a22',ink);
      line(563,h+8,640,h+8,[cedar,bark,'512a2a',umber,'341d26'][j],0,3);
      if(j<3)line(582,h+9,624-j*5,h+9,[oak,cedar,bark][j]);
    }
    timber(546,159,652,169,-21,4);
    cap(547,652,169,-21,4);
    for(const x of [552,646]){
      beam(x-5,0,x+5,160,-4,4,cedar,bark,honey);
      line(x-4,10,x-4,159,honey,4);
      beam(x-6,151,x+6,157,-5,5,bark,ink,honey);
      line(x-4,155,x+5,155,oak,5);
      line(x+2,99,x+2,146,bark,4,2);
      beam(x-6,119,x+6,124,-4,5,iron[1],ink,iron[2]);
      for(const d of [-3,3])dot(x+d,122,iron[4],5);
      line(x,129,x+(x===552?25:-25),159,ink,3,7);
      line(x,129,x+(x===552?25:-25),159,cedar,3,4);
    }
  }
  // Broad limewash patches in the old hall's warm palette, over a low stone plinth.
  beam(0,0,span,109,-13,0,north?'e1b786':'c9946b',umber,oak);
  const plaster=north?['d6a676','ebc393','dcae7e']:['be8863','d6a174','c18c66'];
  for(let i=0;i<span/4;i++){
    const u=rand(span-25)+1,h=17+rand(76),c=plaster[rand(3)],w=6+rand(17);
    poly([u,h,u+w-4,h+3,u+w,h+6,u+5,h+5],c);
    if(w>15)line(u+5,h-3,u+11,h-2,c);
  }
  rect(0,94,span,100,north?'bf885e':'ab6f53');
  rect(0,13,span,16,north?'cf9e70':'b37a59');
  for(let i=0;i<span;){
    const end=Math.min(span,i+18+rand(19));
    beam(i,0,end,11,0,3,rand(2)?'886961':'987769',stone[1],stone[4],stone[1]);
    if(end-i>14){
      line(i+1,9,end-3,9,'b08e74',3);
      line(i+2,2,end-1,2,'755653',3);
      line(i+2,8,i+3,5,stone[3],3);
    }
    i=end;
  }
  timber(0,10,span,14,0,4);
  timber(0,101,span,112,-13,3);
  cap(0,span,112,-13,3);
  line(1,111,span-1,111,honey,3);
  if(north){
    shelf(110);
    windowPane(249);
    for(const x of [5,208,291,372,472,551])post(x);
    for(const x of [211,375,475])lamp(x,65);
    serviceDoor(325,0,openMask&1);serviceDoor(425,1,openMask&2);serviceDoor(525,2,false);
    stairOpening();
  } else {
    for(const x of [49,112,437,500])windowPane(x);
    banner(191,'8c2635','b33a36','6b2332');banner(359,'8c2635','b33a36','6b2332');
    for(const x of [6,80,151,222,328,396,468,546])post(x);
    for(const x of [84,400,472])lamp(x,65);
    hearth(275);
  }
}

export function walls(openMask=0){
  const g=make(1280,800);
  elevation(g,-1,550,openMask);
  elevation(g,1,650,openMask);
  g.poly([574,24,590,32,606,24,606,33,590,42,574,33],cedar,ink);
  g.poly([574,24,590,32,590,42,574,33],bark,ink);
  g.poly([574,24,590,16,606,24,590,32],oak,ink);
  g.poly([578,24,590,18,602,24,590,30],honey,bark);
  g.poly([584,24,590,21,596,24,590,27],bark,umber);
  g.line(587,23,590,22,edge);
  return g;
}
