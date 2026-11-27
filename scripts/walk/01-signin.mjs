import {chromium, latestLink, open, W, APP, finish} from './common.mjs';
import fs from 'node:fs';
const tag = process.argv[2]; const email = process.argv[3]; const username = process.argv[4];
const logs=[]; const browser = await chromium.launch();
const {ctx,p} = await open(browser, tag, logs);
try {
  await p.goto(APP+'/#/login'); await p.waitForTimeout(1500);
  await p.screenshot({path:W+'/'+tag+'-01-login.png'});
  const since = new Date(Date.now()-1000);
  await p.locator('ion-input input').fill(email);
  await p.getByText('Send me a sign-in link').click();
  await p.waitForTimeout(1500);
  await p.screenshot({path:W+'/'+tag+'-02-link-sent.png'});
  const link = await latestLink(email, since); logs.push('LINK '+link);
  await p.goto(link); await p.waitForTimeout(4000);
  logs.push('URL after link: '+p.url());
  await p.screenshot({path:W+'/'+tag+'-03-after-link.png'});
  await ctx.storageState({path: W+'/'+tag+'-state.json'});
} catch(e){ logs.push('ERROR '+e.stack); await p.screenshot({path:W+'/'+tag+'-error.png'}); }
await finish(logs, browser);
