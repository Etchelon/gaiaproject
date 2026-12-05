using System;
using System.Linq;
using GaiaProject.Engine.Commands;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Model;
using Rules.Test.Scenario;
using Xunit;

namespace Rules.Test.LostFleet
{
	/// <summary>
	/// The Automa's difficulty levels in the Lost Fleet (LF p.12): "apply the usual deck modifications and also adjust the
	/// Automa's starting victory points". The games are solo games of the Xenos against a Geodens Automa, in the state
	/// creation leaves them. The base values (0 VP at Automalein, 10 at every other level; the decks by level) are the
	/// Automa spec's, §1 and §3, since the base Automa rulebook is not at hand.
	/// </summary>
	public class AutomaDifficultyTests
	{
		[Theory]
		[Trait("Rule", "LF-AUTOMA-01")]
		[InlineData(AutomaDifficulty.Automalein, 0)]
		[InlineData(AutomaDifficulty.Automa, 15)]
		[InlineData(AutomaDifficulty.Automaechtig, 20)]
		[InlineData(AutomaDifficulty.Ultoma, 25)]
		[InlineData(AutomaDifficulty.Alptrauma, 10)]
		public void TheAutomaStartsWithTheVictoryPointsOfItsLevel(AutomaDifficulty level, int vp)
		{
			var g = RuleGame.StartLostFleetSolo(setup => { }, Race.Xenos, Race.Geodens, level);

			g.Expect("the Automa's starting VP", vp, g.Game.GetPlayer(PlayerInGame.AutomaId).State.Points);
			// The control: the person starts with the game's starting VP (RB p.6), whatever the Automa's level
			g.Expect("the person's starting VP", 10, g.Game.GetPlayer(RuleGame.SeatId(1)).State.Points);
		}

		[Theory]
		[Trait("Rule", "LF-AUTOMA-01")]
		// Automa spec §1: Automalein removes card 2 from the game; Automächtig adds card 9 to the starting cards, Ultoma and
		// Alptrauma cards 9 and 15. Automa spec §3: round 1's deck is the starting cards and 1 set-aside card
		[InlineData(AutomaDifficulty.Automalein, 6, false, false, false)]
		[InlineData(AutomaDifficulty.Automa, 7, true, false, false)]
		[InlineData(AutomaDifficulty.Automaechtig, 8, true, true, false)]
		[InlineData(AutomaDifficulty.Ultoma, 9, true, true, true)]
		[InlineData(AutomaDifficulty.Alptrauma, 9, true, true, true)]
		public void TheLevelsChangeTheDeckAsInTheBaseGame(AutomaDifficulty level, int roundOneCards, bool card2InTheGame, bool startsWith9, bool startsWith15)
		{
			var g = RuleGame.StartLostFleetSolo(setup => { }, Race.Xenos, Race.Geodens, level);
			var decks = g.Game.GetPlayer(PlayerInGame.AutomaId).Automa.Decks;

			g.Expect("the cards of round 1's deck", roundOneCards, decks[0].Cards.Count);
			if (card2InTheGame)
			{
				// Round 6's deck holds every starting card
				g.Expect("card 2 in round 6's deck", true, decks[5].Cards.Contains(2));
			}
			else
			{
				g.Expect("card 2 in no deck", true, decks.All(d => !d.Cards.Contains(2)));
			}
			// A card that is not a starting card can still be round 1's set-aside card: only a starting card is asserted
			if (startsWith9)
			{
				g.Expect("card 9 in round 1's deck", true, decks[0].Cards.Contains(9));
			}
			if (startsWith15)
			{
				g.Expect("card 15 in round 1's deck", true, decks[0].Cards.Contains(15));
			}
		}

		[Theory]
		[Trait("Kind", "Other")]
		// Automa spec §1: a base solo game keeps 0 VP at Automalein and 10 at every other level
		[InlineData(AutomaDifficulty.Automalein, 0)]
		[InlineData(AutomaDifficulty.Automa, 10)]
		[InlineData(AutomaDifficulty.Automaechtig, 10)]
		[InlineData(AutomaDifficulty.Ultoma, 10)]
		[InlineData(AutomaDifficulty.Alptrauma, 10)]
		public void ABaseSoloGameKeepsTheBaseStartingVictoryPoints(AutomaDifficulty level, int vp)
		{
			var g = RuleGame.Create(new CreateGameCommand
			{
				PlayerIds = Array.Empty<string>(),
				Options = new GameOptions
				{
					GameName = "Rule test",
					Expansion = Expansion.None,
					FactionSelectionMode = RaceSelectionMode.Random,
					Auction = false,
					RotateSectorsInSetup = false,
					StartingVPs = 10,
					Automa = new AutomaOptions { Faction = Race.Geodens, Difficulty = level },
				},
			}, RuleGame.SeatId(1));

			g.Expect("the Automa's starting VP", vp, g.Game.GetPlayer(PlayerInGame.AutomaId).State.Points);
		}
	}
}
