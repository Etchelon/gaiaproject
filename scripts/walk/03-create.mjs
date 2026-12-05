import {chromium, open, W, APP, finish, api, accessToken, userId, checkShipPieces, checkBoardPieces, checkBoardPiecesOnPage, checkArtifacts, checkArtifactsOnPage, checkTiles, checkTilePicturesOnPage, checkFactions, checkFactionsOnPage, checkMapOnPage, SEATS, TAGS} from './common.mjs';
import fs from 'node:fs';
// 03-create.mjs <the other players' names, one per seat after p1's> <game name>
const others = process.argv.slice(2, -1); const gameName = process.argv.at(-1);
if (others.length !== SEATS - 1) { console.error('03-create: '+(SEATS - 1)+' other players named for '+SEATS+' seats (WALK_SEATS), not '+others.length); process.exit(2); }
// WALK_EXPANSION=lost-fleet: a Lost Fleet game. WALK_SETUP=<a JSON file holding a setup>: the game is created by the API
// with that setup (factions and tiles as named) instead of by the form.
const lostFleet = process.env.WALK_EXPANSION === 'lost-fleet';
const setup = process.env.WALK_SETUP ? JSON.parse(fs.readFileSync(process.env.WALK_SETUP, 'utf8')) : null;
const logs=[]; const browser = await chromium.launch();
const {ctx,p} = await open(browser, 'p1', logs, W+'/p1-state.json');
async function byForm() {
  await p.goto(APP+'/games'); await p.waitForLoadState('networkidle');
  await p.screenshot({path:W+'/p1-07-games.png'});
  await p.getByRole('link', {name:'New game'}).click(); await p.waitForURL(APP+'/new-game'); await p.waitForLoadState('networkidle');
  // each other player in turn: the search is cleared once one is added, and offers no one already added
  for (const other of others) {
    await p.getByLabel('Search players').fill(other.slice(0,5));
    const found = p.getByRole('button', {name: other, exact: true});
    await found.waitFor({timeout:10000});
    await p.screenshot({path:W+'/p1-08-search.png'});
    await found.click();
  }
  await p.getByLabel('Game name').fill(gameName);
  if (lostFleet) await p.getByRole('radio', {name:'The Lost Fleet'}).click();
  await p.getByRole('radio', {name:'Random'}).click();
  await p.screenshot({path:W+'/p1-09-new-game-form.png'});
  await p.getByRole('button', {name:'Launch game'}).click();
}
async function byApi() {
  const options = {factionSelectionMode: 0, turnOrderSelectionMode: 0, auction: false, rotateSectorsInSetup: false, mapShape: 1, startingVPs: 10, gameName, ...(lostFleet ? {expansion: 1} : {})};
  const made = await api('api/GaiaProject/CreateGame', {token: accessToken('p1'), method: 'POST', body: {playerIds: TAGS.slice(1).map(userId), options, setup}});
  if (made.status !== 200 || !made.json?.slug) throw new Error('CreateGame with a setup answered '+JSON.stringify(made));
  logs.push('created with the setup of '+process.env.WALK_SETUP);
  await p.goto(APP+'/game/'+made.json.slug);
}
try {
  if (setup) await byApi(); else await byForm();
  await p.waitForURL(/\/game\/[a-z0-9-]+-[0-9]{6}$/, {timeout:15000});
  await p.getByRole('heading', {name: gameName}).waitFor({timeout:10000});
  logs.push('URL after start: '+p.url());
  await p.screenshot({path:W+'/p1-10-game-created.png'});
  const slug = p.url().split('/game/')[1]||'';
  if (!slug) throw new Error('no game page after Launch game: '+p.url());
  const bySlug = await api('api/GaiaProject/GameBySlug/'+slug, {token: accessToken('p1')});
  if (bySlug.status !== 200 || !bySlug.json?.id) throw new Error('GameBySlug/'+slug+' answered '+JSON.stringify(bySlug));
  fs.writeFileSync(W+'/game-id.txt', bySlug.json.id);
  fs.writeFileSync(W+'/game-slug.txt', slug);
  // the game read back is the one asked for: its expansion (no key for a base game), the dictated faction of each seat
  const game = bySlug.json;
  if (lostFleet ? game.expansion !== 1 : 'expansion' in game) throw new Error('the game read back has expansion '+JSON.stringify(game.expansion)+(lostFleet ? ', not 1' : ': a base game has none'));
  // every seat asked for (WALK_SEATS), the creator's included
  if (game.players?.length !== SEATS) throw new Error('the game read back has '+game.players?.length+' players, not the '+SEATS+' seats asked for (WALK_SEATS)');
  if (setup?.factions) {
    const seats = TAGS.map(userId);
    const races = seats.map((id) => game.players.find((pl) => pl.id === id)?.raceId);
    if (races.some((r, i) => r !== setup.factions[i])) throw new Error('the players have the factions '+JSON.stringify(races)+', not the dictated '+JSON.stringify(setup.factions));
  }
  // the ships' tech tiles and federation tokens, as the setup laid them (a base game has no ships)
  logs.push('ships read back: '+checkShipPieces(game, lostFleet, setup));
  // the Twilight's artifacts, as the setup laid them (a base game has no ships, a game without the Twilight no artifact)
  logs.push('artifacts read back: '+checkArtifacts(game, lostFleet, setup));
  // the scoring board extension with its tile and the Economy tile's side, as the setup laid them (a base game has neither)
  logs.push('boards read back: '+checkBoardPieces(game, lostFleet, setup));
  // the boosters and the round, final and advanced tiles, as the setup laid them (a base game holds none of the Lost Fleet's)
  logs.push('tiles read back: '+checkTiles(game, lostFleet, setup));
  // the base factions' changes of the Lost Fleet (the Ivits, the Bescods, the Lantids, the Gleens) and the new factions'
  // starting values and three-step planet types, before any income is paid
  logs.push(checkFactions(game, lostFleet));
  // the page marks a Lost Fleet game beside its title, and nothing else
  const marked = await p.getByText('Lost Fleet', {exact: true}).count() > 0;
  if (marked !== lostFleet) throw new Error(lostFleet ? 'the game page does not show "Lost Fleet"' : 'the page of a base game shows "Lost Fleet"');
  // a Lost Fleet game covers the research board's Q.I.C. actions (the board lists none) with the colonization overlay,
  // which the page draws on the map's minimap of the board; a base game keeps its three
  const qics = game.boardState.researchBoard.qicActions.length;
  if (qics !== (lostFleet ? 0 : 3)) throw new Error('the research board read back has '+qics+' Q.I.C. actions, not '+(lostFleet ? 0 : 3));
  const overlay = p.locator('[data-colonization-overlay]');
  // wait for what each game draws: the overlay of a Lost Fleet game, the research board's own tracks in a base game (not
  // the minimap's frame around the board), so that a base game's count of 0 is not taken before the board is drawn
  if (lostFleet) await overlay.first().waitFor({state: 'attached', timeout: 10000}).catch(() => {});
  else await p.locator('.research-board > .tracks').first().waitFor({state: 'attached', timeout: 10000});
  const overlays = await overlay.count();
  if ((overlays > 0) !== lostFleet) throw new Error(lostFleet ? 'the page of a Lost Fleet game has no colonization overlay' : 'the page of a base game has a colonization overlay');
  logs.push('game read back: expansion '+JSON.stringify(game.expansion)+', races '+JSON.stringify(game.players.map((pl) => pl.raceId))+', page mark '+marked+', Q.I.C. actions '+qics+', overlays '+overlays);
  // the same two pieces on their tabs, the Research Board and the Scoring Board (a miss is an ERROR line)
  logs.push(await checkBoardPiecesOnPage(p, game, lostFleet));
  // the same artifacts on the tab "Ships" (a base game has no such tab)
  if (lostFleet) logs.push(await checkArtifactsOnPage(p, game, lostFleet));
  // the tiles' pictures on the tabs Map, Research Board and Scoring Board: loaded, the revised ones in a Lost Fleet game
  logs.push(await checkTilePicturesOnPage(p, game, lostFleet));
  // the Gleens' or the Space Giants' action on their Exploration board (tab "Ships") and the Lantids' tile in their player
  // area; neither in a base game; each new faction's original board and three-step types in its player area
  logs.push(...(await checkFactionsOnPage(p, game, lostFleet)));
  // the board itself on the tab "Map": every hex of the API's map drawn once, inside the map, none on another, every tile's
  // picture loaded (a miss is an ERROR line)
  logs.push(await checkMapOnPage(p, game));
} catch(e){ logs.push('ERROR '+e.stack); await p.screenshot({path:W+'/p1-error.png'}); }
await finish(logs, browser);
