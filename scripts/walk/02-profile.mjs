import {chromium, open, W, APP, finish} from './common.mjs';
const tag = process.argv[2]; const username = process.argv[3];
const logs=[]; const browser = await chromium.launch();
const {ctx,p} = await open(browser, tag, logs, W+'/'+tag+'-state.json');
try {
  await p.goto(APP+'/profile'); await p.waitForLoadState('networkidle');
  await p.getByLabel('Choose your username').fill(username);
  await p.getByLabel('Your first name').fill('Walk');
  await p.getByRole('button', {name:'Save'}).click();
  await p.getByText('Profile updated!').waitFor({timeout:10000});
  await p.screenshot({path:W+'/'+tag+'-04-profile-saved.png'});
  await p.reload(); await p.waitForLoadState('networkidle');
  logs.push('URL after reload: '+p.url());
  const saved = await p.getByLabel('Choose your username').inputValue();
  if (saved !== username) throw new Error('username after reload is "'+saved+'", expected "'+username+'"');
  await p.screenshot({path:W+'/'+tag+'-05-profile-after-reload.png'});
  await p.goto(APP+'/'); await p.waitForLoadState('networkidle');
  await p.screenshot({path:W+'/'+tag+'-06-home.png'});
  await ctx.storageState({path: W+'/'+tag+'-state.json'});
} catch(e){ logs.push('ERROR '+e.stack); await p.screenshot({path:W+'/'+tag+'-error.png'}); }
await finish(logs, browser);
