import {chromium, open, W, APP, finish} from './common.mjs';
const tag = process.argv[2]||'p2'; const gameName = process.argv[3];
const logs=[]; const browser = await chromium.launch();
const {p} = await open(browser, tag, logs, W+'/'+tag+'-state.json');
try {
  await p.goto(APP+'/'); await p.waitForLoadState('networkidle');
  await p.screenshot({path:W+'/'+tag+'-11-home-with-game.png'});
  await p.goto(APP+'/games'); await p.waitForLoadState('networkidle');
  await p.screenshot({path:W+'/'+tag+'-12-games-list.png'});
  const items = p.getByRole('link').filter({has: p.getByRole('heading', {name: gameName, exact: true})});
  if (!await items.count()) throw new Error('game "'+gameName+'" not in the games list');
  logs.push('games listed: '+await items.count()+' '+JSON.stringify((await items.allInnerTexts()).map(s=>s.replace(/\s+/g,' '))));
  // the card of a Lost Fleet game (WALK_EXPANSION=lost-fleet) carries the mark, a base game's does not
  const lostFleet = process.env.WALK_EXPANSION === 'lost-fleet';
  if ((await items.first().innerText()).includes('· Lost Fleet') !== lostFleet) throw new Error('the card of "'+gameName+'" '+(lostFleet ? 'lacks' : 'has')+' the mark "· Lost Fleet"');
  await items.first().click(); await p.waitForURL(/\/game\/[a-z0-9-]+-[0-9]{6}$/, {timeout:10000});
  await p.locator('#statusBar').waitFor({timeout:10000});
  logs.push('URL after click: '+p.url()+' status: '+(await p.locator('#statusBar').innerText().catch(()=>'?')).replace(/\s+/g,' '));
  await p.screenshot({path:W+'/'+tag+'-13-opened-from-list.png'});
} catch(e){ logs.push('ERROR '+e.stack); }
await finish(logs, browser);
