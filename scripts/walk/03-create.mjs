import {chromium, open, W, APP, finish} from './common.mjs';
import fs from 'node:fs';
const other = process.argv[2]; const gameName = process.argv[3];
const logs=[]; const browser = await chromium.launch();
const {ctx,p} = await open(browser, 'p1', logs, W+'/p1-state.json');
try {
  await p.goto(APP+'/#/games'); await p.waitForTimeout(2500);
  await p.screenshot({path:W+'/p1-07-games.png'});
  await p.locator('ion-fab-button').click(); await p.waitForTimeout(1000);
  await p.getByText('Search Player', {exact:false}).first().click(); await p.waitForTimeout(1200);
  await p.locator('ion-searchbar input').fill(other.slice(0,5)); await p.waitForTimeout(2500);
  await p.screenshot({path:W+'/p1-08-search.png'});
  await p.locator('ion-modal ion-item', {hasText: other}).click(); await p.waitForTimeout(800);
  await p.locator('ion-modal ion-button', {hasText: 'Done'}).click(); await p.waitForTimeout(1000);
  const gn = p.locator('ion-item', {hasText:'Game Name'}).locator('input');
  await gn.fill(gameName); await gn.press('Tab');
  await p.locator('ion-item', {hasText: 'Random'}).first().locator('ion-radio').click();
  await p.waitForTimeout(500);
  await p.screenshot({path:W+'/p1-09-new-game-form.png'});
  await p.locator('ion-footer ion-button', {hasText:'Start'}).click();
  await p.waitForTimeout(5000);
  logs.push('URL after start: '+p.url());
  await p.screenshot({path:W+'/p1-10-game-created.png'});
  const id = p.url().split('/game/')[1]||'';
  if (!id) throw new Error('no game page after Start: '+p.url());
  fs.writeFileSync(W+'/game-id.txt', id);
} catch(e){ logs.push('ERROR '+e.stack); await p.screenshot({path:W+'/p1-error.png'}); }
await finish(logs, browser);
