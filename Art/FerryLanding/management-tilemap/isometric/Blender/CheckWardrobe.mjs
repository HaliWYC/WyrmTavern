// Check the lossless sheets written by PackArthur.mjs. Pass --seal only on
// the staging directory to close isolated, enclosed pixels at the collar.
import {readFileSync} from 'node:fs';
import {inflateSync} from 'node:zlib';
import {join} from 'node:path';
import assert from 'node:assert/strict';
import {make} from '../ink.mjs';
import {reviewPlates} from './ReviewPlates.mjs';

const [root,action,folder]=process.argv.slice(2);
assert(root&&(!action||action==='--seal'||(['--review','--compare-features','--compare-looks'].includes(action)&&folder)),
  'CheckWardrobe.mjs <sheets> [--seal | --review <folder> | --compare-features <original sheets> | --compare-looks <original sheets>]');
const review=action==='--review'?folder:null;
const w=112,h=144,people=['Arthur','Hunter','Guard'];
const faceEdge=new Set([0,0x8b4c45ff,0x62303aff,0x321f2cff]);
const eyesPalette=new Set([0x251927ff,0x3a2330ff,0x271a29ff,0xfff1c4ff,0x8d4834ff,0xbe693eff,0xeccec0ff,0xfff2dcff]);
// A contour pass may change skin and outline pixels only. Check both
// directions so a moved pixel, a deleted pixel and a new mark all fail.
const landmarks=new Set([
  ...eyesPalette,0x84403bff,0x9e5042ff,
  0x4a2730ff,0x69372cff,0x371f25ff,0x592627ff,0x49394bff,0x655362ff,0x948577ff,
  0xcf715eff,0xec8b72ff,0xf99e7cff,0xbe6650ff,0xdd805dff,0xf49569ff,0xb96252ff,0xdf805eff,0xf29269ff,
  0x924847ff,0xbd6556ff,0xe4936aff,0xb1662dff,0xe69c3bff,0xf7c854ff,0xffe7a4ff
]);
function sheet(name,suffix,cols,directory=root){
  const path=join(directory,name+suffix+'.png'),png=readFileSync(path);
  // ink.mjs writes RGBA8 with one unfiltered IDAT. Reject converted files.
  assert.equal(png.readUInt32BE(16),cols*w,name);
  assert.equal(png.readUInt32BE(20),8*h,name);
  assert.equal(png.readUInt16BE(24),0x0806,name);
  assert.equal(png.toString('ascii',37,41),'IDAT');
  const raw=inflateSync(png.subarray(41,41+png.readUInt32BE(33)));
  const out=make(w*cols,h*8);
  assert.equal(raw.length,out.h*(4*out.w+1));
  let pos=0,paint=0;
  for(let y=0;y<out.h;y++){
    assert.equal(raw[pos++],0);
    for(let x=0;x<out.w;x++,pos+=4){
      const c=raw.readUInt32BE(pos);
      if(!c)continue;
      assert.equal(c&255,255,name);
      assert(x%w&&x%w<w-1&&y%h&&y%h<h-1,'crop in '+name);
      out.pixels[y*out.w+x]=c;
      paint++;
    }
  }
  assert(paint,'empty sheet '+name);
  return {name,path,data:out.pixels,save:()=>out.save(path)};
}

