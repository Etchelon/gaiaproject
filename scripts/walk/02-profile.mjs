import {chromium, open, W, APP, finish} from './common.mjs';
const tag = process.argv[2]; const username = process.argv[3];
const logs=[]; const browser = await chromium.launch();
const {ctx,p} = await open(browser, tag, logs, W+'/'+tag+'-state.json');
try {
  await p.goto(APP+'/#/profile'); await p.waitForTimeout(2500);
  const u = p.locator('ion-item', {hasText: 'Choose your username'}).locator('input');
  await u.fill(username); await u.press('Tab');
  await p.locator('ion-first-name, ion-item', {hasText:'Your first name'}).locator('input').fill('Walk');
  await p.locator('ion-item', {hasText:'Your first name'}).locator('input').press('Tab');
  await p.waitForTimeout(300);
  await p.locator('ion-footer ion-button', {hasText:'Save'}).click();
  await p.waitForTimeout(1500);
  await p.screenshot({path:W+'/'+tag+'-04-profile-saved.png'});
  await p.reload(); await p.waitForTimeout(3000);
  logs.push('URL after reload: '+p.url());
  await p.screenshot({path:W+'/'+tag+'-05-profile-after-reload.png'});
  await p.goto(APP+'/#/'); await p.waitForTimeout(2500);
  await p.screenshot({path:W+'/'+tag+'-06-home.png'});
  await ctx.storageState({path: W+'/'+tag+'-state.json'});
} catch(e){ logs.push('ERROR '+e.stack); await p.screenshot({path:W+'/'+tag+'-error.png'}); }
await finish(logs, browser);
