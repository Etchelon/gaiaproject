import {chromium, open, W, APP, finish} from './common.mjs';
const tag = process.argv[2]||'p2'; const gameName = process.argv[3];
const logs=[]; const browser = await chromium.launch();
const {p} = await open(browser, tag, logs, W+'/'+tag+'-state.json');
try {
  await p.goto(APP+'/#/'); await p.waitForTimeout(3000);
  await p.screenshot({path:W+'/'+tag+'-11-home-with-game.png'});
  await p.goto(APP+'/#/games'); await p.waitForTimeout(3000);
  await p.screenshot({path:W+'/'+tag+'-12-games-list.png'});
  const items = p.locator('ion-item', {hasText: gameName});
  if (!await items.count()) throw new Error('game "'+gameName+'" not in the games list');
  logs.push('games listed: '+await items.count()+' '+JSON.stringify(await items.allInnerTexts()));
  await items.first().click(); await p.waitForTimeout(5000);
  logs.push('URL after click: '+p.url()+' status: '+(await p.locator('#statusBar').innerText().catch(()=>'?')).replace(/\s+/g,' '));
  await p.screenshot({path:W+'/'+tag+'-13-opened-from-list.png'});
} catch(e){ logs.push('ERROR '+e.stack); }
await finish(logs, browser);
