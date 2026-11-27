import {chromium, open, W, APP, finish} from './common.mjs';
import fs from 'node:fs';
const steps = +process.argv[2]; const prefix = process.argv[3] || 'r';
const prefer = (process.argv[4]||'').split(',').filter(Boolean);
const gameId = fs.readFileSync(W+'/game-id.txt','utf8').trim(); let done = 0;
const logs=[]; const browser = await chromium.launch();
const P = {};
for (const tag of ['p1','p2']) { P[tag] = await open(browser, tag, logs, W+'/'+tag+'-state.json'); }
const gameLoads = {p1:0,p2:0}, navs={p1:0,p2:0};
for (const tag of ['p1','p2']) {
  const p = P[tag].p;
  p.on('request', r => { if (r.url().includes('/api/GaiaProject/Game/')) gameLoads[tag]++; });
  p.on('framenavigated', f => { if (f === p.mainFrame()) navs[tag]++; });
}
const status = async p => (await p.locator('#statusBar').innerText().catch(()=> '?')).replace(/\s+/g,' ').trim();
const clickables = p => p.locator('polygon.clickable, .interactive-element.clickable').filter({visible:true});
const sortDlg = p => p.locator('ion-modal ion-title', {hasText:'Sort power incomes'}).filter({visible:true});
const actionsBtn = p => p.locator('#statusBar ion-button', {hasText:'Actions'}).filter({visible:true});
const cmdBtns = p => p.locator('#statusBar ion-button').filter({visible:true});
async function kind(p){
  if (await sortDlg(p).count()) return 'sort';
  if (await clickables(p).count()) return 'click';
  if (await actionsBtn(p).count()) return 'actions';
  if (await cmdBtns(p).count()) return 'commands';
  return null;
}
let guard=0, attempt=0, lastN=1, chosen=null; const excluded=new Set();
try {
  await Promise.all(['p1','p2'].map(t => P[t].p.goto(APP+'/#/game/'+gameId)));
  await P.p1.p.waitForTimeout(6000);
  for (const t of ['p1','p2']) logs.push(t+' status: '+await status(P[t].p));
  if (process.env.RELOAD) { const t = process.env.RELOAD; const p = P[t].p;
    await p.screenshot({path:W+'/'+prefix+'-'+t+'-before-reload.png'}); const st0 = await status(p);
    const navs0 = navs[t]; await p.reload(); await p.waitForTimeout(6000);
    await p.screenshot({path:W+'/'+prefix+'-'+t+'-after-reload.png'});
    const hasSession = await p.evaluate(() => Object.keys(localStorage).filter(k => k.includes('auth-token')).length);
    logs.push('RELOAD '+t+': navs '+navs0+'->'+navs[t]+'; status before "'+st0+'" after "'+await status(p)+'"; auth-token keys in localStorage: '+hasSession+'; url '+p.url()); }
  for (let i=1;i<=steps;i++){
    let active=null, k=null;
    for (let w=0;w<20 && !active;w++){ for (const t of ['p1','p2']) { k = await kind(P[t].p); if (k){ active=t; break; } } if(!active) await P.p1.p.waitForTimeout(500); }
    if (!active){ throw new Error('step '+i+': nobody can act; p1="'+await status(P.p1.p)+'" p2="'+await status(P.p2.p)+'"'); }
    const other = active==='p1'?'p2':'p1'; const a=P[active].p, o=P[other].p;
    const before = {loads: gameLoads[other], navs: navs[other], st: await status(o)};
    logs.push('step '+i+' '+active+' ['+k+'] status "'+await status(a)+'"');
    if (k==='sort'){
      const btns = a.locator('ion-modal ion-content ion-button'); const n = await btns.count();
      for (let j=0;j<n;j++){ await btns.nth(j).click(); await a.waitForTimeout(300); }
      await a.locator('ion-modal ion-footer ion-button', {hasText:'Confirm'}).click();
    } else if (k==='actions'){
      await actionsBtn(a).click(); await a.waitForTimeout(1000);
      const items = a.locator('ion-modal.action-sheet ion-item');
      const texts = (await items.allInnerTexts()).map(s=>s.trim());
      logs.push('   available actions: '+JSON.stringify(texts));
      let idx = -1; for (const pr of prefer){ idx = texts.findIndex(t=>!excluded.has(t) && t.toLowerCase().includes(pr.toLowerCase())); if (idx>=0) break; }
      if (idx<0) idx = texts.findIndex(t=>t==='Pass');
      if (idx<0) idx = 0;
      chosen = texts[idx];
      logs.push('   choosing: '+texts[idx]);
      await items.nth(idx).click(); await a.waitForTimeout(1200);
      await a.screenshot({path:W+'/'+prefix+i+'-'+active+'-chose-action.png'});
      if (++guard>8) throw new Error('stuck choosing actions'); i--; continue;
    } else if (k==='click'){
      const n = await clickables(a).count(); lastN = n;
      await clickables(a).nth(attempt % n).click({force:true}); await a.waitForTimeout(800);
      logs.push('   clicked #'+(attempt % n)+' of '+n+' -> "'+await status(a)+'"');
      const conf = a.locator('#statusBar ion-button[color="primary"]').filter({visible:true}).filter({hasNotText:'Actions'});
      if (await conf.count()) { logs.push('   pressing primary: '+(await conf.first().innerText()).trim()); await conf.first().click(); }
      else { if (++guard>8) throw new Error('stuck after click'); i--; continue; }
    } else if (k==='commands'){
      const texts = (await cmdBtns(a).allInnerTexts()).map(s=>s.trim());
      logs.push('   commands: '+JSON.stringify(texts));
      let idx = -1; for (const pr of prefer){ idx = texts.findIndex(t=>t.toLowerCase().includes(pr.toLowerCase())); if (idx>=0) break; }
      if (idx<0) { const colors = await cmdBtns(a).evaluateAll(els => els.map(e => e.getAttribute('color'))); idx = colors.lastIndexOf('primary'); }
      if (idx<0) idx = texts.length-1;
      logs.push('   pressing: '+texts[idx]);
      await cmdBtns(a).nth(idx).click();
    }
    await a.waitForTimeout(3500);
    if (/do not have|cannot|not allowed|invalid/i.test(await status(a))) {
      logs.push('   rejected: "'+await status(a)+'" -> Cancel, try another');
      const c = a.locator('#statusBar ion-button', {hasText:'Cancel'}); if (await c.count()) await c.first().click();
      attempt++; await a.waitForTimeout(800);
      if (attempt >= Math.min(lastN, 6)) {
        const ab = a.locator('#statusBar ion-button', {hasText:'Abort'}); if (await ab.count()) await ab.first().click();
        logs.push('   giving up on "'+chosen+'"'); excluded.add(chosen); attempt=0; await a.waitForTimeout(800);
        if (excluded.size > 6) throw new Error('nothing works');
      }
      i--; continue;
    }
    attempt=0; guard=0; excluded.clear(); done++;
    await a.screenshot({path:W+'/'+prefix+i+'-'+active+'-mover.png'});
    await o.screenshot({path:W+'/'+prefix+i+'-'+other+'-other.png'});
    logs.push('   mover now "'+await status(a)+'"; other before "'+before.st+'" after "'+await status(o)+'"; other Game GETs '+before.loads+'->'+gameLoads[other]+', navs '+before.navs+'->'+navs[other]);
  }
} catch(e){ logs.push('ERROR '+e.stack); for (const t of ['p1','p2']) await P[t].p.screenshot({path:W+'/'+prefix+'-error-'+t+'.png'}); }
logs.push('DONE '+done);
await finish(logs, browser);
