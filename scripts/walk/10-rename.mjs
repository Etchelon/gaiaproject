// Player 2 changes the first name on the profile page and saves; a reload shows it.
import {chromium, open, W, APP, finish} from './common.mjs';
const tag = 'p2'; const first = 'Walker';
const logs=[]; const browser = await chromium.launch();
const {ctx,p} = await open(browser, tag, logs, W+'/'+tag+'-state.json');
try {
  await p.goto(APP+'/#/profile'); await p.waitForTimeout(2500);
  const input = p.locator('ion-item', {hasText:'Your first name'}).locator('input');
  await input.fill(first); await input.press('Tab'); await p.waitForTimeout(300);
  await p.locator('ion-footer ion-button', {hasText:'Save'}).click();
  await p.locator('ion-toast', {hasText:'Profile updated!'}).waitFor({timeout:10000});
  await p.screenshot({path:W+'/'+tag+'-14-rename-saved.png'});
  await p.reload(); await p.waitForTimeout(3000);
  const value = await p.locator('ion-item', {hasText:'Your first name'}).locator('input').inputValue();
  if (value !== first) throw new Error('first name after reload is "'+value+'", expected "'+first+'"');
  await p.screenshot({path:W+'/'+tag+'-15-rename-after-reload.png'});
} catch(e){ logs.push('ERROR '+e.stack); await p.screenshot({path:W+'/'+tag+'-error.png'}); }
await finish(logs, browser);
