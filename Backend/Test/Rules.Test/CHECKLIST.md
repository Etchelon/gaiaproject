# Rule checklist

One table per rulebook chapter. Status is `tested`, `known-bug`, `not-implemented` or `todo` (a working status only). The guard test `ChecklistAndTestsAgree` ties this file to the `Rule` traits of the test methods.

Sources: `RB p.N` is the rulebook (English, October 2017), `FAQ "..."` the Errata and FAQ v1.0 (14 November 2017), cited by the opening words of a question or as `Errata, p.N` for the erratum to a rulebook page; the FAQ wins where it corrects the rulebook. `game option` and `README` mark the app's variants. Every rule is in our own words.

## Setup

| Id | Rule | Source | Status |
|----|------|--------|--------|
| SETUP-01 | With 4 players the board is made of all 10 sector tiles, with sectors 05, 06 and 07 on their solid side | RB p.4; RB p.19 | tested |
| SETUP-02 | With 2 players the board is made of sectors 01 to 07 only, with sectors 05, 06 and 07 on their outlined side | RB p.4; RB p.19 | tested |
| SETUP-03 | The first-game board for 2 players has the fixed layout shown in the rulebook | RB p.4 | not-implemented |
| SETUP-04 | The first-game board for 3 or 4 players has the fixed layout shown in the rulebook | RB p.4 | not-implemented |
| SETUP-05 | The variable board places the sector tiles at random, each in any rotation, in the same overall shape as the basic board for the player count | RB p.19 | tested |
| SETUP-06 | On an assembled board two planets of the same type are never directly adjacent | RB p.19 | tested |
| SETUP-07 | The nine standard tech tile types are dealt one per tech space of the research board: six under the research areas and three in the lower row | RB p.4 | tested |
| SETUP-08 | Every player can take any standard tech tile type, each type once per player | RB p.13 | tested |
| SETUP-09 | Six of the 15 advanced tech tiles are dealt at random, one above each research area between levels 4 and 5; the others are out of the game | RB p.4 | tested |
| SETUP-10 | One federation token, never the Gleens' one, is drawn at random and placed on level 5 of Terraforming | RB p.4 | tested |
| SETUP-11 | The remaining federation tokens form the supply, three of each type minus the one on Terraforming | RB p.2; RB p.4 | tested |
| SETUP-12 | Six of the 10 round scoring tiles are drawn at random, one for each round | RB p.5 | tested |
| SETUP-13 | Two of the 6 final scoring tiles are drawn at random | RB p.5 | tested |
| SETUP-14 | As many round boosters as players plus three are drawn at random; the others are out of the game | RB p.5 | tested |
| SETUP-15 | Factions are chosen one player at a time, starting with the first player and going on in turn order | RB p.6; RB p.19 | tested |
| SETUP-16 | A faction cannot be chosen when it, or the other faction printed on the same faction board, is already in the game | RB p.2; RB p.6; RB p.19 | tested |
| SETUP-17 | Every player starts with 10 VP | RB p.6 | tested |
| SETUP-18 | Every player starts at level 0 of all six research areas | RB p.6 | tested |
| SETUP-19 | A player whose faction board shows level 1 of a research area starts one level up in that area | RB p.6 | tested |
| SETUP-20 | A starting level 1 that carries a one-time bonus (ore, Q.I.C., a Gaiaformer) gives that bonus at setup | RB p.6 | tested |
| SETUP-21 | A starting level 1 of Economy or Science gives no resources at setup: those levels are income only | RB p.6 | tested |
| SETUP-22 | Every player starts with the ore, knowledge and credits printed on their faction board | RB p.6 | tested |
| SETUP-23 | Every player starts with the Q.I.C. printed below their faction name, if any | RB p.6 | tested |
| SETUP-24 | Every player starts with the number of power tokens printed in each power area of their faction board | RB p.6 | tested |
| SETUP-25 | The three Gaiaformers start set aside: none is available until a research level grants it | RB p.6; RB p.12 | tested |
| SETUP-26 | Starting from the first player in turn order, each player places one mine on a planet of their home type | RB p.19 | tested |
| SETUP-27 | Then, starting from the last player in reverse turn order, each player places a second mine on a different planet of their home type | RB p.19 | tested |
| SETUP-28 | Starting mines cost nothing and are taken from the left of the faction board, like built mines | RB p.19 | tested |
| SETUP-29 | Mines placed during setup give the other players no power offer | RB p.19 | tested |
| SETUP-30 | On the first-game board the starting mines go on the planets the rulebook shows for the player count | RB p.7 | not-implemented |
| SETUP-31 | Starting from the last player in reverse turn order, each player chooses one of the round boosters | RB p.7 | tested |
| SETUP-32 | The round boosters nobody chose at setup stay available for the first round | RB p.7 | tested |
| SETUP-33 | In a 2-player game a neutral player is placed on each final scoring track, on the space printed on that tile | RB p.7 | tested |
| SETUP-34 | The first player of round 1 is the player who chose the first faction | RB p.4; RB p.6 | tested |
| SETUP-35 | With 3 or 4 players there is no neutral player | RB p.7 | tested |

## Rounds and turns

| Id | Rule | Source | Status |
|----|------|--------|--------|
| TURN-01 | The game lasts six rounds | RB p.10 | tested |
| TURN-02 | Each round runs four phases in order: income, Gaia, actions, clean-up | RB p.10 | tested |
| TURN-03 | In the action phase the first player takes the first turn, then the others follow in turn order | RB p.10 | tested |
| TURN-04 | A turn is exactly one action (or passing), plus any free actions before or after it | RB p.10; RB p.16 | tested |
| TURN-05 | Free actions alone do not end a turn: the player must still take an action or pass | RB p.16 | tested |
| TURN-06 | The same action may be taken in several turns of a round, except passing, which happens once per round | RB p.10 | tested |
| TURN-07 | Turns go round until every player has passed; a player who passed takes no more turns that round | RB p.10; RB p.16 | tested |
| TURN-08 | The action phase ends when the last player passes | RB p.10 | tested |
| TURN-09 | The first player to pass in a round is the first player of the next round | RB p.16 | tested |
| TURN-10 | The turn order of the next round is the order in which the players passed | RB p.19 variable turn order (the app always uses it) | tested |
| TURN-11 | At clean-up the action tokens leave all power, Q.I.C. and special action spaces, so those actions can be taken again | RB p.17 | tested |
| TURN-12 | At clean-up the round boosters taken at passing become the boosters held for the next round | RB p.16; RB p.17 | tested |
| TURN-13 | At clean-up the round scoring tile of the round ends its effect | RB p.17 | tested |
| TURN-14 | After the action phase of round 6 there is no clean-up: the game ends and final scoring follows | RB p.17; RB p.18 | tested |
| TURN-15 | A player may end the turn together with a mine, an upgrade or the Lost Planet, taking no free action after it: the next player plays at once | RB p.10; RB p.16 | tested |
| TURN-16 | When the action that ends the turn gives power offers, the next turn starts once every offer is answered | RB p.17 | tested |
| TURN-17 | An upgrade to a research lab or an academy cannot end the turn before its tech tile is taken | RB p.13 | tested |
| INCOME-01 | Income is gained at the start of every round, the first included | RB p.10 | tested |
| INCOME-02 | Income comes from the faction board, the round booster held, the tech tiles owned and the research levels reached | RB p.10 | tested |
| INCOME-03 | Every faction board gives its printed base income each round | RB p.10 | tested |
| INCOME-04 | Each mine taken off the faction board uncovers the income printed under it, gained each round | RB p.7; RB p.10 | tested |
| INCOME-05 | Each trading station taken off the faction board uncovers the credit income printed under it | RB p.10; RB p.13 | tested |
| INCOME-06 | Each research lab taken off the faction board uncovers the knowledge income printed under it | RB p.10; RB p.13 | tested |
| INCOME-07 | The planetary institute taken off the faction board uncovers its printed income of power and a power token | RB p.10; RB p.20 | tested |
| INCOME-08 | The academy chosen for income gives 2 knowledge every round | RB p.13 | tested |
| INCOME-09 | A structure put back on the faction board by an upgrade covers its income space again | RB p.13 | tested |
| INCOME-10 | Ore and knowledge never go above 15 and credits never above 30: any gain beyond is lost | RB p.10 | tested |
| INCOME-11 | The player chooses the order in which income sources that charge power and that gain power tokens are applied | RB p.10 | tested |
| INCOME-12 | The income of one source is taken all at once, before the next source | RB p.10 | tested |
| GAIAPHASE-01 | In the Gaia phase every power token in a Gaia area moves to area I | RB p.10 | tested |
| GAIAPHASE-02 | In the Gaia phase a Gaiaformer on a Transdim planet turns that planet into a Gaia planet | RB p.10 | tested |
| GAIAPHASE-03 | The Gaiaformer stays on the new Gaia planet until its owner builds a mine there | RB p.10; RB p.12 | tested |
| GAIAPHASE-04 | A Gaia planet made by a Gaia project counts as a Gaia planet for every rule, like a printed one | RB p.10 | tested |
| GAIAPHASE-05 | A Gaia project started in round 6 is never completed | RB p.12 | tested |
| ACT-PASS-01 | Passing ends the player's turns for the rest of the round | RB p.16 | tested |
| ACT-PASS-02 | On passing the player takes one of the available round boosters, including one another player returned this round | RB p.16 | tested |
| ACT-PASS-03 | On passing the player returns the booster held, which becomes available to the players who pass later | RB p.16 | tested |
| ACT-PASS-04 | A player cannot take back the booster they are returning | RB p.16 | tested |
| ACT-PASS-05 | In round 6 passing returns the booster held and takes no new one | RB p.16 | tested |
| ACT-PASS-06 | The pass effect of the booster being returned triggers on passing, in round 6 too | RB p.16; RB p.23 | tested |
| ACT-PASS-07 | The pass effect of every advanced tech tile owned triggers each time the player passes | RB p.16; RB p.24 | tested |

## Power

| Id | Rule | Source | Status |
|----|------|--------|--------|
| POWER-01 | Charging one power moves a token from area I to area II when area I has one | RB p.9 | tested |
| POWER-02 | Charging one power moves a token from area II to area III when area I is empty | RB p.9 | tested |
| POWER-03 | Charging with areas I and II both empty does nothing: the rest of the charge is lost | RB p.9 | tested |
| POWER-04 | Only tokens in area III can be spent; spending moves them to area I | RB p.9 | tested |
| POWER-05 | Gaining power tokens puts new tokens from the supply in area I | RB p.9 | tested |
| POWER-06 | Discarding power removes tokens from any power areas except the Gaia area, unless an effect says otherwise | RB p.9 | tested |
| POWER-07 | Tokens in the Gaia area can be neither charged nor spent until the Gaia phase moves them | RB p.9; RB p.10 | tested |
| POWER-08 | When a player builds a mine or upgrades a structure, every other player with a structure within 2 spaces of it gets a power offer | RB p.17 | tested |
| POWER-09 | The offer equals the highest power value among that player's structures within 2 spaces; several structures do not add up | RB p.17 | tested |
| POWER-10 | The power values used by offers are 1 for a mine, 2 for a trading station or research lab, 3 for a planetary institute or academy | RB p.14; RB p.17 | tested |
| POWER-11 | Accepting an offer costs one VP less than the power charged (1/2/3/4 power cost 0/1/2/3 VP) | RB p.17 | tested |
| POWER-12 | An offer can be declined at no cost | RB p.17 | tested |
| POWER-13 | An offer is accepted in full or declined: a player cannot pay fewer VP to charge less | RB p.17 | tested |
| POWER-14 | When the power cycle cannot absorb the whole offer, the player charges only what fits and pays VP for that amount | RB p.17 | tested |
| POWER-15 | When the player has too few VP for the whole offer, they may charge as much as their VP pay for | RB p.17 | tested |
| POWER-16 | Offers are answered in turn order starting from the player after the one who built | RB p.17 | tested |
| POWER-17 | A player who has passed still gets and may accept power offers | RB p.17 | tested |
| POWER-18 | Only power charged through an offer costs VP; every other charge is free | RB p.17 | tested |
| POWER-19 | Forming a federation, building satellites or starting a Gaia project gives no power offer | RB p.17 | tested |
| FREE-01 | Free actions can be taken any number of times during one's own turn, before or after the action | RB p.16 | tested |
| FREE-02 | Free actions can be taken before passing but not after | RB p.16 | tested |
| FREE-03 | Free actions cannot be taken outside one's own turn: during another player's turn, while answering a power offer, or in another phase | RB p.16 | tested |
| FREE-04 | Burning power: discard one token from area II to move another token from area II to area III | RB p.16 | tested |
| FREE-05 | Burning power is allowed while area I still has tokens | RB p.16 | tested |
| FREE-06 | Burning power needs at least two tokens in area II | RB p.16 | tested |
| FREE-07 | Spend 4 power to gain 1 Q.I.C. | RB p.16 | tested |
| FREE-08 | Spend 3 power to gain 1 ore | RB p.16 | tested |
| FREE-09 | Spend 1 Q.I.C. to gain 1 ore | RB p.16 | tested |
| FREE-10 | Spend 4 power to gain 1 knowledge | RB p.16 | tested |
| FREE-11 | Spend 1 power to gain 1 credit | RB p.16 | tested |
| FREE-12 | Spend 1 knowledge to gain 1 credit | RB p.16 | tested |
| FREE-13 | Spend 1 ore to gain 1 credit | RB p.16 | tested |
| FREE-14 | Spend 1 ore to gain 1 power token in area I | RB p.16 | tested |
| FREE-15 | Power spent on a conversion comes from area III and goes to area I | RB p.9; RB p.16 | tested |
| FREE-16 | A free action is refused when the player lacks what it spends | RB p.16 | tested |
| FREE-17 | The exchanges of a faction's planetary institute or faction board are refused to the other factions | RB p.20; RB p.21 | tested |

