// Fast companion to CheckArthur.py. Exercise the same pose selection as the
// local hall, without loading a browser or substituting test animations.
import assert from 'node:assert/strict';
import {readFileSync} from 'node:fs';
import {runInNewContext} from 'node:vm';

const code=readFileSync(new URL('../arthur-study.js',import.meta.url),'utf8');
const study=runInNewContext(code+'\narthurStudy');
const frames=study.walkFrames;
assert.equal(frames,16);
for(const [gait,stride,time,contact] of [[study.walk,48,704,8],[study.run,72,512,5]]){
  assert.equal(gait.stridePx,stride);
  assert.equal(gait.cycleMs,time);
  assert.equal(gait.contactFrames,contact);
}

// Each foot's longitudinal distance from the hips, in unscaled ground
// pixels. Walk has double support at heel strike. Run has flight instead.
function plantedFeet(phase,running){
  const gait=study.gait(running);
  return [0,frames/2].map(offset=>{
    const frame=(study.frameAt(phase)-1-offset+frames)%frames;
    if(frame>gait.contactFrames)return null;
    return (frame-gait.contactFrames/2)*gait.stridePx/frames;
  });
}

let peak=0,ground=0,air=0;
for(const run of [true,false]){
  // Nearest-frame rounding draws the next heel just before the wrap.
  for(const phase of [.47,.4999999,.97,.999999999999999]){
    const next=study.switchPhase(phase,run);
    assert.equal(study.frameAt(next),study.frameAt(phase),'wrong heel at '+phase);
  }
  for(let i=0;i<frames*1024;i++){
    const phase=i/(frames*1024);
    const next=study.switchPhase(phase,run);
    assert(next>=0&&next<1);
    const before=plantedFeet(phase,!run),after=plantedFeet(next,run);
    if(before.every(x=>x===null)){
      assert(!run && after.every(x=>x!==null),'release in flight must land');
      air++;
      continue;
    }
    const errors=before.map((v,j)=>v===null||after[j]===null?Infinity:Math.abs(v-after[j]));
    const shift=Math.min(...errors);
    // A nearest run key can differ by half of a 4.5 px interval.
    assert(shift<=study.run.stridePx/(2*frames),'lost ground contact at '+phase);
    peak=Math.max(peak,shift);
    ground++;
  }
}
assert.equal(air,4*1024);
console.log('PASS |',ground,'grounded switches,',air,'in flight | peak key offset',peak,'source px');
