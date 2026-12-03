import {chromium, latestLink, open, W, APP, finish} from './common.mjs';
const tag = process.argv[2]; const email = process.argv[3];
const logs=[]; const browser = await chromium.launch();
const {ctx,p} = await open(browser, tag, logs);
try {
  await p.goto(APP+'/login'); await p.waitForLoadState('networkidle');
  await p.screenshot({path:W+'/'+tag+'-01-login.png'});
  const since = new Date(Date.now()-1000);
  await p.getByLabel('Your email').fill(email);
  await p.getByRole('button', {name:'Send me a sign-in link'}).click();
  await p.getByText('Check your inbox for the sign-in link.').waitFor({timeout:10000});
  await p.screenshot({path:W+'/'+tag+'-02-link-sent.png'});
  const link = await latestLink(email, since, APP); logs.push('LINK '+link);
  // the link carries a token_hash: it signs in whichever browser opens it (here the one that asked); a first login lands on /profile
  await p.goto(link); await p.waitForURL(APP+'/profile', {timeout:10000}); await p.waitForLoadState('networkidle');
  logs.push('URL after link: '+p.url());
  await p.screenshot({path:W+'/'+tag+'-03-after-link.png'});
  await ctx.storageState({path: W+'/'+tag+'-state.json'});
} catch(e){ logs.push('ERROR '+e.stack); await p.screenshot({path:W+'/'+tag+'-error.png'}); }
await finish(logs, browser);
