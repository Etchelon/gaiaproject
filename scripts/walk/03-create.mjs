import {chromium, open, W, APP, finish} from './common.mjs';
import fs from 'node:fs';
const other = process.argv[2]; const gameName = process.argv[3];
const logs=[]; const browser = await chromium.launch();
const {ctx,p} = await open(browser, 'p1', logs, W+'/p1-state.json');
try {
  await p.goto(APP+'/games'); await p.waitForLoadState('networkidle');
  await p.screenshot({path:W+'/p1-07-games.png'});
  await p.getByRole('link', {name:'New game'}).click(); await p.waitForURL(APP+'/new-game'); await p.waitForLoadState('networkidle');
  await p.getByRole('button', {name:'Search Player'}).click();
  await p.getByLabel('Search players').fill(other.slice(0,5));
  const found = p.getByRole('button', {name: other, exact: true});
  await found.waitFor({timeout:10000});
  await p.screenshot({path:W+'/p1-08-search.png'});
  await found.click();
  await p.getByRole('button', {name:'Done'}).click();
  await p.getByPlaceholder('Choose a game name (required)').fill(gameName);
  await p.getByRole('radio', {name:'Random'}).click();
  await p.screenshot({path:W+'/p1-09-new-game-form.png'});
  await p.getByRole('button', {name:'Start'}).click();
  await p.waitForURL(/\/game\/[0-9a-f]+$/, {timeout:15000});
  await p.getByRole('heading', {name: gameName}).waitFor({timeout:10000});
  logs.push('URL after start: '+p.url());
  await p.screenshot({path:W+'/p1-10-game-created.png'});
  const id = p.url().split('/game/')[1]||'';
  if (!id) throw new Error('no game page after Start: '+p.url());
  fs.writeFileSync(W+'/game-id.txt', id);
} catch(e){ logs.push('ERROR '+e.stack); await p.screenshot({path:W+'/p1-error.png'}); }
await finish(logs, browser);
