// Player 1 signs out from the menu; the menu then shows the anonymous entry.
import {chromium, open, W, APP, finish} from './common.mjs';
const tag = 'p1';
const logs=[]; const browser = await chromium.launch();
const {ctx,p} = await open(browser, tag, logs, W+'/'+tag+'-state.json');
try {
  await p.goto(APP+'/#/profile'); await p.waitForTimeout(2500);
  await p.locator('ion-menu-button').filter({visible:true}).first().click(); await p.waitForTimeout(1000);
  await p.screenshot({path:W+'/'+tag+'-16-menu-before-signout.png'});
  await p.locator('ion-menu ion-footer ion-button').click(); await p.waitForTimeout(2000);
  await p.locator('ion-menu-button').filter({visible:true}).first().click(); await p.waitForTimeout(1000);
  await p.getByText('Login to use all the features').waitFor({state:'visible', timeout:10000});
  await p.screenshot({path:W+'/'+tag+'-17-menu-after-signout.png'});
} catch(e){ logs.push('ERROR '+e.stack); await p.screenshot({path:W+'/'+tag+'-error.png'}); }
await finish(logs, browser);
