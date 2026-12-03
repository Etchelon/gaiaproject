using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Decisions;
using GaiaProject.Engine.Model.Players;
using Rules.Test.Federations;
using Rules.Test.Scenario;
using Rules.Test.Technology;
using Xunit;
using static Rules.Test.Scenario.RuleSteps;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// The federation token of a spaceship (LF p.10) and the eight new tokens (LF p.15; LF art Boards/Federations). The games
	/// are those of Federations/FederationSteps on the board of Boards.LostFleet in round 1, the Terrans playing first: their
	/// starting mines stand on 1-7 and 3-16, the Taklons' on 1-6 and 2-11. The federation is FederationSteps': a planetary
	/// institute on 3-16 and trading stations on 3-18 and 3-12 (shortcuts), joined by a satellite on the empty space 3-14,
	/// which discards 1 power token (RB p.14); sector 3 lies unrotated on this board. With 2 players the Twilight holds the
	/// token ShipTechnologyTile, the T F Mars ShipMineWith3Steps, the Eclipse ShipMineAnyRange (Boards.LostFleetShips); a
	/// token a test needs on the Eclipse is put there by editing the stored game, and so is a shuttle on a ship. Distances
	/// from the Terrans' planets after the federation (1-7, 3-12, 3-16, 3-18), read from the board: the Terra planet
	/// 6outlined-7 and the Oxide planet 5outlined-10 are 5 spaces away (no Terra planet lies farther), the Gaia planet
	/// 5outlined-6 6 spaces, the protoplanet 15a-1 7 spaces, the asteroids 14b-2 8 spaces; the Desert planet 1-8 and the
	/// Swamp planet 4-12 3 spaces; the Titanium planet 4-0 and the asteroids I2-0 are next to 3-16; the Gaia planet 3-6 is
	/// 2 spaces away. The Terrans take 1 step to an Ice or Oxide planet, 2 to a Titanium one, 3 to a Desert or Swamp one, at
	/// 3 ore a step (RB p.11 and their faction board).
	/// </summary>
	public class ShipFederationTokenTests
	{
		/// <summary>A Terra planet 5 spaces from the Terrans' planets: no step, and out of their reach without 2 Q.I.C.</summary>
		private const string FarTerra = "6outlined-7";
		/// <summary>An Oxide planet 5 spaces from the Terrans' planets: 1 step.</summary>
		private const string FarOxide = "5outlined-10";
		/// <summary>A printed Gaia planet 6 spaces from the Terrans' planets.</summary>
		private const string FarGaia = "5outlined-6";
		/// <summary>A protoplanet 7 spaces from the Terrans' planets.</summary>
		private const string FarProtoplanet = "15a-1";
		/// <summary>Asteroids 8 spaces from the Terrans' planets.</summary>
		private const string FarAsteroids = "14b-2";
		/// <summary>A Desert planet 3 spaces from the Terrans' planets: 3 steps.</summary>
		private const string Desert = "1-8";
		/// <summary>A Swamp planet 3 spaces from the Terrans' planets: 3 steps.</summary>
		private const string Swamp = "4-12";
		/// <summary>A Titanium planet next to the Terrans' 3-16: 2 steps.</summary>
		private const string Titanium = "4-0";
		/// <summary>Asteroids next to the Terrans' 3-16.</summary>
		private const string Asteroids = "I2-0";
		/// <summary>A printed Gaia planet 2 spaces from the Terrans' 3-16.</summary>
		private const string GaiaPlanet = "3-6";

		[Fact]
		[Trait("Rule", "LF-SHIP-45")]
		public void AShuttleOnAShipAddsItsTokenToTheChoice()
		{
			// LF p.10: with a shuttle on the Eclipse the Terrans may take the token there when they form a federation
			var g = Ready(Start(), Spaceship.Eclipse);
			g.Expect("tokens in reach of the Terrans", "ShipMineAnyRange", InReach(g, Race.Terrans));
			g.Expect("tokens in reach of the Taklons", "", InReach(g, Race.Taklons));
			var supply = SupplyPiles(g);

			g.Play(Race.Terrans, Federation(FederationTokenType.ShipMineAnyRange));
			g.Expect("Terrans' tokens", "ShipMineAnyRange", Tokens(g, Race.Terrans));
			g.Expect("the Eclipse's token", null, Ship(g, Spaceship.Eclipse).FederationToken);
			g.Expect("the supply's piles", supply, SupplyPiles(g));
			g.Expect("tokens in reach of the Terrans after the federation", "", InReach(g, Race.Terrans));
			g.Expect("tokens in reach of the Taklons after the federation", "", InReach(g, Race.Taklons));
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-45")]
		public void TheTokenIsThereOnceAndForAShuttleOnly()
		{
			// LF p.10: only with a shuttle on that spaceship
			var g = WithBaseStructures(Start());
			var refusal = g.Refuses(Race.Terrans, Federation(FederationTokenType.ShipMineAnyRange), "Exploration Shuttle");
			g.Expect("refused without an exception", true, refusal.Clean);
			g.Expect("the Eclipse's token", FederationTokenType.ShipMineAnyRange, Ship(g, Spaceship.Eclipse).FederationToken);
			g.Play(Race.Terrans, Federation(FederationTokenType.Credits));
			g.Expect("Terrans' tokens", "Credits", Tokens(g, Race.Terrans));

			// LF p.10: "and there is still a Federation token there": once another player took it, it is gone
			var taken = Ready(Start(), Spaceship.Eclipse).EditGame(game => Ship(game, Spaceship.Eclipse).FederationToken = null);
			var gone = taken.Refuses(Race.Terrans, Federation(FederationTokenType.ShipMineAnyRange), "not available");
			taken.Expect("refused without an exception", true, gone.Clean);
		}

		[Theory]
		[Trait("Rule", "LF-SHIP-46")]
		[InlineData(FederationTokenType.ShipCredits)]
		[InlineData(FederationTokenType.ShipKnowledge)]
		[InlineData(FederationTokenType.ShipOresQic)]
		[InlineData(FederationTokenType.ShipPowerTokens)]
		[InlineData(FederationTokenType.ShipPoints)]
		[InlineData(FederationTokenType.ShipTechnologyTile)]
		[InlineData(FederationTokenType.ShipMineAnyRange)]
		[InlineData(FederationTokenType.ShipMineWith3Steps)]
		public void EveryNewTokenHasAGreenSide(FederationTokenType token)
		{
			// LF p.15: "Unlike the 12-point Federation tokens in the base game, this token also has a green side"
			var g = Formed(token);
			var taken = g.Player(Race.Terrans).State.FederationTokens.Single();
			g.Expect("Terrans' token", token, taken.Type);
			g.Expect("Terrans' token gray side up", false, taken.UsedForTechOrAdvancedTile);

			// RB p.14: the base 12 VP token is gray on both sides
			var points = WithBaseStructures(Start());
			points.Play(Race.Terrans, Federation(FederationTokenType.Points));
			points.Expect("Terrans' 12 VP token gray side up", true, points.Player(Race.Terrans).State.FederationTokens.Single().UsedForTechOrAdvancedTile);
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-47")]
		public void EightPointsAndEightCredits()
		{
			// LF art Boards/Federations/FEDlfCre.webp
			ExpectRewards(FederationTokenType.ShipCredits, new Rewards(8, 0, 8, 0, 0, 0));
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-48")]
		public void FourPointsAndFourKnowledge()
		{
			// LF art Boards/Federations/FEDlfKnw.webp
			ExpectRewards(FederationTokenType.ShipKnowledge, new Rewards(4, 0, 0, 4, 0, 0));
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-49")]
		public void FourPointsTwoOreAndAQic()
		{
			// LF art Boards/Federations/FEDlfOre.webp
			ExpectRewards(FederationTokenType.ShipOresQic, new Rewards(4, 2, 0, 0, 1, 0));
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-50")]
		public void SevenPointsAndTwoTokensInAreaThree()
		{
			// LF art Boards/Federations/FEDlfPwt.webp: 7 VP and 2 new tokens in the bowl "III". The satellite discards a token
			// from area I (RB p.14), so 2, 3, 1 become 1, 3, 1; the token adds 2 in area III
			var g = Ready(Start(), Spaceship.Eclipse)
				.EditGame(game => PutOnTheEclipse(game, FederationTokenType.ShipPowerTokens))
				.Edit(Race.Terrans, state => SetPower(state, 2, 3, 1));
			var points = g.Player(Race.Terrans).State.Points;
			g.Play(Race.Terrans, Federation(FederationTokenType.ShipPowerTokens));
			g.Expect("Terrans' VP gained", 7, g.Player(Race.Terrans).State.Points - points);
			ExpectPower(g, Race.Terrans, 1, 3, 3);
			g.Expect("Terrans' tokens in the Gaia area", 0, g.Player(Race.Terrans).State.Resources.Power.GaiaArea);
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-51")]
		public void TwelvePoints()
		{
			// LF p.15; LF art Boards/Federations/FEDlfVps.webp
			ExpectRewards(FederationTokenType.ShipPoints, new Rewards(12, 0, 0, 0, 0, 0));
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-52")]
		public void TheTechTileTokenGivesATileOfTheirChoice()
		{
			// LF p.15: "1 Tech tile of your choice. The same rules apply as for the action 'Upgrade Existing Structures'". The
			// Twilight holds this token
			var g = Ready(Start(), Spaceship.Twilight);
			g.Play(Race.Terrans, Federation(FederationTokenType.ShipTechnologyTile));
			g.Expect("Terrans decision after the federation", PendingDecisionType.ChooseTechnologyTile, Decision(g));
			// RB p.13 (TILE-STD-03): a tile under a research area advances there
			var level = ResearchLevel(g, Race.Terrans, ResearchTrackType.Economy);
			var tile = ChooseTileBelow(g, Race.Terrans, ResearchTrackType.Economy);
			g.Expect("Terrans' tech tiles", tile.ToString(), TechTiles(g));
			g.Expect("Terrans level in Economy", level + 1, ResearchLevel(g, Race.Terrans, ResearchTrackType.Economy));
			g.Expect("Terrans decision after the tile", PendingDecisionType.PerformConversionOrPassTurn, Decision(g));

			// LF p.10: a ship's tile too, with a shuttle there, and then the research step of the player's choice
			var range = Ready(WithShuttle(Start(), Race.Terrans, Spaceship.Eclipse), Spaceship.Twilight);
			range.Play(Race.Terrans, Federation(FederationTokenType.ShipTechnologyTile));
			range.Play(Race.Terrans, TechSteps.Standard(StandardTechnologyTileType.PassiveRange1));
			range.Expect("Terrans' tech tiles", "PassiveRange1", TechTiles(range));
			range.Expect("Terrans decision after the range tile", PendingDecisionType.FreeTechnologyStep, Decision(range));

			// The author's call 1: the mine tile's mine comes after its research step, once
			var mine = Ready(WithShuttle(Start(), Race.Terrans, Spaceship.TFMars), Spaceship.Twilight);
			mine.Play(Race.Terrans, Federation(FederationTokenType.ShipTechnologyTile));
			mine.Play(Race.Terrans, TechSteps.Standard(StandardTechnologyTileType.ImmediateMineWith2Steps));
			mine.Expect("Terrans decision after the mine tile", PendingDecisionType.FreeTechnologyStep, Decision(mine));
			mine.Expect("Terrans' temporary steps before the research step", null, mine.Player(Race.Terrans).State.TempTerraformationSteps);
			mine.Play(Race.Terrans, new ResearchTechnologyAction { TrackId = ResearchTrackType.Economy });
			ExpectDue(mine, GrantedMine.TwoFreeSteps, 2);
			mine.Play(Race.Terrans, Mine(Titanium));
			mine.Expect("Terrans' owed mine after the mine", null, mine.Player(Race.Terrans).State.OwedMine);
			mine.Expect("moves the Terrans are left with after the mine", "", Moves(mine));
			mine.Expect("Terrans decision after the mine", PendingDecisionType.PerformConversionOrPassTurn, Decision(mine));
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-53")]
		public void TheRangeTokenGivesAMineAnywhere()
		{
			// LF p.15: "a 'Build a Mine' action of limitless range and without paying the cost for that mine". A Terra planet
			// takes no step: nothing is spent
			var g = AtTheRangeMine().Edit(Race.Terrans, state => Purse(state, ore: 0, credits: 0, qic: 0));
			ExpectDue(g, GrantedMine.AnyRange, null);
			var before = g.Player(Race.Terrans).State.Resources.Clone();
			g.Play(Race.Terrans, Mine(FarTerra));
			g.Expect("structure on 6outlined-7", BuildingType.Mine, g.Hex(FarTerra).Buildings.Single().Type);
			ExpectSpent(g, before, ore: 0, credits: 0, qic: 0);
			g.Expect("Terrans' owed mine after the mine", null, g.Player(Race.Terrans).State.OwedMine);

			// The planet is out of the Terrans' basic reach: an ordinary mine there, paid for (1 ore and 2 credits, RB p.11) but
			// without an owed mine and without the 2 Q.I.C. its 5 spaces call for, is refused
			var basic = WithBaseStructures(Start()).Edit(Race.Terrans, state => Purse(state, ore: 1, credits: 2, qic: 0));
			basic.Expect("Terrans' owed mine before the ordinary mine", null, basic.Player(Race.Terrans).State.OwedMine);
			basic.Expect("refused without an exception", true, basic.Refuses(Race.Terrans, Mine(FarTerra), "out of range").Clean);

			// "You still use ore to pay for any terraforming steps": 1 step to Oxide, 3 ore
			var oxide = AtTheRangeMine().Edit(Race.Terrans, state => Purse(state, ore: 2, credits: 0, qic: 0));
			oxide.Expect("refused without an exception", true, oxide.Refuses(Race.Terrans, Mine(FarOxide), "You do not have the required 3 ores").Clean);
			oxide.Edit(Race.Terrans, state => state.Resources.Ores = 3);
			var oxideBefore = oxide.Player(Race.Terrans).State.Resources.Clone();
			oxide.Play(Race.Terrans, Mine(FarOxide));
			ExpectSpent(oxide, oxideBefore, ore: 3, credits: 0, qic: 0);

			// "For Gaia planets, you must pay the required number of Q.I.C.s": 1 (RB p.11)
			var gaia = AtTheRangeMine().Edit(Race.Terrans, state => Purse(state, ore: 0, credits: 0, qic: 0));
			gaia.Expect("refused without an exception", true, gaia.Refuses(Race.Terrans, Mine(FarGaia), "qic").Clean);
			gaia.Edit(Race.Terrans, state => state.Resources.Qic = 1);
			var gaiaBefore = gaia.Player(Race.Terrans).State.Resources.Clone();
			gaia.Play(Race.Terrans, Mine(FarGaia));
			ExpectSpent(gaia, gaiaBefore, ore: 0, credits: 0, qic: 1);

			// The author's call 3: a protoplanet's 3 steps are paid in ore, and its 6 VP gained (LF p.10)
			var proto = AtTheRangeMine().Edit(Race.Terrans, state => Purse(state, ore: 9, credits: 0, qic: 0));
			var protoBefore = proto.Player(Race.Terrans).State.Resources.Clone();
			var protoPoints = proto.Player(Race.Terrans).State.Points;
			proto.Play(Race.Terrans, Mine(FarProtoplanet));
			ExpectSpent(proto, protoBefore, ore: 9, credits: 0, qic: 0);
			proto.Expect("Terrans' VP gained", 6, proto.Player(Race.Terrans).State.Points - protoPoints);

			// The author's call 3: asteroids take an available Gaiaformer, which is retired (LF p.10). The Terrans start with
			// one (level 1 of Gaia Project): it is locked first
			var asteroids = AtTheRangeMine().Edit(Race.Terrans, state => state.Gaiaformers.ForEach(gf =>
			{
				gf.Unlocked = false;
				gf.Available = false;
			}));
			asteroids.Expect("refused without an exception", true, asteroids.Refuses(Race.Terrans, Mine(FarAsteroids), "Gaiaformer").Clean);
			asteroids.Edit(Race.Terrans, state =>
			{
				var gaiaformer = state.Gaiaformers.First();
				gaiaformer.Unlocked = true;
				gaiaformer.Available = true;
			});
			asteroids.Play(Race.Terrans, Mine(FarAsteroids));
			asteroids.Expect("structure on 14b-2", BuildingType.Mine, asteroids.Hex(FarAsteroids).Buildings.Single().Type);
			asteroids.Expect("Terrans' retired Gaiaformers", 1, asteroids.Player(Race.Terrans).State.Gaiaformers.Count(gf => gf.Retired));
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-54")]
		public void TheTerraformingTokenGivesAMineWithThreeFreeSteps()
		{
			// LF p.15: "up to 3 free terraforming steps and without having to pay the build cost". The T F Mars holds this
			// token. The Terrans' basic range is set to 3, so that the Desert planet is in range without Q.I.C.
			var g = AtTheStepsMine().Edit(Race.Terrans, state =>
			{
				Purse(state, ore: 0, credits: 0, qic: 0);
				state.Range = 3;
			});
			ExpectDue(g, GrantedMine.ThreeFreeSteps, 3);
			var before = g.Player(Race.Terrans).State.Resources.Clone();
			g.Play(Race.Terrans, Mine(Desert));
			g.Expect("structure on 1-8", BuildingType.Mine, g.Hex(Desert).Buildings.Single().Type);
			ExpectSpent(g, before, ore: 0, credits: 0, qic: 0);

			// "You may still spend Q.I.C.s to increase your range": a planet 3 spaces away takes 1 (RB p.11)
			var far = AtTheStepsMine().Edit(Race.Terrans, state => Purse(state, ore: 0, credits: 0, qic: 0));
			far.Expect("refused without an exception", true, far.Refuses(Race.Terrans, Mine(Swamp), "out of range").Clean);
			far.Edit(Race.Terrans, state => state.Resources.Qic = 1);
			var farBefore = far.Player(Race.Terrans).State.Resources.Clone();
			far.Play(Race.Terrans, Mine(Swamp));
			ExpectSpent(far, farBefore, ore: 0, credits: 0, qic: 1);

			// The author's call 2: a mine after free terraforming steps goes neither on asteroids nor on a Gaia planet
			var refused = AtTheStepsMine().Edit(Race.Terrans, state => state.Resources.Qic = 1);
			refused.Expect("refused without an exception", true, refused.Refuses(Race.Terrans, Mine(Asteroids), "Asteroids take no terraforming").Clean);
			refused.Expect("refused without an exception", true, refused.Refuses(Race.Terrans, Mine(GaiaPlanet), "A Gaia planet takes no terraforming").Clean);
			ExpectDue(refused, GrantedMine.ThreeFreeSteps, 3);
		}

		[Fact]
		[Trait("Rule", "LF-SHIP-18")]
		public void TheTwilightScoresAShipsTokenAgainWithItsMineOrItsTile()
		{
			// LF p.13: "you not only gain the victory points and resources again, but also all other immediate effects"
			var steps = OnTheTwilight(FederationTokenType.ShipMineWith3Steps);
			steps.Play(Race.Terrans, UseTheTwilight());
			ExpectDue(steps, GrantedMine.ThreeFreeSteps, 3);

			var tile = OnTheTwilight(FederationTokenType.ShipTechnologyTile);
			tile.Play(Race.Terrans, UseTheTwilight());
			tile.Expect("Terrans decision", PendingDecisionType.ChooseTechnologyTile, Decision(tile));

			var range = OnTheTwilight(FederationTokenType.ShipCredits, FederationTokenType.ShipMineAnyRange);
			range.Play(Race.Terrans, UseTheTwilight());
			range.Expect("Terrans decision", PendingDecisionType.SelectFederationTokenToScore, Decision(range));
			range.Play(Race.Terrans, new RescoreFederationTokenAction { Token = FederationTokenType.ShipMineAnyRange });
			ExpectDue(range, GrantedMine.AnyRange, null);

			// LF art Boards/Federations/FEDlfCre.webp: 8 VP and 8 credits again
			var credits = OnTheTwilight(FederationTokenType.ShipCredits, FederationTokenType.ShipMineAnyRange);
			credits.Play(Race.Terrans, UseTheTwilight());
			var before = credits.Player(Race.Terrans).State.Clone();
			credits.Play(Race.Terrans, new RescoreFederationTokenAction { Token = FederationTokenType.ShipCredits });
			var after = credits.Player(Race.Terrans).State;
			credits.Expect("Terrans' VP gained", 8, after.Points - before.Points);
			credits.Expect("Terrans' credits gained", 8, after.Resources.Credits - before.Resources.Credits);
			credits.Expect("Terrans' owed mine", null, after.OwedMine);
			credits.Expect("Terrans decision", PendingDecisionType.PerformConversionOrPassTurn, Decision(credits));
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TheMineOfATokenMayBeGivenUp()
		{
			// The author's call 1: ending the turn gives the mine up; the token stays the player's
			var g = AtTheRangeMine();
			g.Play(Race.Terrans, new PassTurnAction());
			g.Expect("active player after the turn", Race.Taklons, g.ActiveRace);
			g.Expect("Terrans' tokens", "ShipMineAnyRange", Tokens(g, Race.Terrans));
			g.Expect("Terrans' owed mine", null, g.Player(Race.Terrans).State.OwedMine);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void TheTaklonsBrainstoneComesBackFirstInAreaThree()
		{
			// The author's call 6: a brainstone that left the game comes back as the first of the 2 tokens, as for the base
			// token of power tokens. The Taklons score the token again with the Twilight (3 Q.I.C.)
			var g = WithShuttle(RuleGame.StartLostFleet(Race.Taklons, Race.Terrans).SkipSetupWithDefaults(), Race.Taklons, Spaceship.Twilight)
				.Edit(Race.Taklons, state =>
				{
					state.Resources.Qic = 3;
					state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.ShipPowerTokens));
					SetPower(state, 1, 1, 1);
					state.Resources.Power.Brainstone = PowerPools.BrainstoneLocation.Removed;
				});
			g.Play(Race.Taklons, UseTheTwilight());
			ExpectPower(g, Race.Taklons, 1, 1, 2);
			g.Expect("Taklons' brainstone", PowerPools.BrainstoneLocation.Bowl3, g.Player(Race.Taklons).State.Resources.Power.Brainstone);
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ATokenThatLiesNowhereIsRefused()
		{
			// A base game has no ship token, and no game has a token of an unknown number
			var baseGame = FederationSteps.WithBaseStructures(FederationSteps.Start());
			baseGame.Expect("refused without an exception", true, baseGame.Refuses(Race.Terrans, Federation(FederationTokenType.ShipCredits), "not available").Clean);
			baseGame.Expect("refused without an exception", true, baseGame.Refuses(Race.Terrans, Federation((FederationTokenType)99), "not available").Clean);
			baseGame.Expect("tokens in reach of the Terrans in a base game", "", InReach(baseGame, Race.Terrans));

			var g = Ready(Start(), Spaceship.Eclipse);
			g.Expect("refused without an exception", true, g.Refuses(Race.Terrans, Federation((FederationTokenType)99), "not available").Clean);

			// Ships without a token, as in a game stored before the ships held tokens
			g.EditGame(game => game.BoardState.LostFleet.Ships.ForEach(s => s.FederationToken = null));
			g.Expect("refused without an exception", true, g.Refuses(Race.Terrans, Federation(FederationTokenType.ShipMineAnyRange), "not available").Clean);
			g.Expect("tokens in reach of the Terrans", "", InReach(g, Race.Terrans));
		}

		[Fact]
		[Trait("Kind", "Other")]
		public void ABaseTokenScoresAgainAsBefore()
		{
			// RB p.23: the Q.I.C. action scores the token of 7 VP and 6 credits (RB p.2) again, with no decision after it
			var g = FederationSteps.Start().Edit(Race.Terrans, state =>
			{
				state.FederationTokens.Add(FederationToken.FromBonus(FederationTokenType.Credits));
				state.Resources.Qic = 3;
			});
			var before = g.Player(Race.Terrans).State.Clone();
			g.Play(Race.Terrans, new QicAction { ActionId = QicActionType.RescoreFederationBonus });
			var after = g.Player(Race.Terrans).State;
			g.Expect("Terrans' Q.I.C. spent", 3, before.Resources.Qic - after.Resources.Qic);
			g.Expect("Terrans' VP gained", 7, after.Points - before.Points);
			g.Expect("Terrans' credits gained", 6, after.Resources.Credits - before.Resources.Credits);
			g.Expect("Terrans decision", PendingDecisionType.PerformConversionOrPassTurn, Decision(g));
		}

		/// <summary>
		/// The round scoring tiles are dealt at random: round 1's is set to one that pays for nothing these tests do (no
		/// trading station is built), so that every VP counted is the token's or the planet's.
		/// </summary>
		private static RuleGame Start() => RuleGame.StartLostFleet(Race.Terrans, Race.Taklons).SkipSetupWithDefaults()
			.EditGame(game => game.BoardState.ScoringBoard.ScoringTiles.Single(t => t.RoundNumber == 1).Id = RoundScoringTileType.PointsPerTradingStation3);

		private static RuleGame WithBaseStructures(RuleGame g) => FederationSteps.WithBaseStructures(g);

		/// <summary>The Terrans have the federation's structures and a shuttle on the ship.</summary>
		private static RuleGame Ready(RuleGame g, Spaceship ship) => WithShuttle(WithBaseStructures(g), Race.Terrans, ship);

		/// <summary>The federation of 3-16, 3-18 and 3-12, with a satellite on 3-14, taking the token.</summary>
		private static FormFederationAction Federation(FederationTokenType token) =>
			FederationSteps.Form(new[] { "3-16", "3-18", "3-12" }, new[] { "3-14" }, token);

		/// <summary>The token put on the Eclipse, and the Terrans, with a shuttle there, form the federation taking it.</summary>
		private static RuleGame Formed(FederationTokenType token)
		{
			var g = Ready(Start(), Spaceship.Eclipse).EditGame(game => PutOnTheEclipse(game, token));
			g.Play(Race.Terrans, Federation(token));
			return g;
		}

		/// <summary>The federation formed with the Eclipse's token: its mine of limitless range is due.</summary>
		private static RuleGame AtTheRangeMine() => Formed(FederationTokenType.ShipMineAnyRange);

		/// <summary>With a shuttle on the T F Mars, the federation formed with its token: its mine with 3 free steps is due.</summary>
		private static RuleGame AtTheStepsMine()
		{
			var g = Ready(Start(), Spaceship.TFMars);
			g.Play(Race.Terrans, Federation(FederationTokenType.ShipMineWith3Steps));
			return g;
		}

		/// <summary>The Terrans, with a shuttle on the Twilight and 3 Q.I.C., own only these tokens.</summary>
		private static RuleGame OnTheTwilight(params FederationTokenType[] tokens)
		{
			var g = Start().Edit(Race.Terrans, state =>
			{
				state.Resources.Qic = 3;
				state.FederationTokens.AddRange(tokens.Select(FederationToken.FromBonus));
			});
			return WithShuttle(g, Race.Terrans, Spaceship.Twilight);
		}

		/// <summary>The Twilight's Q.I.C. action (3 Q.I.C.): score a federation token again (LF p.13).</summary>
		private static ShipActionAction UseTheTwilight() => new() { Ship = Spaceship.Twilight, Space = 1 };

		/// <summary>VP and resources a federation gave: power tokens counted in all areas of the power cycle.</summary>
		private record Rewards(int Vp, int Ore, int Credits, int Knowledge, int Qic, int PowerTokens);

		/// <summary>The federation formed with the token gives these rewards: what it changes, less the power token its satellite discards.</summary>
		private static void ExpectRewards(FederationTokenType token, Rewards expected)
		{
			var g = Ready(Start(), Spaceship.Eclipse).EditGame(game => PutOnTheEclipse(game, token));
			var before = g.Player(Race.Terrans).State.Clone();
			g.Play(Race.Terrans, Federation(token));
			var after = g.Player(Race.Terrans).State;
			const int satelliteToken = 1;
			var rewards = new Rewards(
				after.Points - before.Points,
				after.Resources.Ores - before.Resources.Ores,
				after.Resources.Credits - before.Resources.Credits,
				after.Resources.Knowledge - before.Resources.Knowledge,
				after.Resources.Qic - before.Resources.Qic,
				PowerTokens(after) - PowerTokens(before) + satelliteToken);
			g.Expect($"rewards of the {token} token", expected, rewards);
			g.Expect("Terrans decision", PendingDecisionType.PerformConversionOrPassTurn, Decision(g));
		}

		private static int PowerTokens(PlayerState state)
		{
			var power = state.Resources.Power;
			return power.Bowl1 + power.Bowl2 + power.Bowl3 + power.GaiaArea;
		}

		/// <summary>The given mine is the move the Terrans are left with, with its free steps.</summary>
		private static void ExpectDue(RuleGame g, GrantedMine mine, int? steps)
		{
			var terrans = g.Player(Race.Terrans);
			g.Expect("moves the Terrans are left with", "ColonizePlanet,PassTurn", Moves(g));
			g.Expect("Terrans' owed mine", mine, terrans.State.OwedMine);
			g.Expect("Terrans' temporary steps", steps, terrans.State.TempTerraformationSteps);
			g.Expect("Terrans decision", null, Decision(g));
		}

		private static PendingDecisionType? Decision(RuleGame g) => g.Game.ActivePlayer?.Actions.PendingDecision?.Type;

		private static string Moves(RuleGame g) => string.Join(",", g.Player(Race.Terrans).Actions.PossibleActions);

		private static string Tokens(RuleGame g, Race race) => string.Join(",", g.Player(race).State.FederationTokens.Select(t => t.Type));

		private static string TechTiles(RuleGame g) => string.Join(",", g.Player(Race.Terrans).State.StandardTechnologyTiles.Select(t => t.Id));

		private static string InReach(RuleGame g, Race race) => string.Join(",", LostFleetRules.FederationTokensInReach(g.Game, g.Player(race)));

		private static string SupplyPiles(RuleGame g) =>
			string.Join(",", g.Game.BoardState.Federations.Tokens.Select(p => $"{p.Type}:{p.Remaining}"));

		private static void Purse(PlayerState state, int ore, int credits, int qic)
		{
			state.Resources.Ores = ore;
			state.Resources.Credits = credits;
			state.Resources.Qic = qic;
		}

		private static void ExpectSpent(RuleGame g, PlayerResources before, int ore, int credits, int qic)
		{
			var after = g.Player(Race.Terrans).State.Resources;
			g.Expect("Terrans' ore spent", ore, before.Ores - after.Ores);
			g.Expect("Terrans' credits spent", credits, before.Credits - after.Credits);
			g.Expect("Terrans' Q.I.C. spent", qic, before.Qic - after.Qic);
		}

		/// <summary>Puts the race's shuttle on the ship's lowest free space. No rule runs.</summary>
		private static RuleGame WithShuttle(RuleGame g, Race race, Spaceship ship)
		{
			var playerId = g.Player(race).Id;
			return g.EditGame(game =>
			{
				var state = Ship(game, ship);
				state.Shuttles.Add(new ShuttleOnShip { PlayerId = playerId, Space = LostFleetRules.LowestFreeSpace(state) });
			});
		}

		/// <summary>
		/// Puts the token on the Eclipse; a ship that held it takes the Eclipse's, so that the ships' tokens stay all different
		/// (LF p.6). No rule runs.
		/// </summary>
		private static void PutOnTheEclipse(GaiaProjectGame game, FederationTokenType token)
		{
			var eclipse = Ship(game, Spaceship.Eclipse);
			foreach (var other in game.BoardState.LostFleet.Ships.Where(s => s.Id != Spaceship.Eclipse && s.FederationToken == token))
			{
				other.FederationToken = eclipse.FederationToken;
			}
			eclipse.FederationToken = token;
		}

		private static ShipState Ship(GaiaProjectGame game, Spaceship ship) => game.BoardState.LostFleet.Ships.Single(s => s.Id == ship);

		private static ShipState Ship(RuleGame g, Spaceship ship) => Ship(g.Game, ship);

		private static ColonizePlanetAction Mine(string hexId) => new() { TargetHexId = hexId };
	}
}
