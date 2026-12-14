// Resolve the orthographic sample buffers directly onto the project's native grid.
// No antialias colours: the winning sample must belong to a Blender colour ramp.
import {readFileSync,existsSync} from 'node:fs';
import {join} from 'node:path';
import assert from 'node:assert/strict';
import {make} from '../ink.mjs';
import {reviewPlates} from './ReviewPlates.mjs';

const [dir,output,review]=process.argv.slice(2);
const W=112,H=144;
const partPath=join(dir,'part.json');
const {part,character}=existsSync(partPath)?JSON.parse(readFileSync(partPath)):{};
// Pigmented contours on the lit silhouette, cooler ink under the boots and in shadow.
const rim={hair:'502c36',skin:'8b4c45',shirt:'815258',vest:'59253c',leather:'492834',cloth:'37354c'};
const ink={hair:'2e1c2a',skin:'62303a',shirt:'56313a',vest:'351c30',leather:'2e1e2d',cloth:'272032'};
const colors=[null],lookup=new Map();
const families={
  Hair:'hair',Fringe:'hair',Undercoat:'hair',Copper:'hair',
  Skin:'skin',Ear:'skin',Blush:'skin',Linen:'shirt',Folds:'shirt',
  Wine:'vest',Hem:'vest',Binding:'leather',Russet:'leather',Sole:'leather',
  Gold:'gold',Breeches:'cloth'
};
const data=JSON.parse(readFileSync(join(dir,'palette.json')));
for(const [mat,tones] of Object.entries(data))for(const [i,c] of tones.entries()){
  const code=parseInt(c,16);
  lookup.set(code,colors.length);
  colors.push({code,rgba:code*256+255,mat,type:families[mat.split('.')[0]],i});
}
function nearest(code){
  if(lookup.has(code))return lookup.get(code);
  let best=1,distance=Infinity;
  for(let i=1;i<colors.length;i++){
    let d=0;
    for(const q of [0,8,16])d+=((code>>q&255)-(colors[i].code>>q&255))**2;
    if(d<distance){distance=d;best=i}
  }
  lookup.set(code,best);return best;
}
// The face provides real occlusion while baking the beard and fringe. Strip
// those depth references before drawing outlines, so swapping parts cannot
// paste a cheek, eye or the hunter's earring onto another person's face.
function keep(piece,grid,p){
  if(!piece)return false;
  if(piece.type==='hair')return true;
  if(part==='Beard')return character==='Guard' && piece.mat==='Lip';
  if(piece.mat==='Binding')return true;
  if(piece.mat!=='Gold')return false;
  // The ponytail band borders the leather tie. The earring touches skin.
  for(let y=-4;y<=4;y++)for(let x=-4;x<=4;x++)
    if(colors[grid[p+W*y+x]]?.mat==='Binding')return true;
  return false;
}
function resolve(file,closed){
  const buf=readFileSync(file);
  assert(buf[2]===2&&buf[16]===32&&buf[1]===0,'expected 32-bit uncompressed TGA');
  const w=buf.readUInt16LE(12),h=buf.readUInt16LE(14),s=w/W;
  assert(Number.isInteger(s)&&h===s*H);
  const start=18+buf[0],grid=new Uint8Array(W*H);
  const votes=new Uint16Array(colors.length);
  const glint=colors.findIndex(c=>c?.mat==='Milk');
  const eye=colors.findIndex(c=>c?.mat==='Iris');
  // At full blink several eye pigments collapse into one thin crease.
  // Count the projected line as a whole so it survives the skin vote.
  const lid=closed&&(!part||part==='Face')
    ?colors.map(c=>['Iris','Ink','Honey','Milk'].includes(c?.mat)):null;
  const highlights=[],crease=[];
  for(let y=0;y<H;y++)for(let x=0;x<W;x++){
    let coverage=0,best=0,line=0;
    votes.fill(0);
    for(let j=0;j<s;j++){
      const row=buf[17]&32?y*s+j:h-1-y*s-j;
      let o=start+4*(row*w+x*s);
      for(let i=0;i<s;i++,o+=4){
        if(buf[o+3]<128)continue;
        coverage++;
        const c=nearest(buf[o]+256*buf[o+1]+65536*buf[o+2]);
        if(lid?.[c])line++;
        // Resolve sub-pixel catchlights once per projected eye. Independent
        // majority votes here would make them flicker during a head turn.
        if(c===glint)highlights.push([x+(i+.5)/s,y+(j+.5)/s]);
        const ink=c===glint?eye:c;
        votes[ink]+=2+(Math.abs(i-s*.5+.5)<1&&Math.abs(j-s*.5+.5)<1);
        if(votes[ink]>votes[best])best=ink;
      }
    }
    if(coverage*2>=s*s)grid[y*W+x]=best;
    if(line>=s*s*.2)crease.push(y*W+x);
  }
  // Keep only interior samples. A grazing eyelid must not replace the
  // last skin pixel or tint the outline.
  for(const p of crease)
    if(grid[p-1]&&grid[p+1]&&colors[grid[p]]?.mat==='Skin')grid[p]=eye;
  while(highlights.length){
    const x0=highlights[0][0];
    let sx=0,sy=0,n=0;
    const lit=new Set();
    for(let i=highlights.length-1;i>=0;i--){
      if(Math.abs(highlights[i][0]-x0)>3)continue;
      const [[x,y]]=highlights.splice(i,1);
      sx+=x;sy+=y;n++;
      lit.add(Math.floor(y)*W+Math.floor(x));
    }
    if(n>s*s*.5){
      // A grazing view can put the glint centroid on the sclera. Only
      // resolve it where the renderer saw the glint on the dark eye.
      let best=-1,dist=Infinity;
      for(const p of lit){
        const mat=colors[grid[p]]?.mat;
        if(mat!=='Iris'&&mat!=='Ink')continue;
        const d=(p%W+.5-sx/n)**2+(Math.floor(p/W)+.5-sy/n)**2;
        if(d<dist){best=p;dist=d}
      }
      if(best>=0)grid[best]=glint;
    }
  }
  const trim=part==='Beard'||part==='Hair';
  const cel=make(W,H);
  const visible=trim?grid.map((c,p)=>keep(colors[c],grid,p)?c:0):grid;
  for(let y=0;y<H;y++)for(let x=0;x<W;x++){
    const p=y*W+x,a=colors[visible[p]],borders=[p-1,p+1,p-W,p+W];
    if(!a){
      const edge=colors[visible[p+W]||visible[p+1]||visible[p-1]||visible[p-W]];
      if(edge && !(trim&&grid[p])){
        const tones=(visible[p+W]||visible[p+1])&&edge.i>1 ? rim : ink;
        cel.dot(x,y,tones[edge.type]||'321f2c');
      }
      continue;
    }
    let value=a.rgba;
    // Keep the dark side of the seam on the garment or fringe, never the cheek.
    // A narrow occlusion shadow below the bangs and the chin connects
    // adjacent surfaces even where their diffuse colours are equally light.
    if(a.mat==='Skin' && a.i>=2 && [p-W,p-2*W,p-W-1].some(n=>colors[grid[n]]?.type==='hair'))
      value=colors[grid[p]-1].rgba;
    if(a.type==='shirt' && a.i>=2 && [p-W,p-2*W].some(n=>['skin','hair'].includes(colors[grid[n]]?.type)))
      value=colors[grid[p]-1].rgba;
    if(a.type){
      for(const n of borders){
        const b=colors[grid[n]];
        if(!b?.type||b.type===a.type)continue;
        if(a.type==='hair'&&b.type==='skin')value=character==='Guard'?'514151':'452331';
        if(a.type==='vest'&&b.type!=='gold')value='542235';
        if(a.type==='leather'&&b.type!=='gold')value='39212b';
        if(a.type==='shirt'&&b.type==='skin')value='89504a';
      }
    }
    cel.dot(x,y,value);
  }
  assert(!cel.pixels.slice(0,W).some(Boolean)&&!cel.pixels.slice(-W).some(Boolean)&&
         !cel.pixels.some((v,i)=>v&&(i%W===0||i%W===W-1)),'cropped at '+file);
  return cel;
}
// Account for visible eyes at each camera angle, independent of the outfit.
// Blink frames intentionally occlude one or both specular highlights.
const expectedGlints=[2,0,0,2,2,1,0,1];
const light=colors.find(c=>c?.mat==='Milk').rgba;
function pack(first,columns,dest){
  const atlas=make(columns*W,8*H);
  for(let row=0;row<8;row++){
    const poses=new Set();
    for(let f=0;f<columns;f++){
      const file=join(dir,row+'-'+String(first+f).padStart(2,'0')+'.tga');
      const cel=resolve(file,first+f===18);
      const count=cel.pixels.reduce((n,rgba)=>n+(rgba===light),0);
      if(!part||part==='Face'){
        if(f!==17)assert.equal(count,f===18?0:expectedGlints[row],'eye highlights at '+file);
      }else assert.equal(count,0,'stray eye on '+file);
      if(part!=='Overlay'&&part!=='Beard')assert(cel.pixels.some(Boolean),'empty '+file);
      if(f<=16)poses.add(Buffer.from(cel.pixels.buffer).toString('base64'));
      atlas.blit(cel,f*W,row*H);
    }
    if(!part||part==='Body')assert.equal(poses.size,Math.min(columns,17),'missing step in row '+row);
  }
  atlas.save(dest);
  if(review)reviewPlates(atlas,review,first!==0);
  console.log('8 directions x',columns,'poses |',atlas.w,atlas.h,'|',new Set(atlas.pixels).size-1,'opaque colors');
}
assert(output && /\.png$/i.test(output),'Pass a .png destination for the walk and run sheets');
pack(0,24,output);
pack(24,16,output.replace(/\.png$/i,'Run.png'));
