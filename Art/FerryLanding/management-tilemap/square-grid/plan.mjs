// The Unity scene and the walk-through use the same layout and obstacle geometry.
import {readFile,writeFile} from 'node:fs/promises';
import assert from 'node:assert/strict';
const dir = new URL('./',import.meta.url);
const raw = await readFile(new URL('../../../../Assets/GameData/Map/FerryTavern/entrance-view-layout.json',dir),'utf8');
const plan=JSON.parse(raw);
const {cellWidth:tile,cellHeight,artworkScale:pixelScale,player:p,combat}=plan;
const {step,origin,entrances}=combat;
const layer=role=>plan.layers.find(l=>l.role===role);
const stairs=layer('stairs').tiles[0];
const stairBounds=p.obstacles.find(b=>b.x===stairs.x-stairs.width/2 && b.y+b.height===stairs.y);
const rugs=layer('rugs').tiles;
assert.equal(tile,cellHeight);
assert.equal(step,combat.tileStep*tile);
assert.equal(stairs.width,step*2);
assert.equal(stairBounds?.width,stairs.width);
assert.equal(stairs.y,p.floor.y+step);
assert.equal(stairs.x+step,p.floor.x+p.floor.width);
const entrance=id=>entrances.find(e=>e.id===id);
assert.deepEqual(entrance('stairs').cells.map(c=>c[0]),[stairs.x-step/2,stairs.x+step/2]);
const stairRugs=rugs.filter(t=>t.tile==='hall-stair-mat');
assert.equal(stairRugs.length,1);
const [rug]=stairRugs;
assert.equal(rug.x,stairs.x);
assert.equal(rug.width,stairs.width);
assert.equal(rug.height,step);
assert.equal(rug.y-rug.height,stairs.y);
assert.deepEqual(entrance('stairs').cells.map(c=>c[1]),[rug.y-step/2,rug.y-step/2]);
for(const {id,cells,targets} of entrances){
    for(const [i,[x,y]] of cells.entries()) {
        assert.equal((x-origin[0])%step,0,id);
        assert.equal((y-origin[1])%step,0,id);
        if(targets.length)assert.equal(targets[i][0],x,id+' has lateral drift');
    }
    if(cells.length!==1)continue;
    const leaf=layer(id).tiles[0];
    assert.equal(leaf.x,cells[0][0],id);
    assert.equal(leaf.y,cells[0][1]-step/2,id);
    for(const sign of plan.layers.filter(l=>l.parentRole===id))
        assert.equal(sign.tiles[0].x,leaf.x);
}
assert.equal(rugs.find(t=>t.tile==='entry-kitchen-mat').x,layer('kitchen').tiles[0].x);
assert.equal(rugs.find(t=>t.tile==='entry-storeroom-mat').x,layer('warehouse').tiles[0].x);
const [left,right]=entrance('entry').cells;
const front=plan.layers.find(l=>l.name==='Front wall cutaway').tiles;
assert.equal(front[1].x+front[1].width/2,left[0]-step/2);
assert.equal(front[2].x-64*pixelScale/2,right[0]+step/2);
assert.equal(rugs.find(t=>t.tile==='entry-exit-mat').x,(left[0]+right[0])/2);
// The graph comes from Unity's foot collision test, including the separated staff area.
const nodes = (await readFile(new URL('unity-cells.csv',dir),'utf8')).trim().split(/\r?\n/).map(s=>s.split(',').map(Number));
const indexes = new Set(nodes.map(String));
assert.equal(nodes.length, indexes.size);
// Reject stale Unity cells when the floor or an obstacle changes.
const [rx,ry]=plan.combat.foot;
function clear(x,y) {
    const r=p.floor;
    return x>=r.x+rx && y>=r.y+ry && x<=r.x+r.width-rx && y<=r.y+r.height-ry &&
        p.obstacles.every(b=>Math.hypot(Math.max(b.x-x,x-b.x-b.width,0)/rx,
                                      Math.max(b.y-y,y-b.y-b.height,0)/ry)>=1);
}
function walkable([x,y],[a,b]) {
    const n=Math.max(1,Math.ceil(4*Math.hypot(a-x,b-y)));
    for (let i=0;i<=n;i++) if(!clear(x+(a-x)*i/n,y+(b-y)*i/n))return false;
    return true;
}
const reachable=new Set(),todo=[left];
for (const cell of todo) {
    if(reachable.has(String(cell)))continue;
    reachable.add(String(cell));
    for(const [dx,dy] of [[step,0],[-step,0],[0,step],[0,-step]]) {
        const next=[cell[0]+dx,cell[1]+dy];
        if(!reachable.has(String(next))&&walkable(cell,next))todo.push(next);
    }
}
assert.deepEqual(reachable,indexes,'Recheck foot collision in Unity before updating the study');
for(const door of plan.combat.entrances){
    for(const [i,cell] of door.cells.entries()){
        assert(indexes.has(String(cell)),door.label);
        if(door.state==='landing')assert(walkable(cell,door.targets[i]),door.label);
        if(door.state==='threshold'){
            const l=plan.layers.find(l=>l.role===door.id);
            const [a,b]=door.targets[i];
            assert(walkable(cell,[a,b+7.25]));
            assert(Math.abs(l.tiles[0].x-a)+rx<=l.doorwayWidth/2);
            assert(b<l.tiles[0].y && b>=l.tiles[0].y-20*pixelScale+ry);
        }
    }
}
const data={width:plan.width,height:plan.height,tile,combat,nodes,floor:p.floor,stairBounds,obstacles:p.obstacles};
await writeFile(new URL('square-layout.json',dir),raw);
await writeFile(new URL('study-data.js',dir),'// Generated with plan.mjs\nwindow.ferryTrial = '+JSON.stringify(data)+';\n');
