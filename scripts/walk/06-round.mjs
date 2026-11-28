import {chromium, open, W, APP, API, finish, api, accessToken, watchRealtime, until} from './common.mjs';
import fs from 'node:fs';
const steps = +process.argv[2]; const prefix = process.argv[3] || 'r';
const prefer = (process.argv[4]||'').split(',').filter(Boolean);
const gameId = fs.readFileSync(W+'/game-id.txt','utf8').trim(); let done = 0;
// FULL=1: play until the game is over (at most `steps` steps): each player makes PER_ROUND moves a round, then passes;
// each move is the kind of VARIETY played least so far among those offered
const FULL = !!process.env.FULL, PER_ROUND = 3;
// LIVE=1: the live-update checks of the round: 2 (tab switch) once the pages are open, 1 (dropped connection) on the
// first move, 3 (Realtime unreachable) on the second, 6 (token refresh failed) on the third; each logs a "live check"
// line and throws on failure, and the round fails if one of them did not run
const LIVE = !!process.env.LIVE, RT = {}, liveChecks = [1, 3, 6]; let armed = null, movedAt = 0;
// no 'power action' and no 'booster': their terraforming kinds force a mine that often cannot be paid, and the game then offers only an ABORT that does nothing
const VARIETY = ['upgrade','colonize','research','qic action','federation','tile','gaia project','ac - '];
const moves = {}, used = {};
const game = async () => (await api('api/GaiaProject/Game/'+gameId, {token: accessToken('p1')})).json;
const logs=[]; const browser = await chromium.launch();
if (FULL) { const push = logs.push.bind(logs); logs.push = (...l) => { fs.appendFileSync(W+'/'+prefix+'.log', l.join('\n')+'\n'); return push(...l); }; }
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
let guard=0, attempt=0, lastN=1, chosen=null, noProg=0; const excluded=new Set();
// FULL: kinds of move (by their menu text) that made no progress or were refused: never chosen again; forcePass: that player passes for the rest of the round
const avoid=new Set(); const forcePass={};
// the game as the API shows it to p1, without its timestamps: a step counts only when this changed
const snap = async () => JSON.stringify(await game(), (k,v) => k==='timestamp' ? undefined : v);
const statuses = async () => 'p1="'+await status(P.p1.p)+'" p2="'+await status(P.p2.p)+'"';
let prevSnap = null;
// check 2: tab switches fire visibilitychange, and the page calls Connect each time: nothing new may be fetched or joined
// while subscribed; and Connect is really called: a channel stopped for want of a session is made again by a
// visibilitychange once the session is back (nothing else makes it again)
async function tabSwitchCheck() {
  const p = P.p1.p;
  if (!await until(() => RT.p1.subscribed > 0, 20000)) throw new Error('live check 2 (tab switch): p1 never subscribed');
  await p.waitForTimeout(2000);
  const b = {loads: gameLoads.p1, sockets: RT.p1.sockets, joins: RT.p1.joins};
  for (let k=0;k<3;k++) { await p.evaluate(() => document.dispatchEvent(new Event('visibilitychange'))); await p.waitForTimeout(500); }
  await p.waitForTimeout(4000);
  const msg = 'live check 2 (tab switch): 3 visibilitychange on p1: Game GETs '+b.loads+'->'+gameLoads.p1+', Realtime sockets '+b.sockets+'->'+RT.p1.sockets+', joins '+b.joins+'->'+RT.p1.joins;
  logs.push(msg);
  if (gameLoads.p1 !== b.loads || RT.p1.sockets !== b.sockets || RT.p1.joins !== b.joins) throw new Error(msg);
  const key = await p.evaluate(() => Object.keys(localStorage).find(k => k.includes('auth-token')));
  const saved = await p.evaluate(k => { const v = localStorage.getItem(k); localStorage.removeItem(k); return v; }, key);
  await RT.p1.drop(); await p.waitForTimeout(6000);
  const stopped = {joins: RT.p1.joins, subscribed: RT.p1.subscribed};
  await p.waitForTimeout(3000);
  const idle = RT.p1.joins === stopped.joins;
  await p.evaluate(([k, v]) => localStorage.setItem(k, v), [key, saved]);
  await p.evaluate(() => document.dispatchEvent(new Event('visibilitychange')));
  const back = await until(() => RT.p1.subscribed > stopped.subscribed, 10000);
  const msg2 = 'live check 2 (tab switch): p1 without a session in storage, socket dropped: '+(idle ? 'no join' : 'a join')+' while it lasted; session back, 1 visibilitychange: '+(back ? 'subscribed again' : 'not subscribed again within 10 s');
  logs.push(msg2);
  if (!idle || !back) throw new Error(msg2);
}
// before a move: check 1 closes the other player's Realtime socket, check 3 closes the mover's and blocks new ones, check 6
// takes the other player's page off the network for 40 s (Realtime, sign-in and API requests fail) with its session expired,
// so every token refresh fails (auth-js retries one for up to 30 s), then puts it back on
async function armLive(active, other) {
  const n = liveChecks.shift(); armed = {n, mover: active, other, loads: gameLoads[active]};
  if (n === 1) { await RT[other].drop(); logs.push('live check 1 (dropped connection): '+other+"'s Realtime socket closed under the page; "+active+' moves'); }
  else if (n === 6) { const p = P[other].p; let aborted = 0;
    await p.route('**/auth/v1/**', r => { if (r.request().url().includes('/token')) aborted++; return r.abort(); });
    await p.route(API+'/**', r => r.abort());
    await p.evaluate(() => { const k = Object.keys(localStorage).find(k => k.includes('auth-token')); const s = JSON.parse(localStorage.getItem(k)); s.expires_at = Math.floor(Date.now()/1000) - 60; localStorage.setItem(k, JSON.stringify(s)); });
    RT[other].blocked = true; await RT[other].drop(); await p.waitForTimeout(40000);
    // sign-in first: a request whose token could not be read goes out while the API is still off, as it would offline
    await p.unroute('**/auth/v1/**'); await p.waitForTimeout(1000); await p.unroute(API+'/**'); RT[other].blocked = false;
    logs.push('live check 6 (token refresh failed): '+other+" off the network for 40 s with its session expired: "+aborted+' token refreshes failed; back on; '+active+' moves'); }
  else { RT[active].blocked = true; await RT[active].drop(); logs.push('live check 3 (Realtime unreachable): '+active+"'s Realtime socket closed, new ones blocked; "+active+' moves'); }
}
// after the move: checks 1 and 6 want it on the other player's page without a reload (6 within 30 s), check 3 on the mover's
// page, not left "Executing..."
async function verifyLive(a, o, before) {
  const {n, mover, other, loads} = armed; armed = null; const left = () => Math.max(0, movedAt + (n === 6 ? 30000 : 20000) - Date.now());
  if (n === 1 || n === 6) {
    const ok = await until(async () => { const st = await status(o); return st !== before.st && !st.includes('Executing'); }, left());
    const msg = 'live check '+(n === 1 ? '1 (dropped connection)' : '6 (token refresh failed)')+': '+other+' status before "'+before.st+'" now "'+await status(o)+'", navs '+before.navs+'->'+navs[other];
    logs.push(msg); if (!ok || navs[other] !== before.navs) throw new Error(msg);
    return;
  }
  const ok = await until(async () => gameLoads[mover] > loads && !(await status(a)).includes('Executing'), left());
  const msg = 'live check 3 (Realtime unreachable): '+mover+' status now "'+await status(a)+'", Game GETs since the move '+(gameLoads[mover]-loads);
  logs.push(msg); if (!ok) throw new Error(msg);
  // the mover's page makes its channel again once Realtime answers (recovery every 10 seconds by now)
  const subs = RT[mover].subscribed; RT[mover].blocked = false;
  const back = await until(() => RT[mover].subscribed > subs, 30000);
  logs.push('live check 3 (Realtime unreachable): '+mover+(back ? ' subscribed again' : ' did not subscribe again within 30 s'));
  if (!back) throw new Error('live check 3 (Realtime unreachable): '+mover+' did not subscribe again within 30 s');
}
try {
  if (LIVE) for (const t of ['p1','p2']) RT[t] = await watchRealtime(P[t].p);
  await Promise.all(['p1','p2'].map(t => P[t].p.goto(APP+'/#/game/'+gameId)));
  await P.p1.p.waitForTimeout(6000);
  prevSnap = await snap();
  for (const t of ['p1','p2']) logs.push(t+' status: '+await status(P[t].p));
  if (LIVE) await tabSwitchCheck();
  if (process.env.RELOAD) { const t = process.env.RELOAD; const p = P[t].p;
    await p.screenshot({path:W+'/'+prefix+'-'+t+'-before-reload.png'}); const st0 = await status(p);
    const navs0 = navs[t]; await p.reload(); await p.waitForTimeout(6000);
    await p.screenshot({path:W+'/'+prefix+'-'+t+'-after-reload.png'});
    const hasSession = await p.evaluate(() => Object.keys(localStorage).filter(k => k.includes('auth-token')).length);
    logs.push('RELOAD '+t+': navs '+navs0+'->'+navs[t]+'; status before "'+st0+'" after "'+await status(p)+'"; auth-token keys in localStorage: '+hasSession+'; url '+p.url()); }
  for (let i=1;i<=steps;i++){
    if (FULL) { const g = await game(); if (g.ended) { logs.push('ENDED after round '+g.currentRound+': '+g.players.map(p=>p.username+' '+p.state.points).join(', ')); break; } }
    let active=null, k=null;
    for (let w=0;w<20 && !active;w++){ for (const t of ['p1','p2']) { k = await kind(P[t].p); if (k){ active=t; break; } } if(!active) await P.p1.p.waitForTimeout(500); }
    if (!active){ throw new Error('step '+i+': nobody can act; p1="'+await status(P.p1.p)+'" p2="'+await status(P.p2.p)+'"'); }
    const other = active==='p1'?'p2':'p1'; const a=P[active].p, o=P[other].p;
    const before = {loads: gameLoads[other], navs: navs[other], st: await status(o)};
    logs.push('step '+i+' '+active+' ['+k+'] status "'+await status(a)+'"');
    if (LIVE && !armed && liveChecks.length) await armLive(active, other);
    if (k==='sort'){
      // events go to the dialog's own buttons: right after the dialog opens, a leftover overlay can catch real clicks
      const dlg = a.locator('ion-modal.show-modal', {has: a.locator('ion-title', {hasText:'Sort power incomes'})}).last();
      const btns = dlg.locator('ion-content ion-button'); const n = await btns.count();
      for (let j=0;j<n;j++){ await btns.nth(j).dispatchEvent('click'); await a.waitForTimeout(300); }
      await dlg.locator('ion-footer ion-button', {hasText:'Confirm'}).dispatchEvent('click');
    } else if (k==='actions'){
      await actionsBtn(a).click(); await a.waitForTimeout(1000);
      const items = a.locator('ion-modal.action-sheet ion-item');
      const texts = (await items.allInnerTexts()).map(s=>s.trim());
      logs.push('   available actions: '+JSON.stringify(texts));
      let idx = -1;
      if (!FULL) for (const pr of prefer){ idx = texts.findIndex(t=>!excluded.has(t) && t.toLowerCase().includes(pr.toLowerCase())); if (idx>=0) break; }
      else { const g = await game(); const key = active+':'+g.currentRound;
        // a terraforming power action or round booster forces a mine, and the game offers no conversion then: without its 2 credits and 1 ore the player is stuck
        const own = g.players.find(p=>p.id===g.activePlayer.id).state.resources, poor = own.credits < 6 || own.ores < 6;
        const passing = forcePass[active]===g.currentRound;
        if ((moves[key]??0) < PER_ROUND && guard < 4 && !passing) {
          const order = [...VARIETY].sort((x,y)=>(used[x]??0)-(used[y]??0)).filter(pr=>!(poor && (pr==='power action' || pr==='booster')));
          for (const pr of order){ idx = texts.findIndex(t=>!excluded.has(t) && !avoid.has(t) && t.toLowerCase().includes(pr)); if (idx>=0) { used[pr]=(used[pr]??0)+1; break; } }
          if (idx>=0) moves[key]=(moves[key]??0)+1;
        } }
      if (idx<0) idx = texts.findIndex(t=>t==='Pass');
      if (idx<0) idx = 0;
      chosen = texts[idx];
      logs.push('   choosing: '+texts[idx]);
      await items.nth(idx).click(); await a.waitForTimeout(1200);
      await a.screenshot({path:W+'/'+prefix+i+'-'+active+'-chose-action.png'});
      if (++guard>(FULL?12:8)) throw new Error('stuck choosing actions'); i--; continue;
    } else if (k==='click'){
      const n = await clickables(a).count(); lastN = n;
      await clickables(a).nth(attempt % n).click({force:true}); await a.waitForTimeout(800);
      logs.push('   clicked #'+(attempt % n)+' of '+n+' -> "'+await status(a)+'"');
      const conf = a.locator('#statusBar ion-button[color="primary"]').filter({visible:true}).filter({hasNotText:'Actions'});
      // a choice between commands before the confirmation (what to upgrade to, the satellites' Done)
      const choice = cmdBtns(a).filter({hasNotText:/^\s*(cancel|abort|reset)\s*$/i});
      if (FULL && !await conf.count() && await choice.count()) { logs.push('   choosing: '+(await choice.first().innerText()).trim()); await choice.first().click(); await a.waitForTimeout(800); }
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
    movedAt = Date.now(); await a.waitForTimeout(3500);
    if (/do not have|cannot|not allowed|invalid/i.test(await status(a))) {
      logs.push('   rejected: "'+await status(a)+'" -> Cancel, try another');
      const c = a.locator('#statusBar ion-button', {hasText:'Cancel'}); if (await c.count()) await c.first().click();
      if (FULL) {
        await a.waitForTimeout(800);
        const ab = a.locator('#statusBar ion-button', {hasText:'Abort'}); if (await ab.count()) await ab.first().click();
        logs.push('   refused move "'+chosen+'": never again, '+active+' passes now');
        if (chosen) avoid.add(chosen); forcePass[active] = (await game()).currentRound;
        // a refused pass counts too: 5 refusals or unchanged steps in a row end the walk
        if (++noProg >= 5) throw new Error('no progress: '+noProg+' refused or unchanged steps in a row; '+await statuses());
        attempt=0; chosen=null; await a.waitForTimeout(800); i--; continue;
      }
      attempt++; await a.waitForTimeout(800);
      if (attempt >= Math.min(lastN, 6)) {
        const ab = a.locator('#statusBar ion-button', {hasText:'Abort'}); if (await ab.count()) await ab.first().click();
        logs.push('   giving up on "'+chosen+'"'); excluded.add(chosen); attempt=0; await a.waitForTimeout(800);
        if (excluded.size > 6) throw new Error('nothing works');
      }
      i--; continue;
    }
    const now = await snap();
    if (now === prevSnap) {
      logs.push('   no progress ('+(noProg+1)+' in a row): the game is unchanged');
      if (++noProg >= 5) throw new Error('no progress: the game was unchanged after '+noProg+' steps in a row; '+await statuses());
      if (FULL && chosen && chosen !== 'Pass') { avoid.add(chosen); forcePass[active] = (await game()).currentRound; logs.push('   stuck move "'+chosen+'": never again, '+active+' passes now'); }
      attempt=0; excluded.clear(); chosen=null; i--; continue;
    }
    prevSnap = now; noProg=0; chosen=null;
    attempt=0; guard=0; excluded.clear(); done++;
    if (armed) await verifyLive(a, o, before);
    await a.screenshot({path:W+'/'+prefix+i+'-'+active+'-mover.png'});
    await o.screenshot({path:W+'/'+prefix+i+'-'+other+'-other.png'});
    logs.push('   mover now "'+await status(a)+'"; other before "'+before.st+'" after "'+await status(o)+'"; other Game GETs '+before.loads+'->'+gameLoads[other]+', navs '+before.navs+'->'+navs[other]);
  }
  if (LIVE && (armed || liveChecks.length)) throw new Error('live checks not run: '+[...(armed ? [armed.n] : []), ...liveChecks].join(', '));
} catch(e){ logs.push('ERROR '+e.stack); for (const t of ['p1','p2']) await P[t].p.screenshot({path:W+'/'+prefix+'-error-'+t+'.png'}); }
logs.push('DONE '+done);
await finish(logs, browser);