function verify(suffix,cols){
  const load=name=>sheet(name,suffix,cols);
  const suits=['Base',...people].map(v=>load('Body'+v));
  const faces=people.map(v=>load('Face'+v));
  const beards=[null,load('BeardHunter'),load('BeardGuard')];
  const hairs=[null,...people.map(v=>load('Hair'+v))];
  const pack=load('OverlayHunter'),width=cols*w;
  const heads=[...faces,...beards.slice(1),...hairs.slice(1)];
  const parts=[...heads,...suits,pack];
  const layersFor=(suit,face,hair,beard)=>[suit===suits[2]&&pack,hair,beard,face,suit].filter(Boolean);
  // All inputs use binary alpha. Only pixels differing in a source sheet
  // can alter an assembled look. Check those with every possible occluder.
  if(action==='--compare-looks'){
    const changed=new Set();
    for(const part of parts){
      part.previous=sheet(part.name,suffix,cols,folder).data;
      for(let i=0;i<part.data.length;i++){
        if(part.data[i]!==part.previous[i])changed.add(i);
      }
    }
    for(const suit of suits)for(const face of faces)for(const hair of hairs)for(const beard of beards){
      const layers=layersFor(suit,face,hair,beard);
      for(const p of changed){
        const visible=key=>layers.find(layer=>layer[key][p])?.[key][p]??0;
        assert.equal(visible('data'),visible('previous'),
          'Visible change in '+layers.map(l=>l.name+suffix).join('/')+' at '+[p%width,Math.floor(p/width)]);
      }
    }
    console.log(suffix||'Idle + walk',changed.size,'hidden pixel differences, all looks match');
  }
  if(action==='--compare-features'){
    let checked=0;
    for(const {name,data} of faces){
      const original=sheet(name,suffix,cols,folder).data;
      for(let i=0;i<data.length;i++){
        if(!landmarks.has(original[i])&&!landmarks.has(data[i]))continue;
        assert.equal(data[i],original[i],name+suffix+' feature at '+[i%width,Math.floor(i/width)]);
        checked++;
      }
    }
    console.log(checked,'matching feature pixels');
  }
  const steps=[-width,width,-1,1,-width-1,-width+1,width-1,width+1];
  const patches=new Map();
  let total=0;
  const bright=c=>(c>>>24)+(c>>>16&255)+(c>>>8&255);
  for(let r=0;r<8;r++)for(let f=0;f<cols;f++){
    const start=r*h*width+f*w,eyes=[2,0,0,2,2,1,0,1][r];
    const candidates=[];
    for(const face of faces){
      const glints=[],white=[],lidColumns=new Set();
      for(let y=1;y<88;y++)for(let x=1;x<w-1;x++){
        const p=start+y*width+x,c=face.data[p];
        if(c===0xfff1c4ff)glints.push(x);
        if(c===0xeccec0ff||c===0xfff2dcff)white.push(x);
        if(eyesPalette.has(c)){
          if(f===18)lidColumns.add(x);
          // On a three-quarter turn even the outermost white pixel needs
          // a strip of face before the silhouette on the far side.
          if(r===0||r===3)
            assert(!faceEdge.has(face.data[p+(r===0?-1:1)]),
              'Eye touches face rim at '+[face.name,suffix,r,f,x,y]);
          for(const part of [...beards.slice(1),...hairs.slice(1),pack])
            assert(!part.data[p],part.name+' covers eye at '+[suffix,r,f,x,y]);
        }
        if(c===0x84403bff||c===0x9e5042ff)
          assert(beards[2].data[p],'uncovered mouth under silver beard at '+[face.name,suffix,r,f,x,y]);
      }
      const where=face.name+suffix+' '+[r,f];
      if(f!==17)assert.equal(glints.length,f===18?0:eyes,'Glints at '+where);
      if(!eyes||f===18)assert.equal(white.length,0,'Exposed sclera at '+where);
      if(f===18){
        // Each visible eye should leave one connected span of lid pixels.
        const spans=[...lidColumns].filter(x=>!lidColumns.has(x-1));
        assert.equal(spans.length,eyes,'Closed eyelids at '+where);
        assert(spans.every(x=>lidColumns.has(x+1)),'Clipped eyelid at '+where);
      }
      // Match the visible whites to each projected eye. With the raised
      // camera the far eye naturally sits higher than the near eye.
      for(const x of glints)
        assert(white.some(u=>Math.abs(u-x)<=5),'Missing sclera at '+where);
    }
    // Skip points that can't form a pinhole in any of the 144 combinations.
    for(let y=42;y<=85;y++)for(let x=28;x<84;x++){
      const p=start+y*width+x;
      if(faces.every(l=>l.data[p])||suits.every(l=>l.data[p]))continue;
      if(steps.every(d=>parts.some(l=>l.data[p+d])))candidates.push(p);
    }
    for(const suit of suits)for(const face of faces)for(const hair of hairs)for(const beard of beards){
      total++;
      const layers=layersFor(suit,face,hair,beard);
      for(const p of candidates){
        if(layers.some(l=>l.data[p])||!steps.every(d=>layers.some(l=>l.data[p+d])))continue;
        // Extend only a touching silhouette. The patch must stay attached when
        // clothing is removed. Do not span an open gap between two shapes.
        const edge=[hair,beard,suit,face].find(l=>l&&steps.slice(0,4).some(d=>l.data[p+d]));
        assert(edge,'missing boundary');
        if(!patches.has(edge))patches.set(edge,new Map());
        const colors=steps.map(d=>edge.data[p+d]).filter(Boolean);
        patches.get(edge).set(p,colors.reduce((a,b)=>bright(a)<bright(b)?a:b));
      }
    }
  }
  for(const [part,edits] of patches){
    console.log(part.name+suffix,'enclosed seam pixels',edits.size);
    if(action==='--seal'){
      for(const [p,c] of edits)part.data[p]=c;
      part.save();
    }
  }
  if(action!=='--seal')assert.equal(patches.size,0,'Check unsealed layers');
  if(patches.size)return false;
  if(review){
    for(let i=0;i<people.length;i++){
      const image=make(width,h*8);
      for(const layer of [suits[i+1],faces[i],beards[i],hairs[i+1],i===1&&pack]){
        if(!layer)continue;
        for(let p=0;p<image.pixels.length;p++)if(layer.data[p])image.pixels[p]=layer.data[p];
      }
      reviewPlates(image,review,Boolean(suffix),people[i]+'-3D-');
    }
  }
  console.log(suffix||'Idle + walk',total,'combinations checked');
  return true;
}
for(const [suffix,cols] of [['',24],['Run',16]]){
  // A repaired edge may bound a neighbouring pixel in another outfit.
  // Limit the passes to avoid bridging larger, intentional negative space.
  for(let pass=0;!verify(suffix,cols);pass++)assert(pass<3,'Inspect the seam geometry before continuing');
}
