'use strict';
// Only the face blinks. Breathing and walking use the same frame on all layers.
function isBlink(column){return column===9||column===10}
function wardrobeColumn(column){return isBlink(column)?0:column}

function idleEyes(redraw){
  const reduced=matchMedia('(prefers-reduced-motion: reduce)');
  const cycle=window.isoHall.idleCycle;
  let timer,index=0,facing=0,standing=false;
  function columnFor(row){
    const column=cycle[index].column;
    return isBlink(column)&&(row===1||row===2||row===6)?0:column;
  }
  function next(){
    index=(index+1)%cycle.length;
    timer=setTimeout(next,cycle[index].durationMs);
    redraw();
  }
  function restart(offset=0){
    clearTimeout(timer);index=0;
    if(standing&&!document.hidden&&!reduced.matches){
      while(offset>=cycle[index].durationMs){
        offset-=cycle[index].durationMs;
        index=(index+1)%cycle.length;
      }
      timer=setTimeout(next,cycle[index].durationMs-offset);
    }
  }
  let stagger=0;
  function refresh(){
    const before=index;
    restart(stagger);
    if(before!==index)redraw();
  }
  document.addEventListener('visibilitychange',refresh);
  reduced.addEventListener('change',refresh);
  return {
    get column(){return columnFor(facing)},
    columnFor,
    stand(row,offset=0){facing=row;standing=true;stagger=offset;restart(stagger)},
    stop(){standing=false;restart()}
  };
}
