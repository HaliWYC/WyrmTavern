/* Run with Node.js, Playwright and Chrome. The atlas, labels and scale come from the rendered map. */
const fs = require('node:fs');
const path = require('node:path');
const { pathToFileURL } = require('node:url');
const { chromium } = require('playwright-core');

async function exportMap(fragment, target) {
  const browser = await chromium.launch({channel:'chrome', headless:true});
  try {
    const page = await browser.newPage({viewport:{width:1980,height:1580}, deviceScaleFactor:2});
    const errors=[];
    page.on('pageerror', error=>errors.push(error.message));
    await page.goto(pathToFileURL(path.resolve(fragment)).href);
    await page.locator('[data-scene=city]').click();
    await page.locator('.lr-borough-name').first().waitFor();
    await page.evaluate(()=>{
      const map = document.querySelector('#logres-capital-plan');
      const sheet = map.querySelector('.lr-sheet');
      const scale = map.querySelector('.lr-scale');
      const summary = map.querySelector('header');
      const name = summary.querySelector('h2').textContent.split(' · ')[0];
      document.body.style.cssText='margin:0;background:#f6f2e6';
      map.style.cssText='--font-size-base:18px;display:grid;grid-template-columns:minmax(0,1fr);gap:0;padding:28px 38px 22px;background:#f6f2e6;color:#393d32';
      summary.style.cssText='display:grid;grid-template-columns:1fr auto;align-items:end;gap:0;margin:0 0 13px';
      const title=document.createElement('div'),kicker=document.createElement('div'),heading=document.createElement('h2'),status=document.createElement('span');
      kicker.textContent='洛格瑞恩 · 帝都';kicker.style.cssText='font:500 16px system-ui;letter-spacing:.2em;color:#546655';
      heading.textContent=name+'五城区全图';heading.style.cssText='font:500 40px "Songti SC",serif;letter-spacing:.12em;margin:3px 0 0';
      status.textContent='城区布局草图';status.style.cssText='font:400 17px "Songti SC",serif;color:#526052';
      title.append(kicker,heading);summary.replaceChildren(title,status);
      const footer=document.createElement('footer');footer.style.cssText='display:flex;align-items:center;justify-content:space-between;padding-top:13px;font:400 16px system-ui;color:#4a5749';
      const extent=document.createElement('span');extent.textContent=map.dataset.lrPrintExtent;
      footer.append(scale,extent);map.append(footer);
      for(const item of map.querySelectorAll(':scope > .viz-controls,:scope > .lr-foot,:scope > [data-lr-note],:scope > [data-lr-layers]'))item.style.setProperty('display','none','important');
      sheet.style.aspectRatio='1.77';
    });
    await page.evaluate(()=>document.fonts.ready);
    await page.waitForFunction(()=>document.querySelectorAll('.lr-borough-name').length===5);
    await page.evaluate(()=>new Promise(resolve=>requestAnimationFrame(()=>requestAnimationFrame(resolve))));
    if(errors.length)throw new Error(errors.join('\n'));
    await page.locator('#logres-capital-plan').screenshot({path:path.resolve(target)});
  } finally { await browser.close(); }
}
const [fragment,target] = process.argv.slice(2);
if(!fragment||!target||!fs.existsSync(fragment)){
  console.error('用法：node 导出帝都全图.cjs 已生成的地图.html 城域全图.png');process.exitCode=2;
} else exportMap(fragment,target).catch(error=>{console.error(error);process.exitCode=1;});