## Construction

| Id | Rule | Source | Status |
|----|------|--------|--------|
| ACT-MINE-01 | A mine on a planet of the home type costs 1 ore and 2 credits | RB p.11 | tested |
| ACT-MINE-02 | At Terraforming level 0, each terraforming step costs 3 ore, on top of the mine's own cost | RB p.11-12; RB p.22 | tested |
| ACT-MINE-03 | A mine needs the planet to be within range of an own structure | RB p.11 | tested |
| ACT-MINE-04 | A mine needs at least one mine left on the faction board | RB p.11 | tested |
| ACT-MINE-05 | A player has 8 mines in all | RB p.3 | tested |
| ACT-MINE-06 | The mine built is the leftmost one left on the faction board | RB p.11 | tested |
| ACT-MINE-07 | A mine can only go on an empty planet, one with no structure on it | RB p.11 | tested |
| ACT-MINE-08 | A mine cannot go on a Transdim planet | RB p.11 | tested |
| ACT-MINE-09 | A mine on a Gaia planet with no Gaiaformer costs 1 Q.I.C. on top of the mine's cost, whatever the home type | RB p.11 | tested |
| ACT-MINE-10 | Range is the shortest path, in spaces, from any planet the player has colonized; the path may cross other planets | RB p.11 | tested |
| ACT-MINE-11 | An own satellite is not a starting point for range; a space station is, even on a space holding satellites | RB p.11 | tested |
| ACT-MINE-12 | A planet closer than the player's range is in range | RB p.11 | tested |
| ACT-MINE-13 | Each Q.I.C. spent when building a mine adds 2 to the range | RB p.11 | tested |
| ACT-MINE-14 | Any number of Q.I.C. can be spent on range in one mine action | RB p.11 | tested |
| ACT-MINE-15 | Each colored planet type needs 1, 2 or 3 terraforming steps, by how far it is from the home type on the terraforming wheel | RB p.12 | tested |
| ACT-MINE-16 | At Terraforming level 1, each terraforming step costs 3 ore | RB p.12; RB p.22 | tested |
| ACT-MINE-17 | At Terraforming level 2, each terraforming step costs 2 ore | RB p.12; RB p.22 | tested |
| ACT-MINE-18 | At Terraforming level 3, 4 or 5, each terraforming step costs 1 ore | RB p.12; RB p.22 | tested |
| ACT-MINE-19 | A mine action is paid in full at once or refused: no partial terraforming | RB p.11 | tested |
| ACT-MINE-20 | Free terraforming steps from an action reduce the steps to pay; further steps needed are paid in ore | RB p.12 | tested |
| ACT-MINE-21 | Only the owner of the Gaiaformer on a Gaia planet can build a mine there | RB p.11 | tested |
| ACT-MINE-22 | A Gaia planet carrying the player's own Gaiaformer is accessible to that player whatever the distance | RB p.11 | tested |
| ACT-MINE-23 | A mine on a Gaia planet carrying the player's own Gaiaformer costs no Q.I.C. | RB p.11 | tested |
| ACT-MINE-24 | After a mine is built on a Gaia planet carrying a Gaiaformer, the Gaiaformer goes back to the faction board | RB p.11; RB p.12 | tested |
| ACT-UPGRADE-01 | Upgrading a mine to a trading station costs 6 credits and 2 ore | RB p.13 | tested |
| ACT-UPGRADE-02 | Upgrading a mine to a trading station costs 3 credits and 2 ore when an opponent's structure is within 2 spaces of the mine | RB p.13 | tested |
| ACT-UPGRADE-03 | The player's own structures nearby do not lower the trading station's cost | RB p.13 | tested |
| ACT-UPGRADE-04 | Upgrading a trading station to a planetary institute costs 6 credits and 4 ore | RB p.13 | tested |
| ACT-UPGRADE-05 | Upgrading a trading station to a research lab costs 5 credits and 3 ore | RB p.13 | tested |
| ACT-UPGRADE-06 | Upgrading a research lab to an academy costs 6 credits and 6 ore | RB p.13 | tested |
| ACT-UPGRADE-07 | One upgrade action moves a structure up exactly one step | RB p.13 | tested |
| ACT-UPGRADE-08 | A mine upgrades only to a trading station, and a trading station only to a planetary institute or a research lab | RB p.13 | tested |
| ACT-UPGRADE-09 | An academy can only come from a research lab | RB p.13 | tested |
| ACT-UPGRADE-10 | A player has 4 trading stations, 3 research labs, 2 academies and 1 planetary institute; an upgrade needs one left on the faction board | RB p.3; RB p.6 | tested |
| ACT-UPGRADE-11 | The new structure is taken from the left of its row on the faction board | RB p.13 | tested |
| ACT-UPGRADE-12 | The replaced structure goes back on its row of the faction board, from the right | RB p.13 | tested |
| ACT-UPGRADE-13 | Upgrading to a research lab gives one tech tile at once | RB p.13 | tested |
| ACT-UPGRADE-14 | Upgrading to an academy gives one tech tile at once | RB p.13 | tested |
| ACT-UPGRADE-15 | Upgrading to an academy, the player chooses which of the two academies to take: the knowledge one or the Q.I.C. one | RB p.13 | tested |
| ACT-UPGRADE-16 | The Q.I.C. academy gives a special action: gain 1 Q.I.C., once per round | RB p.13; RB p.16 | tested |
| ACT-UPGRADE-17 | Upgrading to the planetary institute unlocks the faction's planetary institute ability or action | RB p.13; RB p.20 | tested |
| ACT-UPGRADE-18 | An upgrade gives power offers to the neighbours, like a mine | RB p.17 | tested |
| ACT-UPGRADE-19 | An upgrade replaces one of the player's own structures: a planet without one cannot be upgraded | RB p.13 | tested |

## Gaia projects

| Id | Rule | Source | Status |
|----|------|--------|--------|
| ACT-GAIA-01 | A Gaia project needs an available Gaiaformer on the faction board | RB p.12 | tested |
| ACT-GAIA-02 | A Gaia project needs a Transdim planet with no Gaiaformer on it | RB p.12 | tested |
| ACT-GAIA-03 | The Transdim planet must be in range, by the same rules as a mine, Q.I.C. range boosts included | RB p.12 | tested |
| ACT-GAIA-04 | A Gaia project cannot be started at Gaia Project level 0 | RB p.22 | tested |
| ACT-GAIA-05 | At Gaia Project level 1 a Gaia project moves 6 power tokens to the Gaia area | RB p.22; FAQ "Errata, p.12" | tested |
| ACT-GAIA-06 | At Gaia Project level 2 a Gaia project moves 6 power tokens to the Gaia area | RB p.22; FAQ "Errata, p.12" | tested |
| ACT-GAIA-07 | At Gaia Project level 3 a Gaia project moves 4 power tokens to the Gaia area | RB p.22; FAQ "Errata, p.12" | tested |
| ACT-GAIA-08 | At Gaia Project level 4 or 5 a Gaia project moves 3 power tokens to the Gaia area | RB p.22; FAQ "Errata, p.12" | tested |
| ACT-GAIA-09 | The tokens for a Gaia project may come from any mix of areas I, II and III: they are moved, not spent | FAQ "Errata, p.12" | tested |
| ACT-GAIA-10 | The cost is the same for every Gaiaformer, whenever it was gained | RB p.12; FAQ "Errata, p.12" | tested |
| ACT-GAIA-11 | Starting a Gaia project puts a Gaiaformer on the Transdim planet | RB p.12 | tested |
| ACT-GAIA-12 | A planet carrying a Gaiaformer is not colonized: it is not a starting point for range | RB p.12 | tested |
| ACT-GAIA-13 | A Gaiaformer left on a Gaia planet cannot start another Gaia project until a mine is built there | RB p.12 | tested |
| ACT-GAIA-14 | A player has at most 3 Gaiaformers | RB p.3; RB p.12 | tested |

## Research

| Id | Rule | Source | Status |
|----|------|--------|--------|
| ACT-RESEARCH-01 | Spending 4 knowledge advances one level in a research area of the player's choice | RB p.15 | tested |
| ACT-RESEARCH-02 | Advancing in a research area is refused with fewer than 4 knowledge | RB p.15 | tested |
| ACT-RESEARCH-03 | No research area goes beyond level 5 | RB p.15; RB p.22 | tested |
| ACT-RESEARCH-04 | Reaching a level with a one-time bonus gives that bonus at once | RB p.15; RB p.22 | tested |
| ACT-RESEARCH-05 | Only the level the token stands on has effect; lower levels no longer count | RB p.15; RB p.22 | tested |
| ACT-RESEARCH-06 | Advancing to level 5 also needs a federation token flipped from its green side to its gray side | RB p.15 | tested |
| ACT-RESEARCH-07 | Advancing to level 5 is refused when no own federation token is green side up | RB p.15 | tested |
| ACT-RESEARCH-08 | Only one player can reach level 5 of each research area | RB p.15 | tested |
| ACT-RESEARCH-09 | Advancing from level 2 to level 3 in any area charges 3 power, whatever caused the advance (tech tile included) | FAQ "Errata, p.15" | tested |
| RESEARCH-01 | Terraforming level 1: gain 2 ore at once | RB p.22 | tested |
| RESEARCH-02 | Terraforming level 4: gain 2 ore at once | RB p.22 | tested |
| RESEARCH-03 | Terraforming level 5: gain the federation token placed there, with its rewards | RB p.22 | tested |
| RESEARCH-04 | Gaining the Terraforming level 5 federation token counts as forming a federation | RB p.22 | tested |
| RESEARCH-05 | Navigation level 0: basic range 1 | RB p.11; RB p.22 | tested |
| RESEARCH-06 | Navigation level 1: basic range 1, and gain 1 Q.I.C. at once | RB p.11; RB p.22 | tested |
| RESEARCH-07 | Navigation level 2: basic range 2 | RB p.11; RB p.22 | tested |
| RESEARCH-08 | Navigation level 3: basic range 2, and gain 1 Q.I.C. at once | RB p.11; RB p.22 | tested |
| RESEARCH-09 | Navigation level 4: basic range 3 | RB p.11; RB p.22 | tested |
| RESEARCH-10 | Navigation level 5: basic range 4 | RB p.11; RB p.22 | tested |
| RESEARCH-11 | Navigation level 5: the player places the Lost Planet at once on an accessible space with no planet, satellite or space station | RB p.22 | tested |
| RESEARCH-12 | The Lost Planet is placed within range by the same rules as a mine | RB p.22 | tested |
| RESEARCH-13 | Placing the Lost Planet counts as a mine action: it scores like a mine and gives the neighbours power offers | RB p.22 | tested |
| RESEARCH-14 | The Lost Planet is colonized by the player who placed it and counts as a planet with a mine, of its own planet type | RB p.22 | tested |
| RESEARCH-15 | The mine on the Lost Planet cannot be upgraded | RB p.22 | tested |
| RESEARCH-16 | Artificial Intelligence level 1: gain 1 Q.I.C. at once | RB p.22 | tested |
| RESEARCH-17 | Artificial Intelligence level 2: gain 1 Q.I.C. at once | RB p.22 | tested |
| RESEARCH-18 | Artificial Intelligence level 3: gain 2 Q.I.C. at once | RB p.22 | tested |
| RESEARCH-19 | Artificial Intelligence level 4: gain 2 Q.I.C. at once | RB p.22 | tested |
| RESEARCH-20 | Artificial Intelligence level 5: gain 4 Q.I.C. at once | RB p.22 | tested |
| RESEARCH-21 | Gaia Project level 1: gain a Gaiaformer at once | RB p.12; RB p.22 | tested |
| RESEARCH-22 | Gaia Project level 2: gain 3 power tokens at once | RB p.22 | tested |
| RESEARCH-23 | Gaia Project level 3: gain a Gaiaformer at once | RB p.12; RB p.22 | tested |
| RESEARCH-24 | Gaia Project level 4: gain a Gaiaformer at once | RB p.12; RB p.22 | tested |
| RESEARCH-25 | Gaia Project level 5: gain 4 VP plus 1 VP for each Gaia planet with an own structure on it at once (Gaiaformers do not count) | RB p.22 | tested |
| RESEARCH-26 | Economy level 1: each income phase, gain 2 credits and charge 1 power | RB p.22 | tested |
| RESEARCH-27 | Economy level 2: each income phase, gain 1 ore and 2 credits and charge 2 power | RB p.22 | tested |
| RESEARCH-28 | Economy level 3: each income phase, gain 1 ore and 3 credits and charge 3 power | RB p.22 | tested |
| RESEARCH-29 | Economy level 4: each income phase, gain 2 ore and 4 credits and charge 4 power | RB p.22 | tested |
| RESEARCH-30 | Economy level 5: gain 3 ore and 6 credits and charge 6 power at once, and no more Economy income afterwards | RB p.22 | tested |
| RESEARCH-31 | Science level 1: each income phase, gain 1 knowledge | RB p.22 | tested |
| RESEARCH-32 | Science level 2: each income phase, gain 2 knowledge | RB p.22 | tested |
| RESEARCH-33 | Science level 3: each income phase, gain 3 knowledge | RB p.22 | tested |
| RESEARCH-34 | Science level 4: each income phase, gain 4 knowledge | RB p.22 | tested |
| RESEARCH-35 | Science level 5: gain 9 knowledge at once, and no more Science income afterwards | RB p.22 | tested |

