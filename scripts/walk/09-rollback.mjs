// The creator rolls the game back by one action from the game page's log ("Rollback to this action", then "Yes"):
// the game's last action must then be the one before, and the page must drop the rolled-back move without a reload.
import {chromium, open, W, APP, finish, api, gameId, gameSlug, accessToken, until} from './common.mjs';
const game = async () => (await api('api/GaiaProject/Game/' + gameId(), { token: accessToken('p1') })).json;
const logs=[]; const browser = await chromium.launch();
const {p} = await open(browser, 'p1', logs, W+'/p1-state.json');
try {
  await p.goto(APP+'/game/'+gameSlug()); await p.waitForLoadState('networkidle'); await p.locator('#statusBar').waitFor({timeout:10000});
  await p.evaluate(() => (window.__notReloaded = true));
  // the log lists the newest first; each player log with an action id has its rollback button
  const withAction = (await game()).gameLogs.toReversed().filter(l => !l.isSystem && l.actionId != null);
  const index = withAction.findIndex(l => l.actionId !== withAction[0].actionId);
  if (index < 0) throw new Error('not enough actions to roll back: '+JSON.stringify(withAction.map(l => l.actionId)));
  const target = withAction[index].actionId, last = withAction[0].message;
  // the log draws a move from its events (icons), not its message: count the moves' rollback buttons instead
  const rollbackButtons = p.getByRole('button', {name:'Rollback to this action'});
  const shown = await rollbackButtons.count();
  await rollbackButtons.nth(index).click();
  const prompt = p.getByRole('dialog', {name:'Rollback game state?'});
  await prompt.waitFor({timeout:5000});
  await p.screenshot({path:W+'/p1-rollback-prompt.png'});
  await prompt.getByRole('button', {name:'Yes'}).click();
  await prompt.waitFor({state:'hidden', timeout:10000});
  if (!await until(async () => Math.max(...(await game()).gameLogs.map(l => l.actionId ?? 0)) === target, 10000))
    throw new Error('rollback to action '+target+': the game\'s last action is still '+Math.max(...(await game()).gameLogs.map(l => l.actionId ?? 0)));
  const gone = await until(async () => (await rollbackButtons.count()) < shown, 10000);
  const notReloaded = await p.evaluate(() => window.__notReloaded === true);
  if (!gone || !notReloaded) throw new Error('after the rollback the page '+(gone ? 'reloaded' : 'still shows "'+last+'"'));
  await p.screenshot({path:W+'/p1-rollback-done.png'});
  logs.push('rolled back to action '+target+' from the page; "'+last+'" dropped without a reload');
} catch(e){ logs.push('ERROR '+e.stack); await p.screenshot({path:W+'/p1-error-rollback.png'}); }
await finish(logs, browser);
