using System;
using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.Abstractions;
using GaiaProject.Engine.Logic.Entities;
using GaiaProject.Engine.Logic.Entities.Effects;
using GaiaProject.Engine.Logic.Entities.Effects.Costs;
using GaiaProject.Engine.Logic.Entities.Effects.Gains;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Logic.Utils;
using GaiaProject.Engine.Model;
using GaiaProject.Engine.Model.Actions;
using GaiaProject.Engine.Model.Board;
using GaiaProject.Engine.Model.Decisions;

namespace GaiaProject.Engine.Logic.ActionHandlers.Rounds
{
	/// <summary>
	/// Takes one artifact from the Twilight, as the action of a turn, for 6 power tokens discarded from the areas I to III
	/// (LF p.9), and gives what the artifact gives (LF p.15; LF art Boards/Artifacts).
	/// </summary>
	public class ExamineArtifactActionHandler : ActionHandlerBase<ExamineArtifactAction>
	{
		private const string Source = "Artifact";

		private ShipState _twilight;
		private PowerTokensCost _cost;
		private bool _canPayCost;

		// A rollback replays stored moves without validating them, after this has run: nothing here may throw for a move
		// Validate refuses: a game without ships or without the Twilight, outside the rounds, an artifact that lies nowhere
		protected override void InitializeImpl(GaiaProjectGame game, ExamineArtifactAction action)
		{
			if (game.CurrentPhaseId != GamePhase.Rounds)
			{
				return;
			}
			_twilight = LostFleetRules.Ship(game, Spaceship.Twilight);
			if (_twilight == null)
			{
				return;
			}
			// The author's call 1: area I first, then II, then III, the Taklons' brainstone last
			_cost = PowerTokensCost.Remove(ArtifactRules.PowerTokensToExamine, Player);
			_canPayCost = ResourceUtils.CanPayCost(_cost, new ActionContext(action, game), out _);
		}

		protected override List<Effect> HandleImpl(GaiaProjectGame game, ExamineArtifactAction action)
		{
			var effects = new List<Effect> { _cost, new ArtifactTakenEffect(action.Artifact) };
			PendingDecision decision = null;
			var state = Player.State;
			switch (action.Artifact)
			{
				case ArtifactType.Income1Knowledge1Ore:
				case ArtifactType.IncomePowerTokensInAreaThree:
					// Nothing at once: an income from the next income phase on (LF p.15), counted once the artifact is the player's
					effects.Add(new IncomeVariationEffect(IncomeSource.Artifact));
					break;
				case ArtifactType.Immediate3Credits3Ores:
					effects.Add(new ResourcesGain(new Resources { Credits = 3, Ores = 3 }, Source));
					break;
				case ArtifactType.Immediate3Knowledge1Qic:
					effects.Add(new ResourcesGain(new Resources { Knowledge = 3, Qic = 1 }, Source));
					break;
				case ArtifactType.Immediate5Credits2Ores:
					effects.Add(new ResourcesGain(new Resources { Credits = 5, Ores = 2 }, Source));
					break;
				case ArtifactType.AsteroidMine:
				case ArtifactType.ProtoplanetMine:
					AddMineArtifact(game, effects, ArtifactRules.PlanetOf(action.Artifact).Value);
					break;
				case ArtifactType.Immediate3PointsPerDeepSpaceSector:
					AddPoints(effects, 3 * LostFleetRules.DeepSpaceSectorsColonizedBy(game, Player.Id));
					break;
				case ArtifactType.RescoreFederationToken:
					{
						// LF p.13, as the Twilight's Q.I.C. action: with all the token's immediate effects, its mine or its tech tile included
						var (again, choice) = FederationTokenUtils.RescoreOwnToken(Player, game);
						effects.AddRange(again);
						decision = choice;
						break;
					}
				case ArtifactType.Immediate3PointsPerGaiaformationLevel:
					AddPoints(effects, 3 * Steps(ResearchTrackType.Gaiaformation));
					break;
				case ArtifactType.Immediate3PointsPlus1PerPlanetType:
					AddPoints(effects, 3 + state.KnownPlanetTypes.Count);
					break;
				case ArtifactType.Immediate3PointsPerScienceLevel:
					AddPoints(effects, 3 * Steps(ResearchTrackType.Science));
					break;
				case ArtifactType.Immediate3PointsPerAreaAtLevel3:
					AddPoints(effects, 3 * state.ResearchAdvancements.Count(a => a.Steps >= 3));
					break;
				default:
					throw new ArgumentOutOfRangeException(nameof(action), $"Artifact {action.Artifact} not handled");
			}
			effects.Add(new PendingDecisionEffect(decision ?? new PerformConversionOrPassTurnDecision()));
			return effects;
		}

