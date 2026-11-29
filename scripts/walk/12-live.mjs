// Live-update checks that need pages of their own: 4 (a deleted game sends its page to /not-found), 5 (no join
// without a signed-in session) and 7 (no join after the page is left by the website's router). Each logs a
// "live check" line and throws on failure. Player 2 ends signed out.
import {chromium, open, W, APP, finish, api, accessToken, userId, gameId, gameSlug, watchRealtime, until} from './common.mjs';
const logs=[]; const browser = await chromium.launch();

// 4: a game made for this check is deleted through the API while its page is open, and the page's socket dropped
async function deletedGame() {
  const command = {playerIds: [userId('p2')], options: {factionSelectionMode: 1, turnOrderSelectionMode: 0, auction: false,
    rotateSectorsInSetup: false, mapShape: 1, startingVPs: 10, gameName: 'Live check '+Date.now().toString(36)}};
  const created = await api('api/GaiaProject/CreateGame', {token: accessToken('p1'), method: 'POST', body: command});
  const id = created.json?.id, slug = created.json?.slug;
  if (typeof id !== 'string' || !/^[0-9a-f]{24}$/.test(id) || typeof slug !== 'string') throw new Error('live check 4 (deleted game): CreateGame answered '+JSON.stringify(created));
  let deleted = false;
  try {
    const {p} = await open(browser, 'p1', logs, W+'/p1-state.json');
    const rt = await watchRealtime(p);
    await p.goto(APP+'/game/'+slug);
    if (!await until(() => rt.subscribed > 0, 20000)) throw new Error('live check 4 (deleted game): the page never subscribed');
    const del = await api('api/GaiaProject/DeleteGame/'+id, {token: accessToken('p1'), method: 'DELETE'});
    deleted = del.status === 204;
    if (!deleted) throw new Error('live check 4 (deleted game): DeleteGame answered '+JSON.stringify(del));
    await rt.drop();
    const ok = await until(() => p.url().endsWith('/not-found'), 20000);
    const msg = 'live check 4 (deleted game): game '+id+' deleted, socket dropped; page now at '+p.url();
    logs.push(msg);
    if (!ok) { await p.screenshot({path: W+'/live-error-deleted-game.png'}); throw new Error(msg); }
  } finally {
    if (!deleted) await api('api/GaiaProject/DeleteGame/'+id, {token: accessToken('p1'), method: 'DELETE'}).catch(() => {});
  }
}

// 5a: a signed-out browser opens the walk's game
async function signedOutVisitor() {
  const {p} = await open(browser, 'anon', logs);
  const rt = await watchRealtime(p);
  await p.goto(APP+'/game/'+gameSlug()); await p.waitForTimeout(30000);
  const msg = 'live check 5a (signed out): a signed-out browser on the game sent '+rt.joins+' joins in 30 s';
  logs.push(msg);
  if (rt.joins) throw new Error(msg);
}

// 5b: a subscribed player signs out from the menu (as 11-signout.mjs does; the website then goes home) and comes back to
// the game page with the browser's Back, then the socket is dropped
async function signsOut() {
  const {p} = await open(browser, 'p2', logs, W+'/p2-state.json');
  const rt = await watchRealtime(p);
  await p.goto(APP+'/game/'+gameSlug());
  if (!await until(() => rt.subscribed > 0, 20000)) throw new Error('live check 5b (signed out): p2 never subscribed');
  const joins = rt.joins;
  // a decision dialog of the game (income sorting, conversions) may be open over the page: close it to reach the menu
  if (await p.getByRole('dialog').isVisible()) { await p.keyboard.press('Escape'); await p.getByRole('dialog').waitFor({state:'hidden', timeout:5000}); }
  await p.getByRole('button', {name:'Open the menu'}).click();
  await p.getByRole('button', {name:'Sign out'}).filter({visible:true}).click();
  await p.getByText('Welcome to Gaia Project Online!').waitFor({timeout:10000});
  await p.getByRole('link', {name:'Sign in', exact:true}).filter({visible:true}).waitFor({timeout:10000});
  await p.goBack(); await p.waitForURL(/\/game\//); await p.locator('#statusBar').waitFor({timeout:10000});
  await rt.drop(); await p.waitForTimeout(30000);
  const msg = 'live check 5b (signed out): p2 signed out, back on the game page, socket dropped: '+(rt.joins - joins)+' joins in the next 30 s';
  logs.push(msg);
  if (rt.joins !== joins) { await p.screenshot({path: W+'/live-error-signed-out.png'}); throw new Error(msg); }
}

// 7: the game page is left while the tab fires visibilitychange (Connect) and Realtime answers slowly, so leaving the
// channel takes a while: nothing may join the game's topic again
async function leftPage() {
  const topic = 'realtime:game:'+gameId();
  const {p} = await open(browser, 'p1', logs, W+'/p1-state.json');
  const rt = await watchRealtime(p);
  await p.goto(APP+'/game/'+gameSlug());
  if (!await until(() => rt.subscribed > 0, 20000)) throw new Error('live check 7 (page left): p1 never subscribed');
  await p.waitForTimeout(1000);
  rt.delay = 1000;
  const joins = rt.topics[topic];
  // a link to the home page, followed by the website's router (no page load), as the menu's links are
  await p.evaluate(() => { const a = document.createElement('a'); a.href = '/'; document.body.append(a); a.click(); let k = 0; const t = setInterval(() => { document.dispatchEvent(new Event('visibilitychange')); if (++k >= 30) clearInterval(t); }, 100); });
  await p.waitForTimeout(15000);
  const left = !p.url().includes('/game/');
  const msg = 'live check 7 (page left): game page left while firing visibilitychange, Realtime answers 1 s late: '+(rt.topics[topic] - joins)+' joins for '+topic+' in the next 15 s; page now at '+p.url();
  logs.push(msg);
  if (!left || rt.topics[topic] !== joins) { await p.screenshot({path: W+'/live-error-page-left.png'}); throw new Error(msg); }
}

try {
  await deletedGame();
  const failed = (await Promise.allSettled([signedOutVisitor(), signsOut(), leftPage()])).find(r => r.status === 'rejected');
  if (failed) throw failed.reason;
} catch(e){ logs.push('ERROR '+e.stack); }
await finish(logs, browser);
