import {join} from 'node:path';
import {make} from '../ink.mjs';

// Use the same native crop for the reference render and the layered game sprite.
export function reviewPlates(atlas,review,running,prefix=''){
  const W=112,H=144;
  function plate(name,entries,cols,k){
    const w=86;
    const out=make(cols*w*k,Math.ceil(entries.length/cols)*H*k);
    for(const [i,[r,f]] of entries.entries()){
      const x=(i%cols)*w,y=Math.floor(i/cols)*H;
      out.rect(x*k,y*k,(x+w)*k-1,(y+H)*k-1,'efdfbe');
      out.oval((x+43)*k,(y+131)*k,25*k,6*k,'d5b98b');
      for(let v=0;v<H;v++)for(let u=0;u<w;u++){
        const c=atlas.get(f*W+13+u,r*H+v);
        if(c)out.rect((x+u)*k,(y+v)*k,(x+u+1)*k-1,(y+v+1)*k-1,c);
      }
    }
    out.save(join(review,prefix+name+'.png'));
  }
  if(!running){
    plate(prefix?'Turn':'turn',[4,3,7,2,6,1,5,0].map(r=>[r,0]),4,3);
    plate(prefix?'Steps':'steps',[4,6,7,0].flatMap(r=>Array.from({length:16},(_,i)=>[r,i+1])),8,2);
  }else{
    plate(prefix?'Run':'run',[4,6,7,0].flatMap(r=>Array.from({length:16},(_,i)=>[r,i])),8,2);
  }
}
