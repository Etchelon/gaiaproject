// Player 1 signs out from the menu; the menu then shows the anonymous entry.
import {chromium, open, W, APP, finish, isAuthCookie} from './common.mjs';
const tag = 'p1';
const logs=[]; const browser = await chromium.launch();
const {ctx,p} = await open(browser, tag, logs, W+'/'+tag+'-state.json');
try {
  await p.goto(APP+'/profile'); await p.waitForLoadState('networkidle');
  await p.getByRole('button', {name:'Open the menu'}).click();
  const signOut = p.getByRole('button', {name:'Sign out'}).filter({visible:true});
  await signOut.waitFor({timeout:5000});
  await p.screenshot({path:W+'/'+tag+'-16-menu-before-signout.png'});
  await signOut.click(); await p.getByText('Welcome to Gaia Project Online!').waitFor({timeout:10000});
  await p.getByRole('button', {name:'Open the menu'}).click();
  await p.getByText('Login to use all the features').filter({visible:true}).waitFor({timeout:10000});
  await p.screenshot({path:W+'/'+tag+'-17-menu-after-signout.png'});
  if ((await ctx.cookies(APP)).some(c => isAuthCookie(c) && c.value)) throw new Error('the session cookie is still there after sign-out');
} catch(e){ logs.push('ERROR '+e.stack); await p.screenshot({path:W+'/'+tag+'-error.png'}); }
await finish(logs, browser);
