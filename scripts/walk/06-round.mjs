import {chromium, open, W, APP, finish, api, accessToken, userId, watchRealtime, until, isAuthCookie, isGameRequest, expiredSessionCookies, checkStartingStructures, SEATS, TAGS} from './common.mjs';
import fs from 'node:fs';
const steps = +process.argv[2]; const prefix = process.argv[3] || 'r';
const prefer = (process.argv[4]||'').split(',').filter(Boolean);
// WALK_START_HEXES=<id,id,...>: in the setup, the first of these hexes among the clickable ones is clicked (each player is
// offered only hexes of its own planet type, so one list serves both), as solo.mjs aims its starting structures
const startHexes = (process.env.WALK_START_HEXES ?? '').split(',').map(h=>h.trim()).filter(Boolean);
// `examine` among the preferences (walk.mjs's WALK_PREFER=artifacts): an exploration aims at the Twilight, a full game examines
// and explores before VARIETY, and the end logs the artifacts each player took (an ERROR with WALK_EXPECT_ARTIFACT=1 when none)
const examine = prefer.includes('examine');
const SETUP = 0, ROUNDS = 1, TWILIGHT = 0;
// the new factions' starting structures are checked once per walk: by the first call (prefix "replay"), on its first read of
// the game in the rounds, before any move of round 1
let structuresChecked = prefix !== 'replay';
const gameId = fs.readFileSync(W+'/game-id.txt','utf8').trim(); let done = 0;
// WALK_EXPECT_TINKERING_DIALOG=1 (walk.mjs): once the API's game shows the Tinkeroids' tile of round 1, their player must
// already have met the dialog "Choose a tinkering tile" (LF p.13: the tile is chosen at the start of the round). Checked once, by the
// first call (prefix "replay"); tinkeringDialogs holds the tag of each player whose page showed the dialog
const expectTinkeringDialog = process.env.WALK_EXPECT_TINKERING_DIALOG === '1' && prefix === 'replay';
const tinkeringDialogs = []; let tinkeringDialogChecked = false;
const gameSlug = fs.readFileSync(W+'/game-slug.txt','utf8').trim();
// FULL=1: play until the game is over (at most `steps` steps): each player makes PER_ROUND moves a round, then passes;
// each move is the kind of VARIETY played least so far among those offered
const FULL = !!process.env.FULL, PER_ROUND = 3;
// LIVE=1: the live-update checks of the round: 2 (tab switch) once the pages are open, 1 (dropped connection) on the
// first move, 3 (Realtime unreachable) on the second, 6 (session cannot be read while offline) on the third; each logs a "live check"
// line and throws on failure, and the round fails if one of them did not run
const LIVE = !!process.env.LIVE, RT = {}, liveChecks = [1, 3, 6]; let armed = null, movedAt = 0;
// the live checks test one page against the other one's moves: two seats (walk.mjs never asks for them with more)
if (LIVE && SEATS > 2) { console.error('06-round: LIVE=1 runs with 2 seats only, not '+SEATS+' (WALK_SEATS)'); process.exit(2); }
// no 'power action' and no 'booster': their terraforming kinds force a mine that often cannot be paid, and the game then offers only an ABORT that does nothing
const VARIETY = ['upgrade','colonize','research','qic action','federation','tile','gaia project','ac - '];
const moves = {}, used = {};
const game = async () => (await api('api/GaiaProject/Game/'+gameId, {token: accessToken('p1')})).json;
const logs=[]; const browser = await chromium.launch();
if (FULL) { const push = logs.push.bind(logs); logs.push = (...l) => { fs.appendFileSync(W+'/'+prefix+'.log', l.join('\n')+'\n'); return push(...l); }; }
const P = {};
for (const tag of TAGS) { P[tag] = await open(browser, tag, logs, W+'/'+tag+'-state.json'); }
// a page's game loads: the browser no longer calls the API's Game/{id}; it refreshes the page's game query, a GET to
// the website's /_app/remote/.../getGame (whose server then calls Game/{id})
const perSeat = () => Object.fromEntries(TAGS.map(t => [t, 0]));
const gameLoads = perSeat(), navs = perSeat();
// every call of a page to the website's remote functions (the game query included): live check 2 wants none on a tab switch
const remoteCalls = perSeat();
for (const tag of TAGS) {
  const p = P[tag].p;
  p.on('request', r => { if (isGameRequest(r)) gameLoads[tag]++; if (r.url().includes('/_app/remote/')) remoteCalls[tag]++; });
  p.on('framenavigated', f => { if (f === p.mainFrame()) navs[tag]++; });
}
const status = async p => (await p.locator('#statusBar').innerText({timeout: 2000}).catch(()=> '?')).replace(/\s+/g,' ').trim();
const clickables = p => p.locator('polygon.clickable, .interactive-element.clickable').filter({visible:true});
// the game's own dialogs (the Actions sheet is not one of them: it is opened by the walk)
const DIALOGS = ['Sort power incomes', 'Convert power from Bowl 2', 'Conversions', 'Select a race', 'Choose a tinkering tile'];
const openDialog = async p => { for (const t of DIALOGS) if (await p.getByRole('dialog', {name:t, exact:true}).filter({visible:true}).count()) return t; return null; };
const actionsBtn = p => p.locator('#statusBar button', {hasText:/^\s*Actions\s*$/}).filter({visible:true});
// a command shown but not usable yet is disabled (the native attribute): never pressed, never counted
const cmdBtns = p => p.locator('#statusBar button:not([disabled])').filter({visible:true});
const primaryBtn = p => p.locator('#statusBar button[data-primary]:not([disabled])').filter({visible:true});
async function kind(p){
  if (await openDialog(p)) return 'dialog';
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
// the hex to click, by the id its clickable shape carries (data-hex-id), with the reason; null to click as usual
async function aim(a) {
  if (!startHexes.length && !examine) return null;
  const g = await game();
  const ids = await clickables(a).evaluateAll(els => els.map(e => e.getAttribute('data-hex-id')));
  if (g.currentPhase === SETUP) { const h = startHexes.find(id => ids.includes(id)); return h ? {index: ids.indexOf(h), why: 'starting hex '+h} : null; }
  if (!examine || !/^explore/i.test(chosen ?? '')) return null;
  const twilight = g.boardState.map.sectors.flatMap(s => s.hexes).find(h => h.spaceship === TWILIGHT)?.id;
  const index = twilight ? ids.indexOf(twilight) : -1;
  return index >= 0 ? {index, why: 'the Twilight '+twilight} : null;
}
// Round 1 with the Tinkeroids' tile chosen, in the game read from the API: their state's currentTinkeringTile, which every
// viewer sees (the game is read with p1's token, and the server shows p1 no other player's pending decision, so "no decision
// pending" would read true while p2 still chooses). The first time it is seen, the Tinkeroids' player must have met the
// tinkering dialog; an ERROR line otherwise. `wait` bounds the wait for the API's game to show it (0: one read); a wait that
// runs out is no check yet, and the end of the walk reports it
const TINKEROIDS = 16;
async function checkTinkeringDialog(wait) {
  let g = null;
  const chosen = async () => {
    g = await game();
    if (g.currentPhase !== ROUNDS || g.currentRound !== 1) return false;
    const t = g.players.find(pl => pl.raceId === TINKEROIDS);
    return !t || 'currentTinkeringTile' in (t.state ?? {});
  };
  if (!await until(chosen, wait)) return false;
  tinkeringDialogChecked = true;
  const tinkeroids = g.players.find(pl => pl.raceId === TINKEROIDS);
  const by = tinkeringDialogs.filter(t => userId(t) === tinkeroids?.id);
  if (!tinkeroids) logs.push('ERROR tinkering dialog: the game has no Tinkeroids (WALK_EXPECT_TINKERING_DIALOG=1)');
  else if (!by.length) logs.push('ERROR tinkering dialog: the tile of round 1 was chosen and '+tinkeroids.username+' (Tinkeroids) never met the dialog "Choose a tinkering tile" (dialogs met by '+JSON.stringify(tinkeringDialogs)+')');
  else logs.push('tinkering dialog: '+by[0]+' ('+tinkeroids.username+', Tinkeroids) chose the tile of round 1 in the dialog');
  return true;
}
const statuses = async () => (await Promise.all(TAGS.map(async t => t+'="'+await status(P[t].p)+'"'))).join(' ');
let prevSnap = null;
// check 2: tab switches fire visibilitychange, and the page calls Connect each time: nothing new may be fetched or joined
// while subscribed (no remote call at all: the old site started one more notification timer at every return to the tab);
// and Connect is really called: a channel stopped for want of a session is made again by a visibilitychange once the
// session is back (nothing else makes it again)
async function tabSwitchCheck() {
  const p = P.p1.p;
  if (!await until(() => RT.p1.subscribed > 0, 20000)) throw new Error('live check 2 (tab switch): p1 never subscribed');
  await p.waitForTimeout(2000);
  const b = {loads: gameLoads.p1, remote: remoteCalls.p1, sockets: RT.p1.sockets, joins: RT.p1.joins};
  for (let k=0;k<3;k++) { await p.evaluate(() => document.dispatchEvent(new Event('visibilitychange'))); await p.waitForTimeout(500); }
  await p.waitForTimeout(4000);
  const msg = 'live check 2 (tab switch): 3 visibilitychange on p1: game query GETs '+b.loads+'->'+gameLoads.p1+', remote calls '+b.remote+'->'+remoteCalls.p1+', Realtime sockets '+b.sockets+'->'+RT.p1.sockets+', joins '+b.joins+'->'+RT.p1.joins;
  logs.push(msg);
  if (gameLoads.p1 !== b.loads || remoteCalls.p1 !== b.remote || RT.p1.sockets !== b.sockets || RT.p1.joins !== b.joins) throw new Error(msg);
  // the session lives in the website's cookies, which the page's Supabase client reads
  const ctx = P.p1.ctx; const saved = (await ctx.cookies(APP)).filter(isAuthCookie);
  await ctx.clearCookies({name: /^sb-.+-auth-token(\.\d+)?$/});
  await RT.p1.drop(); await p.waitForTimeout(6000);
  const stopped = {joins: RT.p1.joins, subscribed: RT.p1.subscribed};
  await p.waitForTimeout(3000);
  const idle = RT.p1.joins === stopped.joins;
  await ctx.addCookies(saved);
  await p.evaluate(() => document.dispatchEvent(new Event('visibilitychange')));
  const back = await until(() => RT.p1.subscribed > stopped.subscribed, 10000);
  const msg2 = 'live check 2 (tab switch): p1 without its session cookie, socket dropped: '+(idle ? 'no join' : 'a join')+' while it lasted; cookie back, 1 visibilitychange: '+(back ? 'subscribed again' : 'not subscribed again within 10 s');
  logs.push(msg2);
  if (!idle || !back) throw new Error(msg2);
}
// before a move: check 1 closes the other player's Realtime socket, check 3 closes the mover's and blocks new ones, check 6
// takes the other player's page off the network for 40 s (Realtime, sign-in and the website's remote calls fail) with its
// session expired, so the session cannot be read (every token refresh fails; auth-js retries one for up to 30 s), then puts
// it back on
async function armLive(active, other) {
  const n = liveChecks.shift(); armed = {n, mover: active, other, loads: gameLoads[active]};
  if (n === 1) { await RT[other].drop(); logs.push('live check 1 (dropped connection): '+other+"'s Realtime socket closed under the page; "+active+' moves'); }
  else if (n === 6) { const p = P[other].p, ctx = P[other].ctx; let aborted = 0;
    await p.route('**/auth/v1/**', r => { if (r.request().url().includes('/token')) aborted++; return r.abort(); });
    await p.route('**/_app/remote/**', r => r.abort());
    const expired = expiredSessionCookies(await ctx.cookies(APP));
    await ctx.clearCookies({name: /^sb-.+-auth-token(\.\d+)?$/}); await ctx.addCookies(expired);
    RT[other].blocked = true; await RT[other].drop(); await p.waitForTimeout(40000);
    // sign-in first: a remote call goes out while the website is still off, as it would offline
    await p.unroute('**/auth/v1/**'); await p.waitForTimeout(1000); await p.unroute('**/_app/remote/**'); RT[other].blocked = false;
    logs.push('live check 6 (session cannot be read while offline): '+other+" off the network for 40 s with its session expired: "+aborted+' token refreshes failed; back on; '+active+' moves'); }
  else { RT[active].blocked = true; await RT[active].drop(); logs.push('live check 3 (Realtime unreachable): '+active+"'s Realtime socket closed, new ones blocked; "+active+' moves'); }
}
// after the move: checks 1 and 6 want it on the other player's page without a reload (6 within 30 s), check 3 on the mover's
// page, not left "Executing..."
async function verifyLive(a, o, before) {
  const {n, mover, other, loads} = armed; armed = null; const left = () => Math.max(0, movedAt + (n === 6 ? 30000 : 20000) - Date.now());
  if (n === 1 || n === 6) {
    const ok = await until(async () => { const st = await status(o); return st !== before.st && !st.includes('Executing'); }, left());
    const msg = 'live check '+(n === 1 ? '1 (dropped connection)' : '6 (session cannot be read while offline)')+': '+other+' status before "'+before.st+'" now "'+await status(o)+'", navs '+before.navs+'->'+navs[other];
    logs.push(msg); if (!ok || navs[other] !== before.navs) throw new Error(msg);
    return;
  }
  const ok = await until(async () => gameLoads[mover] > loads && !(await status(a)).includes('Executing'), left());
  const msg = 'live check 3 (Realtime unreachable): '+mover+' status now "'+await status(a)+'", game query GETs since the move '+(gameLoads[mover]-loads);
  logs.push(msg); if (!ok) throw new Error(msg);
  // the mover's page makes its channel again once Realtime answers (recovery every 10 seconds by now)
  const subs = RT[mover].subscribed; RT[mover].blocked = false;
  const back = await until(() => RT[mover].subscribed > subs, 30000);
  logs.push('live check 3 (Realtime unreachable): '+mover+(back ? ' subscribed again' : ' did not subscribe again within 30 s'));
  if (!back) throw new Error('live check 3 (Realtime unreachable): '+mover+' did not subscribe again within 30 s');
}
try {
  if (LIVE) for (const t of TAGS) RT[t] = await watchRealtime(P[t].p);
  await Promise.all(TAGS.map(t => P[t].p.goto(APP+'/game/'+gameSlug)));
  await Promise.all(TAGS.map(t => P[t].p.locator('#statusBar').waitFor({timeout:15000})));
  await P.p1.p.waitForTimeout(6000);
  prevSnap = await snap();
  for (const t of TAGS) logs.push(t+' status: '+await status(P[t].p));
  if (LIVE) await tabSwitchCheck();
  if (process.env.RELOAD) { const t = process.env.RELOAD; const p = P[t].p;
    await p.screenshot({path:W+'/'+prefix+'-'+t+'-before-reload.png'}); const st0 = await status(p);
    const navs0 = navs[t]; await p.reload(); await p.locator('#statusBar').waitFor({timeout:15000}); await p.waitForTimeout(6000);
    await p.screenshot({path:W+'/'+prefix+'-'+t+'-after-reload.png'});
    const hasSession = (await P[t].ctx.cookies(APP)).filter(c => isAuthCookie(c) && c.value).length;
    logs.push('RELOAD '+t+': navs '+navs0+'->'+navs[t]+'; status before "'+st0+'" after "'+await status(p)+'"; session cookies: '+hasSession+'; url '+p.url()); }
  for (let i=1;i<=steps;i++){
    if (FULL) { const g = await game(); if (g.ended) { logs.push('ENDED after round '+g.currentRound+': '+g.players.map(p=>p.username+' '+p.state.points).join(', ')); break; } }
    if (!structuresChecked) { const g = await game(); if (g.currentPhase === ROUNDS) { structuresChecked = true; logs.push(checkStartingStructures(g)); } }
    if (expectTinkeringDialog && !tinkeringDialogChecked) await checkTinkeringDialog(0);
    let active=null, k=null;
    for (let w=0;w<20 && !active;w++){ for (const t of TAGS) { k = await kind(P[t].p); if (k){ active=t; break; } } if(!active) await P.p1.p.waitForTimeout(500); }
    if (!active){ throw new Error('step '+i+': nobody can act; '+await statuses()); }
    // every other seat's page, each with its own snapshot from before the move; the live checks (2 seats) know the one other
    const others = TAGS.filter(t => t !== active); const a=P[active].p;
    const befores = {}; for (const t of others) befores[t] = {loads: gameLoads[t], navs: navs[t], st: await status(P[t].p)};
    const other = others[0], o = P[other].p, before = befores[other];
    logs.push('step '+i+' '+active+' ['+k+'] status "'+await status(a)+'"');
    if (LIVE && !armed && liveChecks.length) await armLive(active, other);
    if (k==='dialog'){
      const title = await openDialog(a); const dlg = a.getByRole('dialog', {name:title, exact:true});
      logs.push('   dialog "'+title+'"');
      if (title === 'Sort power incomes') {
        // every income in the order shown, then Confirm, with plain clicks that give up after 5 s: a layer lying over the
        // dialog (the old site's fault, for the player whose dialog opened second) fails the walk here
        const btns = dlg.getByRole('button').filter({hasNotText:/^\s*(Reset|Confirm)\s*$/}); const n = await btns.count();
        for (let j=0;j<n;j++){ await btns.nth(j).click({timeout:5000}); await a.waitForTimeout(200); }
        await dlg.getByRole('button', {name:'Confirm'}).click({timeout:5000});
        logs.push('   fault check (sort incomes): '+active+"'s dialog took "+n+' plain clicks and Confirm, nothing lay over it');
      } else if (title === 'Convert power from Bowl 2') {
        // the power to convert, as credits (the last conversion offered) while it can, then Confirm
        for (let j=0;j<20 && await dlg.locator('.rectangle.active').count();j++){ await dlg.locator('.rectangle.active').last().click(); await a.waitForTimeout(150); }
        await dlg.getByRole('button', {name:'Confirm'}).click();
      } else if (title === 'Select a race' || title === 'Choose a tinkering tile') {
        // a race, or the Tinkeroids' tinkering tile of the round (LF p.13): the first one offered, then Confirm
        if (title === 'Choose a tinkering tile') tinkeringDialogs.push(active);
        await dlg.locator('button[aria-pressed]').first().click(); await dlg.getByRole('button', {name:'Confirm'}).click();
      } else {
        // conversions: none; at the end of the round "Pass" ends the final conversions, otherwise Cancel
        const pass = dlg.getByRole('button', {name:'Pass', exact:true});
        if (await pass.count()) await pass.click(); else await dlg.getByRole('button', {name:'Cancel'}).click();
      }
    } else if (k==='actions'){
      await actionsBtn(a).click();
      const sheet = a.getByRole('dialog', {name:'Actions'}); await sheet.waitFor({timeout:5000});
      const items = sheet.locator('li button');
      const texts = (await items.allInnerTexts()).map(s=>s.trim());
      logs.push('   available actions: '+JSON.stringify(texts));
      let idx = -1;
      if (!FULL) for (const pr of prefer){ idx = texts.findIndex(t=>!excluded.has(t) && t.toLowerCase().includes(pr.toLowerCase())); if (idx>=0) break; }
      else { const g = await game(); const key = active+':'+g.currentRound;
        // a terraforming power action or round booster forces a mine, and the game offers no conversion then: without its 2 credits and 1 ore the player is stuck
        const own = g.players.find(p=>p.id===g.activePlayer.id).state.resources, poor = own.credits < 6 || own.ores < 6;
        const passing = forcePass[active]===g.currentRound;
        if ((moves[key]??0) < PER_ROUND && guard < 4 && !passing) {
          const order = [...(examine ? ['examine','explore'] : []), ...[...VARIETY].sort((x,y)=>(used[x]??0)-(used[y]??0))].filter(pr=>!(poor && (pr==='power action' || pr==='booster')));
          for (const pr of order){ idx = texts.findIndex(t=>!excluded.has(t) && !avoid.has(t) && t.toLowerCase().includes(pr)); if (idx>=0) { used[pr]=(used[pr]??0)+1; break; } }
          if (idx>=0) moves[key]=(moves[key]??0)+1;
        } }
      if (idx<0) idx = texts.findIndex(t=>t==='Pass');
      if (idx<0) idx = 0;
      chosen = texts[idx];
      logs.push('   choosing: '+texts[idx]);
      await items.nth(idx).click(); await sheet.waitFor({state:'hidden', timeout:5000}); await a.waitForTimeout(1200);
      await a.screenshot({path:W+'/'+prefix+i+'-'+active+'-chose-action.png'});
      if (++guard>(FULL?12:8)) throw new Error('stuck choosing actions'); i--; continue;
    } else if (k==='click'){
      const n = await clickables(a).count(); lastN = n;
      // an aimed click on the first attempt only: a refused one is followed by the usual ones
      const target = attempt === 0 ? await aim(a) : null; const index = target ? target.index : attempt % n;
      await clickables(a).nth(index).click({force:true}); await a.waitForTimeout(800);
      logs.push('   clicked #'+index+' of '+n+(target ? ' ('+target.why+')' : '')+' -> "'+await status(a)+'"');
      const conf = primaryBtn(a).filter({hasNotText:/^\s*Actions\s*$/});
      // a choice between commands before the confirmation (what to upgrade to, the satellites' Done)
      const choice = cmdBtns(a).filter({hasNotText:/^\s*(cancel|abort|reset)\s*$/i});
      if (FULL && !await conf.count() && await choice.count()) { logs.push('   choosing: '+(await choice.first().innerText()).trim()); await choice.first().click(); await a.waitForTimeout(800); }
      if (await conf.count()) { logs.push('   pressing primary: '+(await conf.first().innerText()).trim()); await conf.first().click(); }
      else { if (++guard>8) throw new Error('stuck after click'); i--; continue; }
    } else if (k==='commands'){
      const texts = (await cmdBtns(a).allInnerTexts()).map(s=>s.trim());
      logs.push('   commands: '+JSON.stringify(texts));
      let idx = -1; for (const pr of prefer){ idx = texts.findIndex(t=>t.toLowerCase().includes(pr.toLowerCase())); if (idx>=0) break; }
      if (idx<0) { const primary = await cmdBtns(a).evaluateAll(els => els.map(e => e.hasAttribute('data-primary'))); idx = primary.lastIndexOf(true); }
      if (idx<0) idx = texts.length-1;
      logs.push('   pressing: '+texts[idx]);
      await cmdBtns(a).nth(idx).click();
    }
    movedAt = Date.now(); await a.waitForTimeout(3500);
    if (/do not have|cannot|not allowed|invalid/i.test(await status(a))) {
      logs.push('   rejected: "'+await status(a)+'" -> Cancel, try another');
      const c = a.locator('#statusBar button:not([disabled])', {hasText:'Cancel'}).filter({visible:true}); if (await c.count()) await c.first().click();
      if (FULL) {
        await a.waitForTimeout(800);
        const ab = a.locator('#statusBar button:not([disabled])', {hasText:'Abort'}).filter({visible:true}); if (await ab.count()) await ab.first().click();
        logs.push('   refused move "'+chosen+'": never again, '+active+' passes now');
        if (chosen) avoid.add(chosen); forcePass[active] = (await game()).currentRound;
        // a refused pass counts too: 5 refusals or unchanged steps in a row end the walk
        if (++noProg >= 5) throw new Error('no progress: '+noProg+' refused or unchanged steps in a row; '+await statuses());
        attempt=0; chosen=null; await a.waitForTimeout(800); i--; continue;
      }
      attempt++; await a.waitForTimeout(800);
      if (attempt >= Math.min(lastN, 6)) {
        const ab = a.locator('#statusBar button:not([disabled])', {hasText:'Abort'}).filter({visible:true}); if (await ab.count()) await ab.first().click();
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
    logs.push('   mover now "'+await status(a)+'"');
    // each other seat's page shows the move without a reload: it did not navigate, and within 20 s its status changed or it
    // fetched the game again; a miss is an ERROR line naming the seat and the step
    for (const t of others) {
      const b = befores[t], op = P[t].p;
      const shown = await until(async () => (await status(op)) !== b.st || gameLoads[t] > b.loads, 20000);
      const seen = t+' before "'+b.st+'" after "'+await status(op)+'"; game query GETs '+b.loads+'->'+gameLoads[t]+', navs '+b.navs+'->'+navs[t];
      if (!shown || navs[t] !== b.navs) logs.push('ERROR step '+i+': '+t+"'s page did not show "+active+"'s move without a reload: "+seen);
      else logs.push('   other '+seen);
      await op.screenshot({path:W+'/'+prefix+i+'-'+t+'-other.png'});
    }
  }
  // the last step may have been the setup's last move: the rounds then begin after the loop
  if (!structuresChecked) { const g = await game(); if (g.currentPhase === ROUNDS) { structuresChecked = true; logs.push(checkStartingStructures(g)); } else logs.push('starting structures: not checked, the rounds did not begin'); }
  // the last step may have been the choice itself: the API gets 10 s to show round 1's tile; a walk whose steps ended before
  // it never checked the dialog, which WALK_EXPECT_TINKERING_DIALOG=1 does not let pass
  if (expectTinkeringDialog && !tinkeringDialogChecked && !(await checkTinkeringDialog(10000)))
    logs.push('ERROR tinkering dialog: not checked, the steps ended before the tile of round 1 was chosen (STEPS allows more)');
  if (LIVE && (armed || liveChecks.length)) throw new Error('live checks not run: '+[...(armed ? [armed.n] : []), ...liveChecks].join(', '));
} catch(e){ logs.push('ERROR '+e.stack); for (const t of TAGS) await P[t].p.screenshot({path:W+'/'+prefix+'-error-'+t+'.png'}); }
if (examine) {
  try {
    const g = await game(); const taken = tag => g.players.find(pl => pl.id === userId(tag))?.state?.artifacts?.length ?? 0;
    const counts = TAGS.map(taken);
    logs.push('artifacts: '+TAGS.map((t, j) => t+' '+counts[j]).join(', '));
    if (process.env.WALK_EXPECT_ARTIFACT === '1' && counts.every(c => c === 0)) logs.push('ERROR no player took an artifact (WALK_EXPECT_ARTIFACT=1)');
  } catch(e){ logs.push('ERROR reading the artifacts taken: '+e.stack); }
}
logs.push('DONE '+done);
await finish(logs, browser);