## Power and Q.I.C. actions

| Id | Rule | Source | Status |
|----|------|--------|--------|
| ACT-POWERQIC-01 | Each power and Q.I.C. action can be taken by only one player per round | RB p.15; RB p.23 | tested |
| ACT-POWERQIC-02 | A power action is paid by spending power from area III; a Q.I.C. action by spending Q.I.C. | RB p.15 | tested |
| ACT-POWERQIC-03 | Spend 7 power: gain 3 knowledge | RB p.23 | tested |
| ACT-POWERQIC-04 | Spend 5 power: build a mine with 2 free terraforming steps | RB p.23 | tested |
| ACT-POWERQIC-05 | Spend 4 power: gain 2 ore | RB p.23 | tested |
| ACT-POWERQIC-06 | Spend 4 power: gain 7 credits | RB p.23 | tested |
| ACT-POWERQIC-07 | Spend 4 power: gain 2 knowledge | RB p.23 | tested |
| ACT-POWERQIC-08 | Spend 3 power: build a mine with 1 free terraforming step | RB p.23 | tested |
| ACT-POWERQIC-09 | Spend 3 power: gain 2 power tokens | RB p.23 | tested |
| ACT-POWERQIC-10 | The mine of a terraforming action follows every mine rule: range, the mine's cost of 1 ore and 2 credits | RB p.23 | tested |
| ACT-POWERQIC-11 | A free terraforming step the planet does not need is lost | RB p.23 | tested |
| ACT-POWERQIC-12 | Extra terraforming steps beyond the free ones can be paid in ore in the same action | RB p.23 | tested |
| ACT-POWERQIC-13 | A terraforming action cannot be combined with another action | RB p.23 | tested |
| ACT-POWERQIC-14 | Spend 4 Q.I.C.: gain a standard or advanced tech tile, by the normal tech tile rules | RB p.23 | tested |
| ACT-POWERQIC-15 | Spend 3 Q.I.C.: gain again the VP and resources of one of the player's own federation tokens | RB p.23 | tested |
| ACT-POWERQIC-16 | Scoring a federation token again does not flip it back to green and gives no new token | RB p.23 | tested |
| ACT-POWERQIC-17 | Scoring a federation token again does not count as gaining a federation token | RB p.23 | tested |
| ACT-POWERQIC-18 | Scoring a federation token again is refused to a player with no federation token | RB p.23 | tested |
| ACT-POWERQIC-19 | Spend 2 Q.I.C.: gain 3 VP plus 1 VP for each planet type colonized | RB p.23 | tested |
| ACT-POWERQIC-20 | For planet types, Gaia planets and the Lost Planet each count as their own type; Gaiaformers on Gaia or Transdim planets count for nothing | RB p.23; RB p.24 | tested |
| ACT-POWERQIC-21 | A player short of power in area III for a power action may burn power first to make up the cost | RB p.16; RB p.23 | tested |
| ACT-POWERQIC-22 | The mine of a terraforming action (a power action or booster 4's special action) cannot go on a Gaia planet, printed or made by a Gaia project: a Gaia planet takes no terraforming. The printed rulebook does not forbid it; this row deliberately follows the owner's ruling over it | RB p.11; RB p.23; owner ruling 2026-12-03 | tested |

## Special actions

| Id | Rule | Source | Status |
|----|------|--------|--------|
| ACT-SPECIAL-01 | A special action costs nothing and only the owner of the faction board, tech tile or booster carrying it can take it | RB p.16 | tested |
| ACT-SPECIAL-02 | Each special action space can be used once per round | RB p.16 | tested |
| ACT-SPECIAL-03 | A special action cannot be combined with another special, power or Q.I.C. action | RB p.16 | tested |
| ACT-SPECIAL-04 | A special action is the turn's action | RB p.10; RB p.16 | tested |
| ACT-SPECIAL-05 | A special action of the planetary institute or an academy is available only once that structure is built | RB p.13; RB p.16 | tested |

## Technology tiles

| Id | Rule | Source | Status |
|----|------|--------|--------|
| TILE-STD-01 | A player can take any standard tech tile except one they already own | RB p.13 | tested |
| TILE-STD-02 | No player can own two of the same standard tech tile, even when one is covered | RB p.13 | tested |
| TILE-STD-03 | Taking one of the six standard tiles under a research area advances one level in that area only | RB p.13 | tested |
| TILE-STD-04 | Taking a standard tile under an area the player cannot advance in gives the tile without an advance | RB p.13 | tested |
| TILE-STD-05 | Taking one of the three standard tiles of the lower row advances one level in an area of the player's choice | RB p.13 | tested |
| TILE-STD-06 | Standard tile: gain 1 ore and 1 Q.I.C. at once | RB p.2; RB p.13 | tested |
| TILE-STD-07 | Standard tile: gain 1 knowledge for each planet type colonized, at once | RB p.2; RB p.24 | tested |
| TILE-STD-08 | Standard tile: gain 7 VP at once | RB p.2; RB p.5 | tested |
| TILE-STD-09 | Standard tile: each income phase, gain 1 ore and charge 1 power | RB p.2; RB p.10 | tested |
| TILE-STD-10 | Standard tile: each income phase, gain 1 knowledge and 1 credit | RB p.24 | tested |
| TILE-STD-11 | Standard tile: each income phase, gain 4 credits | RB p.2; RB p.5 | tested |
| TILE-STD-12 | Standard tile: gain 3 VP each time a mine is built on a Gaia planet | RB p.8; RB p.24 | tested |
| TILE-STD-13 | Standard tile: the power value of the planetary institute and the academies becomes 4 | RB p.24 | tested |
| TILE-STD-14 | Standard tile: special action, charge 4 power, once per round | RB p.2; RB p.5 | tested |
| TILE-STD-15 | Gaining a tech tile, the player may decline the advance it allows, for example to keep a federation token green side up rather than reach level 5 | RB p.13; RB p.15 | tested |
| TILE-ADV-01 | An advanced tech tile can be taken instead of a standard one | RB p.13 | tested |
| TILE-ADV-02 | An advanced tile needs the player's token at level 4 or 5 of the area under that tile | RB p.13 | tested |
| TILE-ADV-03 | An advanced tile needs a federation token green side up, which is flipped to its gray side | RB p.13 | tested |
| TILE-ADV-04 | An advanced tile needs an uncovered standard tile of the player, which it covers | RB p.13 | tested |
| TILE-ADV-05 | A covered standard tile has no effect any more | RB p.13 | tested |
| TILE-ADV-06 | An advanced tile can never be covered or replaced by another advanced tile | RB p.13 | tested |
| TILE-ADV-07 | Taking an advanced tile advances one level in an area of the player's choice | RB p.13 | tested |
| TILE-ADV-08 | Advanced tiles are not refilled: each one can be taken once per game | RB p.13 | tested |
| TILE-ADV-09 | Covering the standard tile that sets planetary institute and academies to power value 4 brings their value back to 3, without changing federations already formed | RB p.24 | tested |
| TILE-ADV-10 | Advanced tile: when passing, gain 3 VP for each federation token owned | RB p.2; RB p.24 | tested |
| TILE-ADV-11 | Advanced tile: gain 2 VP each time the player advances in a research area | RB p.2; RB p.24 | tested |
| TILE-ADV-12 | Advanced tile: special action, gain 1 Q.I.C. and 5 credits, once per round | RB p.2; RB p.24 | tested |
| TILE-ADV-13 | Advanced tile: gain 2 VP for each mine on the board, at once | RB p.2 | tested |
| TILE-ADV-14 | Advanced tile: when passing, gain 3 VP for each research lab | RB p.2 | tested |
| TILE-ADV-15 | Advanced tile: gain 1 ore for each sector with at least one planet colonized, at once | RB p.2; RB p.24 | tested |
| TILE-ADV-16 | Advanced tile: when passing, gain 1 VP for each planet type colonized | RB p.2; RB p.24 | tested |
| TILE-ADV-17 | Advanced tile: gain 2 VP for each Gaia planet colonized, at once | RB p.2; RB p.24 | tested |
| TILE-ADV-18 | Advanced tile: gain 4 VP for each trading station, at once | RB p.2 | tested |
| TILE-ADV-19 | Advanced tile: gain 2 VP for each sector with at least one planet colonized, at once | RB p.2; RB p.24 | tested |
| TILE-ADV-20 | Advanced tile: special action, gain 3 ore, once per round | RB p.2 | tested |
| TILE-ADV-21 | Advanced tile: gain 5 VP for each federation token owned, at once | RB p.2; RB p.24 | tested |
| TILE-ADV-22 | Advanced tile: special action, gain 3 knowledge, once per round | RB p.2 | tested |
| TILE-ADV-23 | Advanced tile: gain 3 VP each time a mine is built | RB p.2 | tested |
| TILE-ADV-24 | Advanced tile: gain 3 VP each time a trading station is built | RB p.2 | tested |
| TILE-ADV-25 | A planetary institute or academy built after the 4-power tile is covered is worth 3, like those already built | RB p.24 | tested |

## Federations

| Id | Rule | Source | Status |
|----|------|--------|--------|
| ACT-FED-01 | A federation is made only of planets the player has colonized | RB p.14 | tested |
| ACT-FED-02 | The structures of a federation must have a total power value of at least 7 | RB p.14 | tested |
| ACT-FED-03 | A mine has power value 1 in a federation | RB p.14 | tested |
| ACT-FED-04 | A trading station has power value 2 in a federation | RB p.14 | tested |
| ACT-FED-05 | A research lab has power value 2 in a federation | RB p.14 | tested |
| ACT-FED-06 | The planetary institute has power value 3 in a federation | RB p.14 | tested |
| ACT-FED-07 | An academy has power value 3 in a federation | RB p.14 | tested |
| ACT-FED-08 | Colonized planets directly adjacent to each other are connected | RB p.14 | tested |
| ACT-FED-09 | Planets that are not adjacent must be connected by satellites built in the same action | RB p.14 | tested |
| ACT-FED-10 | Each satellite costs one power token, discarded | RB p.14 | tested |
| ACT-FED-11 | A satellite goes on a space adjacent to one of the federation's planets or satellites | RB p.14 | tested |
| ACT-FED-12 | A satellite cannot go on a planet | RB p.14 | tested |
| ACT-FED-13 | A space holds at most one satellite of each player | RB p.14 | tested |
| ACT-FED-14 | Satellites of different players may share a space | RB p.14 | tested |
| ACT-FED-15 | All the planets of the federation are connected within the single action that forms it | RB p.14 | tested |
| ACT-FED-16 | The federation must use as few satellites as possible to connect its planets | RB p.14 | tested |
| ACT-FED-17 | A federation that would still be valid with one planet and one satellite fewer is refused | RB p.14 | tested |
| ACT-FED-18 | The player chooses which planets to include, even farther ones, as long as the federation is otherwise valid | RB p.14 | tested |
| ACT-FED-19 | A planet or satellite can belong to only one federation | RB p.14 | tested |
| ACT-FED-20 | No planet or satellite of a new federation may be directly adjacent to a planet or satellite of another own federation | RB p.14 | tested |
| ACT-FED-21 | A planet colonized next to an own federation joins it, with no reward | RB p.14 | tested |
| ACT-FED-22 | Colonizing a planet that touches two own federations has no effect on them: they stay apart and the planet joins neither | RB p.14 | tested |
| ACT-FED-23 | The satellites a player can build are those left after one is placed on each final scoring track | RB p.3; RB p.6 | tested |
| ACT-FED-24 | A federation keeps its makeup when the power value of its structures later changes, even below 7 | RB p.20; RB p.24 | tested |
| ACT-FED-25 | A planet colonized next to a federation joins it together with the player's structures connected to it that are in no federation | RB p.14; owner ruling 2026-12-02 | tested |
| FEDTOKEN-01 | Forming a federation gains one federation token of the player's choice from the supply, green side up | RB p.14 | tested |
| FEDTOKEN-02 | The rewards of a federation token are gained at once | RB p.14 | tested |
| FEDTOKEN-03 | A token type no longer in the supply cannot be chosen | RB p.2; RB p.4 | tested |
| FEDTOKEN-04 | Federation token: 12 VP | RB p.2; RB p.14 | tested |
| FEDTOKEN-05 | Federation token: 8 VP and 1 Q.I.C. | RB p.2 | tested |
| FEDTOKEN-06 | Federation token: 8 VP and 2 power tokens | RB p.2 | tested |
| FEDTOKEN-07 | Federation token: 7 VP and 2 ore | RB p.2 | tested |
| FEDTOKEN-08 | Federation token: 7 VP and 6 credits | RB p.2 | tested |
| FEDTOKEN-09 | Federation token: 6 VP and 2 knowledge | RB p.2; RB p.8; RB p.14 | tested |
| FEDTOKEN-10 | The Gleens' federation token: 1 ore, 1 knowledge and 2 credits | RB p.2; RB p.4; RB p.20 | tested |
| FEDTOKEN-11 | The 12 VP token has no green side: it can never pay for an advanced tile or a level 5 | RB p.4; RB p.14 | tested |
| FEDTOKEN-12 | A green token is flipped to gray once, to pay for an advanced tech tile or a level 5 | RB p.13; RB p.14; RB p.15 | tested |
| FEDTOKEN-13 | A gray token cannot pay for an advanced tech tile or a level 5 | RB p.13; RB p.14 | tested |

## Round boosters

| Id | Rule | Source | Status |
|----|------|--------|--------|
| BOOST-01 | A round booster has effect only while the player holds it | RB p.23 | tested |
| BOOST-02 | A booster's income is gained in the income phase of the rounds it is held | RB p.10; RB p.23 | tested |
| BOOST-03 | A booster's special action can be used once per round | RB p.16; RB p.23 | tested |
| BOOST-04 | Booster 1: income of 1 ore and 1 knowledge | RB p.23 | tested |
| BOOST-05 | Booster 2: income of 2 credits and 1 Q.I.C. | RB p.23 | tested |
| BOOST-06 | Booster 3: income of 2 power tokens and 1 ore | RB p.23 | tested |
| BOOST-07 | Booster 4: income of 2 credits | RB p.23 | tested |
| BOOST-08 | Booster 4: special action, build a mine with 1 free terraforming step; extra steps can be paid; not combinable with another action | RB p.23 | tested |
| BOOST-09 | Booster 5: income of charging 2 power | RB p.23 | tested |
| BOOST-10 | Booster 5: special action, build a mine or start a Gaia project with the basic range increased by 3; not combinable with another action | RB p.23 | tested |
| BOOST-11 | Booster 6: income of 1 ore | RB p.23 | tested |
| BOOST-12 | Booster 6: when passing, 1 VP for each mine on the board, the Lost Planet's included | RB p.23 | tested |
| BOOST-13 | Booster 7: income of 1 knowledge | RB p.23 | tested |
| BOOST-14 | Booster 7: when passing, 3 VP for each research lab on the board | RB p.23 | tested |
| BOOST-15 | Booster 8: income of 1 ore | RB p.23 | tested |
| BOOST-16 | Booster 8: when passing, 2 VP for each trading station on the board | RB p.23 | tested |
| BOOST-17 | Booster 9: income of charging 4 power | RB p.23 | tested |
| BOOST-18 | Booster 9: when passing, 4 VP for each planetary institute and academy on the board | RB p.23 | tested |
| BOOST-19 | Booster 10: income of 4 credits | RB p.23 | tested |
| BOOST-20 | Booster 10: when passing, 1 VP for each Gaia planet colonized (Gaiaformers on Gaia or Transdim planets do not count) | RB p.23 | tested |

## Scoring

| Id | Rule | Source | Status |
|----|------|--------|--------|
| SCORE-ROUND-01 | A round scoring tile counts only during its own round | RB p.8; RB p.24 | tested |
| SCORE-ROUND-02 | Round tile: 2 VP for each mine built | RB p.24 | tested |
| SCORE-ROUND-03 | Round tile: 3 VP for each upgrade to a trading station | RB p.24 | tested |
| SCORE-ROUND-04 | Round tile: 4 VP for each upgrade to a trading station | RB p.24 | tested |
| SCORE-ROUND-05 | Round tile: 5 VP for each upgrade to a planetary institute or an academy | RB p.24 | tested |
| SCORE-ROUND-06 | Round tile: 3 VP for each mine built on a Gaia planet | RB p.24 | tested |
| SCORE-ROUND-07 | Round tile: 4 VP for each mine built on a Gaia planet | RB p.24 | tested |
| SCORE-ROUND-08 | Round tile: 2 VP for each level advanced in a research area | RB p.8; RB p.24 | tested |
| SCORE-ROUND-09 | Round tile: 5 VP for each federation token gained, however it is gained | RB p.24 | tested |
| SCORE-ROUND-10 | Round tile: 2 VP for each terraforming step, however it is taken (free steps included) | RB p.24 | tested |
| SCORE-FINAL-01 | Each final scoring tile gives 18 VP to the highest-ranked player, 12 to the second, 6 to the third and 0 to the fourth | RB p.18 | tested |
| SCORE-FINAL-02 | Tied players add up the VP of the ranks they share and split the sum evenly | RB p.18 | tested |
| SCORE-FINAL-03 | In a 2-player game the neutral player ranks on each final track at the value printed on the tile | RB p.7; RB p.18 | tested |
| SCORE-FINAL-04 | Final tile: most structures that are part of a federation (the Lost Planet's mine counts) | RB p.18 | tested |
| SCORE-FINAL-05 | Final tile: most structures on the board (the Lost Planet's mine counts) | RB p.18 | tested |
| SCORE-FINAL-06 | Final tile: most planet types colonized (Gaia planets and the Lost Planet included) | RB p.18 | tested |
| SCORE-FINAL-07 | Final tile: most Gaia planets colonized | RB p.18 | tested |
| SCORE-FINAL-08 | Final tile: most sectors with at least one structure (the Lost Planet included) | RB p.18 | tested |
| SCORE-FINAL-09 | Final tile: most satellites built (the Ivits' space stations count as satellites) | RB p.18 | tested |
| SCORE-END-01 | The game ends after the action phase of round 6, followed by final scoring | RB p.18 | tested |
| SCORE-END-02 | At the end each research area gives 4 VP for each of levels 3, 4 and 5 reached or passed (4, 8 or 12 VP) | RB p.8; RB p.18 | tested |
| SCORE-END-03 | At the end every 3 credits, knowledge or ore, in any mix, give 1 VP | RB p.18 | tested |
| SCORE-END-04 | The player with the most VP wins; tied players share the victory | RB p.18 | tested |

## Factions

| Id | Rule | Source | Status |
|----|------|--------|--------|
| RACE-TERRANS-01 | The Terrans start with 4 ore, 15 credits and 3 knowledge | RB p.6 | tested |
| RACE-TERRANS-02 | The Terrans start with 4 power tokens in area I and 4 in area II | RB p.6 | tested |
| RACE-TERRANS-03 | The Terrans start at Gaia Project level 1 and gain its Gaiaformer at setup | RB p.6 | tested |
| RACE-TERRANS-04 | The Terrans' home planet type is Terra (blue) | RB p.20 | tested |
| RACE-TERRANS-05 | In the Gaia phase the Terrans' Gaia area tokens move to area II instead of area I | RB p.10; RB p.20 | tested |
| RACE-TERRANS-06 | Planetary institute: in the Gaia phase, the power moved from the Gaia area to area II can be used for resource free actions as if spending that much power | RB p.20 | tested |
| RACE-TERRANS-07 | Planetary institute: the Terrans convert as tokens leave the Gaia areas, after the Itars have used their planetary institute | FAQ "During the Gaia phase, in what order" | tested |
| RACE-LANTIDS-01 | The Lantids start with the ore, credits, knowledge, Q.I.C., power tokens and research levels printed on their faction board | RB p.6 | tested |
| RACE-LANTIDS-02 | The Lantids' home planet type is Terra (blue) | RB p.20 | tested |
| RACE-LANTIDS-03 | With the mine action the Lantids may build a mine on a planet an opponent has colonized, the Lost Planet included | RB p.20 | tested |
| RACE-LANTIDS-04 | A Lantids mine on an opponent's planet must still be in range | RB p.11; RB p.20 | tested |
| RACE-LANTIDS-05 | A Lantids mine on an opponent's planet needs no terraforming but costs the mine's 1 ore and 2 credits | RB p.20 | tested |
| RACE-LANTIDS-06 | A Lantids mine on an opponent's planet counts as a normal mine (income, power value, power offers, federations, structure counts) | RB p.20 | tested |
| RACE-LANTIDS-07 | A Lantids mine on an opponent's planet cannot be upgraded | RB p.20 | tested |
| RACE-LANTIDS-08 | A Lantids mine on an opponent's planet does not count for any effect about planet types colonized | RB p.20 | tested |
| RACE-LANTIDS-09 | A Lantids mine on an opponent's planet does not count for any effect about Gaia planets (round tiles, boosters, tech tiles, final scoring) | RB p.20; FAQ "If an effect allows players to gain points for colonizing Gaia planets" | tested |
| RACE-LANTIDS-10 | Planetary institute: each mine built on an opponent's planet gives the Lantids 2 knowledge | RB p.20 | tested |
| RACE-LANTIDS-11 | The Lantids' planetary institute gives an income of 4 power and no power token | RB p.20; Lantids faction board | tested |
| RACE-TAKLONS-01 | The Taklons start with the ore, credits, knowledge, Q.I.C., power tokens and research levels printed on their faction board | RB p.6 | tested |
| RACE-TAKLONS-02 | The Taklons' home planet type is Swamp (brown) | RB p.20 | tested |
| RACE-TAKLONS-03 | The Taklons start with the brainstone in area I | RB p.6 | tested |
| RACE-TAKLONS-04 | The brainstone counts as one power token for Gaia projects, satellites and every other count of tokens | RB p.20 | tested |
| RACE-TAKLONS-05 | Spending the brainstone from area III counts as spending 3 power | RB p.20 | tested |
| RACE-TAKLONS-06 | Planetary institute: each accepted power offer also gives the Taklons one power token, before or after charging, as they choose | RB p.20 | tested |
| RACE-TAKLONS-07 | Planetary institute: a declined power offer gives no power token | FAQ "Do the Taklons gain a power token" | tested |
| RACE-AMBAS-01 | The Ambas start with the ore, credits, knowledge, Q.I.C., power tokens and research levels printed on their faction board | RB p.6 | tested |
| RACE-AMBAS-02 | The Ambas' home planet type is Swamp (brown) | RB p.20 | tested |
| RACE-AMBAS-03 | Planetary institute: once per round, as an action, the Ambas swap their planetary institute with one of their mines on the board | RB p.20 | tested |
| RACE-AMBAS-04 | The swap leaves existing federations as they are, even if their power value drops below 7 | RB p.20 | tested |
| RACE-AMBAS-05 | The swap is neither a build nor an upgrade: it gives no VP and no power offers | RB p.20 | tested |
| RACE-AMBAS-06 | The Ambas' faction board prints a base income of 2 ore instead of 1 | RB p.10; Ambas faction board | tested |
| RACE-AMBAS-07 | The Ambas' planetary institute gives an income of 4 power and 2 power tokens | RB p.20; Ambas faction board | tested |
| RACE-GLEENS-01 | The Gleens start with the ore, credits, knowledge, Q.I.C., power tokens and research levels printed on their faction board | RB p.6 | tested |
| RACE-GLEENS-02 | The Gleens' home planet type is Desert (yellow) | RB p.20 | tested |
| RACE-GLEENS-03 | Whenever the Gleens would gain Q.I.C., they gain that much ore instead | RB p.20 | tested |
| RACE-GLEENS-04 | Once the Gleens have built the academy with the Q.I.C. action, they gain Q.I.C. normally | RB p.20 | tested |
| RACE-GLEENS-05 | Making a Gaia planet habitable costs the Gleens 1 ore instead of 1 Q.I.C. | RB p.20 | tested |
| RACE-GLEENS-06 | Each mine the Gleens build on a Gaia planet gives them 2 VP | RB p.20 | tested |
| RACE-GLEENS-07 | Planetary institute: the Gleens gain their own federation token at once, with its rewards | RB p.20 | tested |
| RACE-GLEENS-08 | Gaining the Gleens' federation token counts as forming a federation | RB p.20 | tested |
| RACE-GLEENS-09 | The Gleens' planetary institute can still be part of a federation on the board | RB p.20 | tested |
| RACE-GLEENS-10 | The Gleens may still exchange 4 power for 1 Q.I.C., gaining 1 ore instead, until their Q.I.C. academy | RB p.16; RB p.20 | tested |
| RACE-GLEENS-11 | The Gleens' planetary institute gives an income of 4 power and 1 ore instead of a power token | RB p.20; Gleens faction board | tested |
| RACE-XENOS-01 | The Xenos start with the ore, credits, knowledge, Q.I.C., power tokens and research levels printed on their faction board | RB p.6 | tested |
| RACE-XENOS-02 | The Xenos' home planet type is Desert (yellow) | RB p.20 | tested |
| RACE-XENOS-03 | The Xenos place a third starting mine after every other starting mine | RB p.19; RB p.20 | tested |
| RACE-XENOS-04 | Planetary institute: the Xenos form federations with a total power value of 6 instead of 7 | RB p.20 | tested |
| RACE-XENOS-05 | Planetary institute: the Xenos gain 1 Q.I.C. as income instead of the power token | RB p.20 | tested |
| RACE-IVITS-01 | The Ivits start with the ore, credits, knowledge, Q.I.C., power tokens and research levels printed on their faction board | RB p.6 | tested |
| RACE-IVITS-02 | The Ivits' home planet type is Oxide (red) | RB p.20 | tested |
| RACE-IVITS-03 | The Ivits place no starting mines | RB p.19; RB p.20 | tested |
| RACE-IVITS-04 | The Ivits place their planetary institute on a red planet after every starting mine, the Xenos' third included | RB p.19; RB p.20 | tested |
| RACE-IVITS-05 | The Ivits have a single federation for the whole game | RB p.20 | tested |
| RACE-IVITS-06 | After their first federation, the Ivits' federation action adds planets to that federation instead of forming a new one | RB p.20 | tested |
| RACE-IVITS-07 | Each Ivits expansion must bring the federation's total power value to at least 7 times (federation tokens owned plus one), the Terraforming level 5 token not counted | RB p.20 | tested |
| RACE-IVITS-08 | Each Ivits expansion gains a federation token by the normal rules | RB p.20 | tested |
| RACE-IVITS-09 | The other federation rules (connection, fewest satellites, no extra planets) apply to Ivits expansions | RB p.20 | tested |
| RACE-IVITS-10 | In the Ivits' federation action each satellite costs 1 Q.I.C. instead of a power token | RB p.20 | tested |
| RACE-IVITS-11 | Planetary institute: special action, place a space station on an accessible space with no planet and no space station | RB p.20 | tested |
| RACE-IVITS-12 | A space station is placed within range by the same rules as a mine | RB p.20 | tested |
| RACE-IVITS-13 | The Ivits have 6 space stations | RB p.6 | tested |
| RACE-IVITS-14 | A space station can be connected by satellites and counts as power value 1 in the federation | RB p.20 | tested |
| RACE-IVITS-15 | A space station is not a structure: placing it gives no power offers | RB p.20 | tested |
| RACE-IVITS-16 | A space station is not a colonized planet but is a starting point for range | RB p.20 | tested |
| RACE-IVITS-17 | A space station can go on a space with satellites, and satellites can be built on a space with a space station | RB p.20; FAQ "Can the Ivits place a space station" | tested |
| RACE-IVITS-18 | The Ivits' faction board prints a base income of 1 Q.I.C. besides the 1 ore and 1 knowledge of the standard board | RB p.10; Ivits faction board | tested |
| RACE-HADSCHHALLAS-01 | The Hadsch Hallas start with the ore, credits, knowledge, Q.I.C., power tokens and research levels printed on their faction board | RB p.6 | tested |
| RACE-HADSCHHALLAS-02 | The Hadsch Hallas' home planet type is Oxide (red) | RB p.20 | tested |
| RACE-HADSCHHALLAS-03 | Planetary institute: the Hadsch Hallas may pay credits instead of power for free actions that gain resources | RB p.20 | tested |
| RACE-HADSCHHALLAS-04 | Planetary institute: 4 credits buy 1 Q.I.C. | RB p.16; RB p.20 | tested |
| RACE-HADSCHHALLAS-05 | Planetary institute: 3 credits buy 1 ore | RB p.16; RB p.20 | tested |
| RACE-HADSCHHALLAS-06 | Planetary institute: 4 credits buy 1 knowledge | RB p.16; RB p.20 | tested |
| RACE-HADSCHHALLAS-07 | The Hadsch Hallas' faction board prints a base income of 3 credits besides the 1 ore and 1 knowledge of the standard board | RB p.10; Hadsch Hallas faction board | tested |
| RACE-BESCODS-01 | The Bescods start with the ore, credits, knowledge, Q.I.C., power tokens and research levels printed on their faction board | RB p.6 | tested |
| RACE-BESCODS-02 | The Bescods' home planet type is Titanium (gray) | RB p.21 | tested |
| RACE-BESCODS-03 | On the Bescods' faction board the planetary institute and the academies swap places, and so do the incomes of trading stations and research labs | RB p.21 | tested |
| RACE-BESCODS-04 | Upgrading to a research lab or an academy still gives the Bescods a tech tile | RB p.21 | tested |
| RACE-BESCODS-05 | Once per round, as an action, the Bescods advance their lowest research token one level without paying knowledge | RB p.21 | tested |
| RACE-BESCODS-06 | When several Bescods tokens tie for lowest, they choose which one advances | RB p.21 | tested |
| RACE-BESCODS-07 | Advancing to level 5 this way still needs a federation token flipped, and the level must be free | RB p.21 | tested |
| RACE-BESCODS-08 | Planetary institute: the power value of the Bescods' structures on titanium planets rises by one, on top of any other increase | RB p.21 | tested |
| RACE-BESCODS-09 | The Bescods' faction board prints no base income of knowledge, only the 1 ore of the standard board | RB p.10; Bescods faction board | tested |
| RACE-BESCODS-10 | The Bescods' planetary institute gives an income of 4 power and 2 power tokens | RB p.20; Bescods faction board | tested |
| RACE-FIRAKS-01 | The Firaks start with the ore, credits, knowledge, Q.I.C., power tokens and research levels printed on their faction board | RB p.6 | tested |
| RACE-FIRAKS-02 | The Firaks' home planet type is Titanium (gray) | RB p.21 | tested |
| RACE-FIRAKS-03 | Planetary institute: special action, downgrade a research lab to a trading station and advance one level in a research area of choice | RB p.21 | tested |
| RACE-FIRAKS-04 | The research advance of the downgrade follows the normal research rules | RB p.15; RB p.21 | tested |
| RACE-FIRAKS-05 | The downgrade counts as an upgrade to a trading station (round scoring tile, tech tiles, power offers) | RB p.21 | tested |
| RACE-FIRAKS-06 | The trading station can later be upgraded back to a research lab normally, with a new tech tile | RB p.21 | tested |
| RACE-FIRAKS-07 | The Firaks' faction board prints a base income of 2 knowledge instead of 1 | RB p.10; Firaks faction board | tested |
| RACE-GEODENS-01 | The Geodens start with the ore, credits, knowledge, Q.I.C., power tokens and research levels printed on their faction board | RB p.6 | tested |
| RACE-GEODENS-02 | The Geodens' home planet type is Volcanic (orange) | RB p.21 | tested |
| RACE-GEODENS-03 | Planetary institute: the first mine the Geodens build on each planet type gives them 3 knowledge | RB p.21 | tested |
| RACE-GEODENS-04 | Planet types the Geodens colonized before their planetary institute give no knowledge | RB p.21 | tested |
| RACE-BALTAKS-01 | The Bal T'aks start with the ore, credits, knowledge, Q.I.C., power tokens and research levels printed on their faction board | RB p.6 | tested |
| RACE-BALTAKS-02 | The Bal T'aks' home planet type is Volcanic (orange) | RB p.21 | tested |
| RACE-BALTAKS-03 | The Bal T'aks cannot advance in Navigation | RB p.21 | tested |
| RACE-BALTAKS-04 | Taking the tech tile under Navigation gives the Bal T'aks the tile without an advance | RB p.21 | tested |
| RACE-BALTAKS-05 | Free action: the Bal T'aks move a Gaiaformer from the faction board to their Gaia area to gain 1 Q.I.C. | RB p.21 | tested |
| RACE-BALTAKS-06 | A Gaiaformer in the Bal T'aks' Gaia area is not available until the next Gaia phase | RB p.21 | tested |
| RACE-BALTAKS-07 | In the next Gaia phase the Gaiaformers in the Bal T'aks' Gaia area return to the faction board | RB p.21 | tested |
| RACE-BALTAKS-08 | Planetary institute: the Bal T'aks can advance in Navigation | RB p.21 | tested |
| RACE-BALTAKS-09 | The Bal T'aks' Q.I.C. academy action gives 4 credits instead of 1 Q.I.C. | RB p.13; Bal T'aks faction board | tested |
| RACE-NEVLAS-01 | The Nevlas start with the ore, credits, knowledge, Q.I.C., power tokens and research levels printed on their faction board | RB p.6 | tested |
| RACE-NEVLAS-02 | The Nevlas' home planet type is Ice (white) | RB p.21 | tested |
| RACE-NEVLAS-03 | Free action: the Nevlas move one token from area III to their Gaia area to gain 1 knowledge | RB p.21 | tested |
| RACE-NEVLAS-04 | That move is not spending power, and the token comes back in the Gaia phase by the normal rules | RB p.21 | tested |
| RACE-NEVLAS-05 | Planetary institute: each token in area III counts as 2 power when the Nevlas spend power | RB p.21 | tested |
| RACE-NEVLAS-06 | Planetary institute: tokens still count as one for Gaia projects, satellites and other token counts | RB p.21 | tested |
| RACE-NEVLAS-07 | Planetary institute: paying an odd power cost of a power action loses the unused power | RB p.21; FAQ "Using the ability of their Planetary Institute, can the Nevlas" | tested |
| RACE-NEVLAS-08 | Planetary institute: free actions with odd power costs can share one token, so no power is lost | FAQ "Using the ability of their Planetary Institute, can the Nevlas" | tested |
| RACE-NEVLAS-09 | Each Nevlas research lab gives an income of 2 power charged instead of 1 knowledge; their base income of 1 knowledge stays | RB p.10; Nevlas faction board | tested |
| RACE-ITARS-01 | The Itars start with the ore, credits, knowledge, Q.I.C., power tokens and research levels printed on their faction board | RB p.6 | tested |
| RACE-ITARS-02 | The Itars' home planet type is Ice (white) | RB p.21 | tested |
| RACE-ITARS-03 | When the Itars burn power, the discarded token goes to their Gaia area instead of the supply | RB p.21 | tested |
| RACE-ITARS-04 | Planetary institute: in the Gaia phase the Itars may discard 4 tokens from their Gaia area to gain a standard or advanced tech tile, by the normal tech tile rules | RB p.21 | tested |
| RACE-ITARS-05 | Planetary institute: the Itars may do so as many times as they can afford | RB p.21 | tested |
| RACE-ITARS-06 | Planetary institute: the Itars take their tech tiles before the Gaia areas empty | FAQ "During the Gaia phase, in what order" | tested |
| RACE-ITARS-07 | Tokens the Itars keep in their Gaia area after using their planetary institute, or after declining it, move to area I in that Gaia phase | RB p.10; RB p.21 | tested |
| RACE-ITARS-08 | The Itars' knowledge academy gives 3 knowledge each income phase instead of 2 | RB p.13; Itars faction board | tested |
| RACE-ITARS-09 | The Itars' faction board prints a base income of 1 power token besides the 1 ore and 1 knowledge of the standard board | RB p.10; Itars faction board | tested |

## Variants

| Id | Rule | Source | Status |
|----|------|--------|--------|
| VAR-01 | A game has 2 to 4 players | README | tested |
| VAR-02 | With 3 players the board is always the X-shaped one with 8 sectors | README | tested |
| VAR-03 | Turn order is decided at random when the game is created | game option | tested |
| VAR-04 | Race selection by free choice: players choose their race in turn order | game option | tested |
| VAR-05 | Race selection at random: each player is dealt a race at random | game option | tested |
| VAR-06 | Auction: players bid VP for the races; each race goes to the player with the highest bid | game option; README | tested |
| VAR-07 | Auction: the races put up for auction are either chosen by the players or drawn at random | README | tested |
| VAR-08 | Auction: the winning bid is taken off the player's VP | game option | tested |
| VAR-09 | Auction: each auctioned race keeps its place in the turn order, and the player who wins it plays in that place | game option | tested |
| VAR-10 | Starting VPs: every player starts with the chosen number of VP, at least 10, instead of 10 | game option | tested |
| VAR-11 | Sector rotation: the last player in turn order may rotate the sectors before the races are chosen | game option; FAQ "Errata, p.19" | tested |
| VAR-12 | Sector rotation is available only with race selection by free choice | game option | tested |

## The Lost Fleet

Sources: `LF p.N` is the rulebook of the expansion (English, v1.0, 2024); `LF art <path>` is the picture of a component, under `Frontend/Web/static/assets/Resources`. The rest is as above.

### Game option

| Id | Rule | Source | Status |
|----|------|--------|--------|
| LF-OPT-01 | A game is created either as a base game or with The Lost Fleet; a game that says nothing is a base game, and the choice stays with the game | game option | tested |
| LF-OPT-02 | A base game is set up from the components of the base game only, and a faction that is not in the game's set cannot be chosen | game option | tested |

### Map

| Id | Rule | Source | Status |
|----|------|--------|--------|
| LF-MAP-01 | With 2 players the board uses sectors 01 to 07, with 05, 06 and 07 on their outlined side, and one of the sectors 01 to 04, drawn at random, lies in the centre | LF p.4 | tested |
| LF-MAP-02 | The six outer sectors are slid one space along the centre sector, so that each borders it along two spaces; this leaves six holes of one space each around the centre sector | LF p.4 | tested |
| LF-MAP-03 | The six interspace tiles of the player count are placed in the holes at random: with 2 players the Eclipse, the T F Mars and the Twilight, two asteroid tiles and one protoplanet tile | LF p.4; LF p.5; LF art Sectors/Interspace | tested |
| LF-MAP-04 | Spaceship tiles alternate with the other interspace tiles, so that each spaceship is 5 spaces away from each other spaceship | LF p.4 | tested |
| LF-MAP-05 | The deep space sector tiles 11 to 16 are placed in the gaps along the outer edge of the board, each with a random side up | LF p.4 | tested |
| LF-MAP-06 | Each side of a deep space sector tile shows its own planets: protoplanets, asteroids and transdim planets on three spaces | LF art Sectors/DeepSpace | tested |
| LF-MAP-07 | On the assembled board two planets of the same standard type are never directly adjacent | RB p.19; LF p.4 | tested |
| LF-MAP-08 | The solo game uses the 2-player layout with the solo interspace tiles: the Eclipse, the T F Mars and the Rebellion, two asteroid tiles and one protoplanet tile; the Twilight is not used | LF p.11 | tested |
| LF-MAP-09 | In the solo game the board lies so that a straight line of 5 spaces runs along its top | LF p.11 | tested |
| LF-MAP-10 | With 3 players the board uses sectors 01 to 10 without 08, with 05, 06 and 07 on their outlined side and one of the sectors 01 to 04, drawn at random, in the centre; eight interspace tiles; and the eight deep space sector tiles 11 to 18, each with a random side up | LF p.2; LF p.4 | tested |
| LF-MAP-11 | With 4 players the board uses all ten sectors, with 05, 06 and 07 on their solid side and two of the sectors 01 to 04, drawn at random, next to each other in the centre; ten interspace tiles; and the eight deep space sector tiles 11 to 18, each with a random side up | LF p.2; LF p.5 | tested |
| LF-MAP-12 | When the final scoring tile for the most asteroids is in play and fewer than 6 asteroids are on the board, deep space sector tile 16 is turned over | LF p.4 | tested |
| LF-MAP-13 | The last player may rotate the space sector tiles before factions are chosen, but not the deep space sector tiles or the interspace tiles | LF p.4 | tested |
| LF-MAP-14 | A space with a spaceship is not empty space: no satellite, no lost planet and no space station can be placed on it | LF p.10 | tested |
| LF-MAP-15 | The empty spaces of deep space sector tiles are empty space like any other | LF p.10 | tested |
| LF-MAP-16 | A blank interspace tile is empty space like any other | LF p.10 | tested |
| LF-MAP-17 | The base game's tiles that count sectors count space sectors only: a planet on a deep space sector tile or on an interspace tile adds no sector to them | LF p.13; LF p.14 | tested |
| LF-MAP-18 | With 3 and 4 players every sector is slid one space along its neighbours, so that two touching sectors border each other along two spaces, and each hole of one space lies between three sectors: 8 holes with 3 players, 10 with 4, every one of them beside a centre sector with 4 | LF p.4; LF p.5 | tested |
| LF-MAP-19 | With 3 players the interspace tiles are the four spaceships, two asteroid tiles, one protoplanet tile and one blank tile | LF p.2; LF p.4; LF art Sectors/Interspace | tested |
| LF-MAP-20 | With 4 players the interspace tiles are the four spaceships, four asteroid tiles, one protoplanet tile and one blank tile | LF p.2; LF p.5; LF art Sectors/Interspace | tested |
| LF-MAP-21 | With 3 and 4 players no spaceship tile lies within 3 spaces of another; the interspace tiles are otherwise placed at random | LF p.4; LF p.5 | tested |
| LF-MAP-22 | With 3 players two deep space sector tiles lie next to each other in the larger gap, by the sector placed last | LF p.4 | tested |

### New planets

| Id | Rule | Source | Status |
|----|------|--------|--------|
| LF-PLANET-01 | A mine on a protoplanet needs 3 terraforming steps, whatever the faction | LF p.10 | tested |
| LF-PLANET-02 | Free terraforming steps count for a protoplanet as for any planet | LF p.10; RB p.12 | tested |
| LF-PLANET-03 | Building a mine on a protoplanet gives 6 VP at once | LF p.10 | tested |
| LF-PLANET-04 | A mine on asteroids needs an available Gaiaformer; without one it cannot be built | LF p.10 | tested |
| LF-PLANET-05 | The Gaiaformer used for asteroids is not placed on them and cannot be used any more for the rest of the game | LF p.10 | tested |
| LF-PLANET-06 | A mine on asteroids needs no terraforming and its build cost of 1 ore and 2 credits is not paid | LF p.10 | tested |
| LF-PLANET-07 | Asteroids and protoplanets are planet types of their own: a player can have colonized up to 11 types | LF p.3; LF p.10 | tested |
| LF-PLANET-08 | A mine on a new planet is in every other respect a normal mine: range and Q.I.C. for range, power for the neighbours, the round's scoring tile | LF p.10; RB p.11; RB p.17; RB p.24 | tested |
| LF-PLANET-09 | The Automa counts asteroids as 2 terraforming steps and protoplanets as 3 when it chooses where to build a mine | LF p.12 | tested |
| LF-PLANET-10 | A starting structure on a protoplanet gives no VP | LF p.10 | tested |
| LF-PLANET-11 | A faction that starts on asteroids uses up no Gaiaformer for its starting structure | LF p.7 | tested |
| LF-PLANET-12 | The mine of a terraforming action cannot go on asteroids: asteroids take no terraforming | LF p.10; owner ruling 2026-12-03 | tested |

### Ships

| Id | Rule | Source | Status |
|----|------|--------|--------|
| LF-SHIP-01 | A game uses the spaceship boards of its spaceship tiles: with 2 players the Eclipse, the T F Mars and the Twilight; in the solo game the Eclipse, the T F Mars and the Rebellion; with 3 or 4 players all four | LF p.6; LF p.11 | tested |
| LF-SHIP-02 | A player has 3 Exploration Shuttles, 2 in a 2-player game; the Automa has 3 | LF p.8; LF p.11 | tested |
| LF-SHIP-03 | A spaceship can be explored when its space on the board is in range of one of the player's planets; Q.I.C. and range bonuses count as for a mine | LF p.9 | tested |
| LF-SHIP-04 | Range is never measured from a spaceship | LF p.9 | tested |
| LF-SHIP-05 | A player needs a shuttle left on their Exploration board, and can never have more than one shuttle on a spaceship | LF p.9 | tested |
| LF-SHIP-06 | The shuttle goes on the free shuttle space with the lowest number; unless it is the first on that spaceship, the player at once charges the power of the space: 2, 2 and 3 for the spaces 2, 3 and 4 | LF p.9; LF art Boards/Ships | tested |
| LF-SHIP-07 | Deploying a shuttle costs 5 VP | LF p.9 | tested |
| LF-SHIP-08 | The Bal T'aks pay 7 VP instead of 5 | LF p.9 | tested |
| LF-SHIP-09 | The Taklons must also move their brainstone to their Gaia area | LF p.9 | tested |
| LF-SHIP-10 | The Nevlas and the Itars must also discard 1 power token | LF p.9 | tested |
| LF-SHIP-11 | Exploring a spaceship is an action of a turn like the others: afterwards the player may convert and ends the turn | LF p.9 | tested |
| LF-SHIP-12 | The Gleens' special action lets them explore a spaceship with 2 more range | LF p.11 | tested |
| LF-SHIP-13 | The Moweyds start with a shuttle on the T F Mars | LF p.13 | tested |
| LF-SHIP-14 | The Automa explores a spaceship through its spaceship tiles, at no cost | LF p.11 | tested |
| LF-SHIP-15 | A player with an Exploration Shuttle on a spaceship can use its action spaces; without a shuttle there they cannot | LF p.10 | tested |
| LF-SHIP-16 | A spaceship's action space is covered by an action token when used and cannot be used again by anyone that round; the tokens leave at the end of the round | LF p.10; LF p.12 | tested |
| LF-SHIP-17 | The cost printed above a spaceship's action space is paid: Q.I.C., power with ore or knowledge, knowledge, or credits | LF p.10; LF art Boards/Ships | tested |
| LF-SHIP-18 | Twilight, Q.I.C. action (3 Q.I.C.): score one of your federation tokens again, with all its immediate effects | LF p.13; LF art Boards/Ships/Twilight.webp | tested |
| LF-SHIP-19 | Rebellion, Q.I.C. action (3 Q.I.C.): gain a tech tile | LF p.13; LF art Boards/Ships/Rebellion.webp | tested |
| LF-SHIP-20 | Rebellion, knowledge action (2 knowledge): gain 2 credits and 1 Q.I.C. | LF art Boards/Ships/Rebellion.webp | tested |
| LF-SHIP-21 | T F Mars, Q.I.C. action (2 Q.I.C.): gain 2 VP and 1 VP for each of your standard tech tiles, covered or not | LF p.13; LF art Boards/Ships/TFMars.webp | tested |
| LF-SHIP-22 | Eclipse, Q.I.C. action (2 Q.I.C.): gain 2 VP and 1 VP for each planet type you have colonized | LF p.13; LF art Boards/Ships/Eclipse.webp | tested |
| LF-SHIP-23 | Eclipse, power action (3 power and 2 knowledge): advance 1 level in a research area of your choice, with the usual rules for level 5 | LF p.14; LF art Boards/Ships/Eclipse.webp | tested |
| LF-SHIP-24 | Twilight, power action (3 power and 2 ore): upgrade a trading station to a research lab at no further cost | LF p.13; LF art Boards/Ships/Twilight.webp | tested |
| LF-SHIP-25 | Twilight, knowledge action (1 knowledge): +3 range for a mine, a Gaia project or the exploration of a spaceship | LF p.14; LF art Boards/Ships/Twilight.webp | tested |
| LF-SHIP-26 | Rebellion, power action (3 power and 1 ore): upgrade a mine to a trading station at no further cost | LF p.13; LF art Boards/Ships/Rebellion.webp | tested |
| LF-SHIP-27 | T F Mars, credit action (3 credits): 1 free terraforming step for a mine | LF p.14; LF art Boards/Ships/TFMars.webp | tested |
| LF-SHIP-28 | T F Mars, power action (2 power): start a Gaia project without moving power tokens to the Gaia area; the transdim planet becomes a Gaia planet at once and can take a mine later in the same round | LF p.14; LF art Boards/Ships/TFMars.webp | tested |
| LF-SHIP-29 | Eclipse, credit action (6 credits): build a mine on asteroids in range at no extra cost, without needing or discarding a Gaiaformer | LF p.14; LF art Boards/Ships/Eclipse.webp | tested |
| LF-SHIP-30 | In a Lost Fleet game the Q.I.C. actions of the research board are covered and cannot be used | LF p.10 | tested |
| LF-SHIP-31 | In the solo game a spaceship action the person uses is marked on the Automa's spaceship tile | LF p.11 | tested |
| LF-SHIP-32 | The mine after the T F Mars' terraforming step cannot go on asteroids nor on a Gaia planet, printed or made by a Gaia project | LF p.14; owner ruling 2026-12-03 | tested |
| LF-SHIP-33 | In the solo game the Automa's three spaceship tiles lie on the research board's Q.I.C. actions in the order Rebellion, Eclipse, T F Mars; one of them, drawn at random, lies action side up and the Automa has a shuttle on that spaceship | LF p.11; LF art Boards/Ships/Automa | tested |
| LF-SHIP-34 | At the end of the round the power tokens leave the Automa's spaceship tiles together with the action tokens | LF p.12 | tested |
| LF-SHIP-35 | The Automa's "power / Q.I.C. action" counts as options the uncovered power actions of the research board, each of its spaceship tiles with the spaceship side up, and each uncovered space of a tile with the action side up | LF p.11; LF p.12 | tested |
| LF-SHIP-36 | When the Automa explores a spaceship its tile is turned to the action side, and the spaces of that spaceship already used this round are covered on it at once | LF p.12 | tested |
| LF-SHIP-37 | A space the Automa takes on a tile's action side is covered, together with the space to its left on the same tile when that one is still empty; action tokens cover the matching spaces of the spaceship; the Automa gains nothing | LF p.12 | tested |
| LF-SHIP-38 | Each spaceship with a place for one (the Rebellion, the T F Mars, the Eclipse) holds a stack of 4 tiles of one of the 3 new standard tech tiles, dealt at random, a different kind on each; with 2 players the third kind is out; the Twilight holds none | LF p.2; LF p.6; LF p.11 | tested |
| LF-SHIP-39 | Each spaceship in play holds one of the 8 new federation tokens, dealt at random, all different | LF p.6; LF p.11 | tested |
| LF-SHIP-40 | The new standard tech tiles and federation tokens are never mixed with the base ones: the research board and the supply hold base pieces only | LF p.3 | tested |
| LF-SHIP-41 | A player who gains a standard tech tile (a research lab, an academy, the Rebellion's Q.I.C. action) may take the tile of a spaceship they have an Exploration Shuttle on; they then advance 1 level in a research area of their choice | LF p.10; LF p.13 | tested |
| LF-SHIP-42 | Spaceship tech tile: gain 1 ore and 3 knowledge at once | LF art Boards/TechTiles/TEClfOreKnw.webp | tested |
| LF-SHIP-43 | Spaceship tech tile: the basic range is 1 higher for the rest of the game, while no advanced tech tile covers the tile | LF p.15; LF art Boards/TechTiles/TEClfNav.webp | tested |
| LF-SHIP-44 | Spaceship tech tile: at once and once, a "Build a Mine" action with up to 2 free terraforming steps and without the mine's cost; a third step is paid in ore; Q.I.C. may extend the range | LF p.15; LF art Boards/TechTiles/TEClfTer.webp | tested |
| LF-SHIP-45 | A player who forms a federation may take the federation token of a spaceship they have an Exploration Shuttle on, while it is there, instead of one of the supply | LF p.10 | tested |
| LF-SHIP-46 | Each of the 8 new federation tokens has a green side, the 12 VP one included | LF p.15 | tested |
| LF-SHIP-47 | Spaceship federation token: 8 VP and 8 credits | LF art Boards/Federations/FEDlfCre.webp | tested |
| LF-SHIP-48 | Spaceship federation token: 4 VP and 4 knowledge | LF art Boards/Federations/FEDlfKnw.webp | tested |
| LF-SHIP-49 | Spaceship federation token: 4 VP, 2 ore and 1 Q.I.C. | LF art Boards/Federations/FEDlfOre.webp | tested |
| LF-SHIP-50 | Spaceship federation token: 7 VP and 2 power tokens placed in area III | LF art Boards/Federations/FEDlfPwt.webp | tested |
| LF-SHIP-51 | Spaceship federation token: 12 VP | LF p.15; LF art Boards/Federations/FEDlfVps.webp | tested |
| LF-SHIP-52 | Spaceship federation token: at once and once, 1 tech tile of the player's choice, by the rules of an upgrade | LF p.15; LF art Boards/Federations/FEDlfTec.webp | tested |
| LF-SHIP-53 | Spaceship federation token: at once and once, a "Build a Mine" action of limitless range without the mine's cost; terraforming is paid in ore and a Gaia planet in Q.I.C. | LF p.15; LF art Boards/Federations/FEDlfNav.webp | tested |
| LF-SHIP-54 | Spaceship federation token: at once and once, a "Build a Mine" action with up to 3 free terraforming steps and without the mine's cost; Q.I.C. may extend the range | LF p.15; LF art Boards/Federations/FEDlfTer.webp | tested |
| LF-SHIP-55 | As many of the 13 Artifact tokens as there are players are drawn at random and lie face up on the Twilight; the others are out of the game | LF p.2; LF p.6 | tested |
| LF-SHIP-56 | The solo game uses neither the Twilight nor the artifacts | LF p.11 | tested |
| LF-SHIP-57 | A player with an Exploration Shuttle on the Twilight can examine an artifact there, as the action of a turn; without a shuttle on the Twilight they cannot | LF p.9 | tested |
| LF-SHIP-58 | Examining an artifact costs 6 power tokens, discarded to the supply from any of the areas I, II and III | LF p.9; LF art Boards/Ships/Twilight.webp | tested |
| LF-SHIP-59 | The player gains 1 artifact from the Twilight: it is gone for everyone, and a player may take several, each with its own action | LF p.9 | tested |
| LF-SHIP-60 | Artifact: gain 3 credits and 3 ore at once | LF art Boards/Artifacts/3c3o.webp | tested |
| LF-SHIP-61 | Artifact: gain 3 knowledge and 1 Q.I.C. at once | LF art Boards/Artifacts/3k1q.webp | tested |
| LF-SHIP-62 | Artifact: gain 5 credits and 2 ore at once | LF art Boards/Artifacts/5c2o.webp | tested |
| LF-SHIP-63 | Artifact: gain at once 3 VP for each deep space sector in which you have colonized a planet | LF art Boards/Artifacts/deep.webp | tested |
| LF-SHIP-64 | Artifact: score one of your federation tokens again, with all its immediate effects | LF art Boards/Artifacts/fed.webp; LF p.13 | tested |
| LF-SHIP-65 | Artifact: gain at once 3 VP for each level you have reached in the Gaia Project research area | LF p.15; LF art Boards/Artifacts/gaia.webp | tested |
| LF-SHIP-66 | Artifact: gain at once 3 VP for each level you have reached in the Science research area | LF p.15; LF art Boards/Artifacts/sci.webp | tested |
| LF-SHIP-67 | Artifact: gain at once 3 VP and 1 VP for each planet type you have colonized | LF art Boards/Artifacts/planet.webp | tested |
| LF-SHIP-68 | Artifact: gain at once 3 VP for each research area in which you have reached at least level 3 | LF p.15; LF art Boards/Artifacts/track.webp | tested |
| LF-SHIP-69 | Artifact: gain 7 VP at once; it counts as if a mine were being built on asteroids | LF p.15; LF art Boards/Artifacts/asteroid.webp | tested |
| LF-SHIP-70 | Artifact: gain 7 VP at once; it counts as if a mine were being built on a protoplanet | LF p.15; LF art Boards/Artifacts/proto.webp | tested |
| LF-SHIP-71 | The mine of such an artifact is not placed and belongs to no sector: no new sector is colonized, and a protoplanet's 6 VP are not gained | LF p.15 | tested |
| LF-SHIP-72 | For the rest of the game such an artifact counts for all purposes as a mine on asteroids or on a protoplanet | LF p.15 | tested |
| LF-SHIP-73 | Artifact: 1 knowledge and 1 ore in each income phase | LF art Boards/Artifacts/1k1o.webp | tested |
| LF-SHIP-74 | Artifact: 2 power tokens in each income phase, placed in area III | LF p.15; LF art Boards/Artifacts/pwt.webp | tested |

### Boards

| Id | Rule | Source | Status |
|----|------|--------|--------|
| LF-BOARD-01 | The scoring board extension lies below the scoring board with one more advanced tech tile, drawn at random from the same tiles as the six of the research board: seven different tiles | LF p.5; LF p.3 | tested |
| LF-BOARD-02 | With 2 players and in the solo game the extension shows its side of 25 victory points | LF p.5; LF p.10; LF p.11 | tested |
| LF-BOARD-03 | With 3 or 4 players the extension's side, 25 victory points or 3 Exploration Shuttles, is drawn at random in every game | LF p.5; owner ruling 2026-12-02 | tested |
| LF-BOARD-04 | The adjusted Economy tile lies with a random side up over the income of levels 3 and 4 of the Economy area | LF p.6 | tested |
| LF-BOARD-05 | The extension's advanced tech tile needs no level of a research area: on the side of 25 victory points the player needs at least 25 VP instead | LF p.10; LF art Boards/Overlays/AdvancedTileVP.webp | tested |
| LF-BOARD-06 | On the side of 3 Exploration Shuttles the player needs to have explored 3 different spaceships instead | LF p.10; LF art Boards/Overlays/AdvancedTileShuttles.webp | tested |
| LF-BOARD-07 | The other two conditions hold for the extension's tile: a federation token is flipped to its gray side and one of the player's standard tech tiles is covered; the player then advances in an area of their choice | LF p.10; RB p.13 | tested |
| LF-BOARD-08 | The extension's tile is not refilled: once taken it is gone | LF p.5; RB p.13 | tested |
| LF-BOARD-09 | The six advanced tiles of the research board keep their first condition: level 4 or 5 of their area, whatever the player's VP or shuttles | LF p.10 | tested |
| LF-BOARD-10 | Economy tile, power side: level 3 earns 1 ore and 2 credits and charges 3 power in each income phase; level 4 earns 2 ore and 2 credits and charges 2 power | LF p.6; LF art Boards/Overlays/EconomyPower.webp | tested |
| LF-BOARD-11 | Economy tile, VP side: level 3 earns 1 ore, 3 credits and 1 VP in each income phase; level 4 earns 2 ore, 4 credits and 1 VP | LF p.6; LF art Boards/Overlays/EconomyVP.webp | tested |
| LF-BOARD-12 | The tile covers the income of levels 3 and 4 only: levels 1, 2 and 5 of the Economy area and the 3 power charged on reaching level 3 are as the board prints them | LF p.6; RB p.22 | tested |

### Tiles

| Id | Rule | Source | Status |
|----|------|--------|--------|
| LF-TILE-01 | New booster 1: income of 1 ore; when passing, 3 VP for each Gaiaformer of the player, on the faction board or on a planet, and none for a Gaiaformer used for asteroids | LF p.14; LF art Boards/RoundBoosters/BOOgfm.webp | tested |
| LF-TILE-02 | New booster 2: income of 1 ore; when passing, 1 VP for each planet type colonized | LF p.14; LF art Boards/RoundBoosters/BOOtyp.webp | tested |
| LF-TILE-03 | New booster 3: income of 3 credits; when passing, 2 VP for each deep space sector in which the player has colonized at least one planet | LF p.14; LF art Boards/RoundBoosters/BOOdsp.webp | tested |
| LF-TILE-04 | New booster 4: income of charging 2 power | LF p.14; LF art Boards/RoundBoosters/BOOgpr.webp | tested |
| LF-TILE-05 | New booster 4: special action, start a Gaia project without moving power tokens to the Gaia area; the Transdim planet, in range (Q.I.C. may extend it), becomes a Gaia planet at once, so that the mine and the Gaiaformer's return can follow in the same round; once per round, not combinable with another action | LF p.14 | tested |
| LF-TILE-06 | Round tile: 4 VP for each upgrade to a research lab | LF p.14; LF art Boards/ScoringTiles/RNDlab.webp | tested |
| LF-TILE-07 | Round tile: 3 VP for each mine built in a space sector or a deep space sector the player had not colonized before; interspace tiles are no sectors | LF p.14; LF art Boards/ScoringTiles/RNDsec.webp | tested |
| LF-TILE-08 | Round tile: 3 VP for each mine built on a planet type the player had not colonized before | LF p.14; LF art Boards/ScoringTiles/RNDtyp.webp | tested |
| LF-TILE-09 | When the Automa passes it scores the VP printed at the top of a new round tile, for rounds 1 to 3 and 4 to 6: 4 and 8 (research lab), 3 and 6 (sector), 4 and 6 (planet type) | LF art Boards/ScoringTiles | tested |
| LF-TILE-10 | An asteroid or a protoplanet held through an artifact is a planet type for the round tile about new planet types, and belongs to no sector | LF p.15 | tested |
| LF-TILE-11 | Final tile: most asteroids colonized, the asteroid artifact counting as one; the neutral player ranks at 3 | LF p.15; LF art Boards/FinalScoring/FINast.webp | tested |
| LF-TILE-12 | Final tile: most deep space sectors with at least one colonized planet, the Lost Planet counting as one; the neutral player ranks at 3 | LF p.15; LF art Boards/FinalScoring/FINdsp.webp | tested |
| LF-TILE-13 | Final tile: the longest distance, counted as range, from the player's planetary institute to one of their academies; the neutral player ranks at 8 | LF p.15; LF art Boards/FinalScoring/FINdst.webp | tested |
| LF-TILE-14 | A player without a planetary institute or without an academy scores nothing on the distance tile | LF p.15 | tested |
| LF-TILE-15 | In a Lost Fleet game the neutral player ranks at 6 on the final tile for planet types | LF p.3; LF art Boards/FinalScoring/FINtypLF.webp | tested |
| LF-TILE-16 | Advanced tile: when passing, 2 VP for each asteroid colonized, the asteroid artifact counting as one | LF p.15; LF art Boards/TechTiles/ADVastP.webp | tested |
| LF-TILE-17 | Advanced tile: 6 VP at once for each planetary institute and academy | LF p.15; LF art Boards/TechTiles/ADVpiaV.webp | tested |
| LF-TILE-18 | Advanced tile: 4 VP at once for each deep space sector in which the player has colonized at least one planet | LF p.15; LF art Boards/TechTiles/ADVdspV.webp | tested |
| LF-TILE-19 | Advanced tile: when passing, 2 VP for each deep space sector in which the player has colonized at least one planet | LF art Boards/TechTiles/ADVdspP.webp | tested |
| LF-TILE-20 | Advanced tile: 4 VP each time the player uses a Q.I.C. action | LF art Boards/TechTiles/ADVact.webp | tested |
| LF-TILE-21 | Advanced tile: 2 VP for each terraforming step, however it is taken | LF art Boards/TechTiles/ADVter.webp | tested |
| LF-TILE-22 | The new round boosters, round scoring tiles, final scoring tiles and advanced tech tiles are shuffled in with those of the base game; a base game uses none of them | LF p.3 | tested |

### Base factions

| Id | Rule | Source | Status |
|----|------|--------|--------|
| LF-BASE-01 | With the expansion the Ivits start with 2 power tokens in area I and 2 in area II | LF p.8; LF art Races/Exploration/Ivits.webp | tested |
| LF-BASE-02 | With the expansion the Bescods start with 3 knowledge | LF p.8; LF art Races/Exploration/Bescods.webp | tested |
| LF-BASE-03 | With the expansion the Lantids gain 1 power token as income, placed in area I | LF p.8; LF art Races/Exploration/Lantids.webp | tested |
| LF-BASE-04 | Every other starting value and income of a base faction is the one its faction board prints | LF p.8; LF art Races/Exploration | tested |
| LF-BASE-05 | With the expansion the Xenos may, as a free action, spend 1 ore to gain 1 power token placed in area III | LF p.11; LF art Races/Exploration/Xenos.webp | tested |
| LF-BASE-06 | With the expansion the Gleens have a special action, once a round: one "Build a Mine", "Start a Gaia Project" or "Explore a Lost Fleet Spaceship" with their basic range 2 higher | LF p.11; LF art Races/Exploration/Gleens.webp | tested |
| LF-BASE-07 | The Gleens' special action cannot be combined with another action, and the usual rules of the action it gives still apply | LF p.11 | tested |
| LF-BASE-08 | With the expansion and fewer than 4 players the Lantids' adjustment tile covers the ability of their planetary institute: its solo/2-player side with 2 players and in the solo game, its 3-player side with 3; with 4 players the board's own ability stands | LF p.8 | tested |
| LF-BASE-09 | Solo/2-player side: with the institute the Lantids gain 2 knowledge when they build a mine on a planet another player colonized and when they build a mine on a planet of their home type | LF p.8; LF art Boards/Overlays/LantidsInstitute2P.webp | tested |
| LF-BASE-10 | 3-player side: with the institute a mine on a planet another player colonized gives the Lantids 2 knowledge and charges 1 power | LF p.8; LF art Boards/Overlays/LantidsInstitute3P.webp | tested |

### New factions

| Id | Rule | Source | Status |
|----|------|--------|--------|
| LF-FACTION-01 | The new factions come in two colours: the Darkanians and the Tinkeroids are pink, the Moweyds and the Space Giants turquoise; the two of a colour share a faction board, so a game holds at most one of them | LF p.7; LF p.16; LF art Races/Boards_original | tested |
| LF-FACTION-02 | The Darkanians start with 15 credits, 7 ore, 3 knowledge and 2 Q.I.C., at level 1 of Navigation and of Economy, with 4 power tokens in area I and 2 in area II | LF art Races/Boards_original/Darkanians.webp (cut: credits, ore and knowledge from the other implementation, for the owner to confirm); RB p.6 | tested |
| LF-FACTION-03 | The Tinkeroids start with 15 credits, 4 ore, 2 knowledge and 1 Q.I.C., at level 1 of Science, with 4 power tokens in area I and 2 in area II | LF art Races/Boards_original/Tinkeroids.webp; RB p.6 | tested |
| LF-FACTION-04 | The Moweyds start with 15 credits, 6 ore, 5 knowledge and 2 Q.I.C., at level 1 of Gaia Project with its Gaiaformer, with 4 power tokens in area I and 4 in area II | LF art Races/Boards_original/Moweyds.webp (cut: credits, ore and knowledge from the other implementation, for the owner to confirm); RB p.6 | tested |
| LF-FACTION-05 | The Space Giants start with 15 credits, 6 ore, 3 knowledge and 2 Q.I.C., at level 1 of Navigation, with 4 power tokens in area I and 4 in area II | LF art Races/Boards_original/SpaceGiants.webp; RB p.6 | tested |
| LF-FACTION-06 | A new faction's income is its board's: 1 ore and 1 knowledge, the ore of its mines, and the income of its starting levels | LF art Races/Boards_original; RB p.10 | tested |
| LF-FACTION-07 | A new faction's planetary institute gives 4 power and 1 power token, the Space Giants' 6 power and 1 power token | LF art Races/Boards_original | tested |
| LF-FACTION-08 | The Darkanians and the Tinkeroids start on an asteroid, the Moweyds and the Space Giants on a protoplanet; another planet is refused | LF p.7; LF p.13 | tested |
| LF-FACTION-09 | The Tinkeroids start with their planetary institute, the other three with 1 mine | LF p.7; LF p.13 | tested |
| LF-FACTION-10 | The first structures are placed in 3 stages: the base factions except the Ivits place their 2 or 3 mines as usual, then the new factions place their structure in turn order from the first player, then the Ivits their planetary institute | LF p.8 | tested |
| LF-FACTION-11 | Making a standard planet habitable costs the Darkanians 1 terraforming step | LF p.13; LF art Races/Boards_original/Darkanians.webp | tested |
| LF-FACTION-12 | Making a standard planet habitable costs the Space Giants 2 terraforming steps | LF p.13; LF art Races/Boards_original/SpaceGiants.webp | tested |
| LF-FACTION-13 | Making a Gaia planet habitable costs the Darkanians, the Tinkeroids and the Space Giants 2 Q.I.C., the Moweyds 1 | LF p.13; LF art Races/Boards_original | tested |
| LF-FACTION-14 | The Moweyds and the Tinkeroids need 3 terraforming steps for the three standard planet types of their board and 1 step for the other four | LF p.7; LF p.13 | tested |
| LF-FACTION-15 | The terraforming board's row of seven colours is laid at random before the factions are chosen | LF p.8 | tested |
| LF-FACTION-16 | The Moweyds and the Tinkeroids take the colour of every base faction in the game, then, in turn order, fill their three spaces with the first colours left on the row; with both in the game each takes every base faction's colour | LF p.8 | tested |
| LF-FACTION-17 | The Darkanians' planetary institute: the first time they colonize a planet in a space or deep-space sector they gain 2 credits and 1 knowledge; interspace tiles are no sectors | LF p.13 | tested |
| LF-FACTION-18 | The Space Giants' special action, once a round: one "Build a Mine" with 2 free terraforming steps, a third paid in ore if needed | LF p.11; LF p.13; LF art Races/Exploration/SpaceGiants.webp | tested |
| LF-FACTION-19 | The Space Giants' planetary institute gives one tech tile of their choice at once, by the rules of "Upgrade Existing Structures", once | LF p.13 | tested |
| LF-FACTION-20 | The Moweyds' planetary institute: once a round, as an action, one of their 6 power rings on a planet of theirs without one; the structure's power value rises by 2 | LF p.2; LF p.13 | tested |
| LF-FACTION-21 | The Tinkeroids choose one of their tinkering tiles at the start of each round, three for rounds 1-3 and three for rounds 4-6, each used once and removed at the end of its round | LF p.2; LF p.13; LF art Races/Tinkering | tested |
| LF-FACTION-22 | The Tinkeroids' planetary institute: once a round, the action of their current tinkering tile as an action | LF p.13 | tested |

### Automa

| Id | Rule | Source | Status |
|----|------|--------|--------|
| LF-AUTOMA-01 | In a Lost Fleet game the Automa starts with 0 VP at Automalein, 15 at Automa, 20 at Automächtig, 25 at Ultoma and 10 at Alptrauma; the levels change its deck as in the base game | LF p.12 | tested |
| LF-AUTOMA-02 | When the support card names the final scoring tile "most asteroids", the Automa's mine prefers (i) asteroids, then (ii) the planets closest to an uncolonized asteroid, in its tiebreak 3b | LF p.12 | tested |
| LF-AUTOMA-03 | When the support card names the final scoring tile "most deep space sectors", the Automa's mine prefers (i) planets in deep space sectors where it has no colonized planet, then (ii) the planets closest to an uncolonized planet in such a sector, in its tiebreak 3b | LF p.12 | tested |
| LF-AUTOMA-04 | With the final scoring tile for the longest distance between the planetary institute and an academy in play, the Automa upgrading a mine to a trading station, once it has its planetary institute and no academy, takes the mine farthest from its institute, before the base game's tiebreaks; the Firaks' faction action too | LF p.12; author's call 3 | tested |
| LF-AUTOMA-05 | With that tile in play, the Automa upgrading a trading station to a research lab takes the trading station farthest from its planetary institute, before the base game's tiebreaks; the Firaks' faction action too | LF p.12; author's call 3 | tested |