		protected override (bool isValid, string errorMessage) Validate(GaiaProjectGame game, ExamineArtifactAction action)
		{
			if (game.CurrentPhaseId != GamePhase.Rounds)
			{
				return (false, "An artifact can only be examined during the rounds.");
			}
			if (_twilight == null)
			{
				return (false, "The Twilight is not part of this game.");
			}
			if (!LostFleetRules.HasShuttleOn(_twilight, Player.Id))
			{
				return (false, "You need an Exploration Shuttle on the Twilight to examine an artifact.");
			}
			if (!ArtifactRules.OnTheTwilight(game).Contains(action.Artifact))
			{
				return (false, "This artifact is not on the Twilight.");
			}
			if (!_canPayCost)
			{
				return (false, $"You need {ArtifactRules.PowerTokensToExamine} power tokens in your power areas to discard for an artifact.");
			}
			// The author's call 3: an artifact whose effect cannot be carried out at all is refused before anything is paid
			if (action.Artifact == ArtifactType.RescoreFederationToken && Player.State.FederationTokens.Count == 0)
			{
				return (false, "You have no federation token to score again.");
			}
			return (true, null);
		}

		/// <summary>
		/// The artifacts the player can take now: those Validate accepts, so that what the views offer is what a posted action
		/// is allowed to do. It changes nothing in the game and never throws; none without the Twilight or outside the rounds.
		/// </summary>
		public static IReadOnlyList<ArtifactType> ExaminableArtifacts(GaiaProjectGame game, PlayerInGame player)
		{
			if (game.CurrentPhaseId != GamePhase.Rounds || player.State == null)
			{
				return Array.Empty<ArtifactType>();
			}
			return ArtifactRules.OnTheTwilight(game)
				.Where(artifact =>
				{
					var action = new ExamineArtifactAction { Artifact = artifact, PlayerId = player.Id };
					var handler = new ExamineArtifactActionHandler { Game = game, Player = player };
					handler.InitializeImpl(game, action);
					return handler.Validate(game, action).isValid;
				})
				.ToList();
		}

		/// <summary>
		/// LF p.15: 7 VP, and "as if you are currently building a mine" on the artifact's planet: what building a mine scores,
		/// and the Geodens' knowledge for a new planet type, as ColonizePlanetActionHandler gives them. Nothing else of a mine:
		/// none is placed or leaves the faction board, no sector is colonized ("not allocated to a particular sector"), no 6 VP
		/// of a protoplanet, no Gaiaformer, no income, no power for the neighbours. ArtifactTakenEffect adds the planet type.
		/// </summary>
		private void AddMineArtifact(GaiaProjectGame game, List<Effect> effects, PlanetType planet)
		{
			effects.Add(new PointsGain(ArtifactRules.PointsOfAMineArtifact, Source));
			effects.AddRange(PointUtils.GetPointsForBuildingStructure(BuildingType.Mine, Player.Id, planet, game));
			if (Player.RaceId == Race.Geodens && Player.State.Buildings.PlanetaryInstitute && !Player.State.KnownPlanetTypes.Contains(planet))
			{
				effects.Add(new ResourcesGain(new Resources { Knowledge = 3 }, "Planetary Institute"));
			}
		}

		/// <summary>A gain of 0 VP is not added, so that the log shows none.</summary>
		private static void AddPoints(List<Effect> effects, int points)
		{
			if (points > 0)
			{
				effects.Add(new PointsGain(points, Source));
			}
		}

		private int Steps(ResearchTrackType track)
		{
			return Player.State.ResearchAdvancements.Single(a => a.Track == track).Steps;
		}
	}
}
