using System.Collections.Generic;
using System.Linq;
using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Logic.Automa
{
	public enum AutomaStepKind { BuildMine, UpgradeElseBuildMine, FiraksUpgrade, PowerQic, ResearchRandom, ResearchGaiaProject }

	public enum MineTieBreak { None, TransdimPlanet, NearestToPerson }

	public enum AutomaOngoing
	{
		None,
		GeodensFirstPlanetType,
		HadschHallasTradingStation,
		XenosDoublePowerQic,
		FiraksResearchAfterResearchLab
	}

	public sealed record FactionStep(AutomaStepKind Kind, int? Range = null, MineTieBreak TieBreak = MineTieBreak.None);

	public sealed record FactionCard(
		Race Race,
		ResearchTrackType? SetupTrack,
		int StartingMines,
		IReadOnlyList<FactionStep> Steps,
		int Vp,
		AutomaOngoing Ongoing,
		int OngoingVp);

	public static class AutomaFactions
	{
		public static IReadOnlyList<FactionCard> All { get; } = new List<FactionCard>
		{
			new(Race.Terrans, ResearchTrackType.Gaiaformation, 2,
				new[] { new FactionStep(AutomaStepKind.ResearchGaiaProject), new FactionStep(AutomaStepKind.BuildMine, 4, MineTieBreak.TransdimPlanet) },
				2, AutomaOngoing.None, 0),
			new(Race.Geodens, ResearchTrackType.Terraformation, 2,
				new[] { new FactionStep(AutomaStepKind.ResearchRandom), new FactionStep(AutomaStepKind.PowerQic) },
				1, AutomaOngoing.GeodensFirstPlanetType, 2),
			new(Race.HadschHallas, ResearchTrackType.Economy, 2,
				new[] { new FactionStep(AutomaStepKind.UpgradeElseBuildMine, 3) },
				1, AutomaOngoing.HadschHallasTradingStation, 3),
			new(Race.Xenos, ResearchTrackType.ArtificialIntelligence, 3,
				new[] { new FactionStep(AutomaStepKind.BuildMine, 2), new FactionStep(AutomaStepKind.PowerQic) },
				2, AutomaOngoing.XenosDoublePowerQic, 0),
			new(Race.Itars, null, 2,
				new[] { new FactionStep(AutomaStepKind.PowerQic), new FactionStep(AutomaStepKind.PowerQic) },
				4, AutomaOngoing.None, 0),
			new(Race.Taklons, null, 2,
				new[] { new FactionStep(AutomaStepKind.BuildMine, 3, MineTieBreak.NearestToPerson), new FactionStep(AutomaStepKind.PowerQic) },
				2, AutomaOngoing.None, 0),
			new(Race.Firaks, null, 2,
				new[] { new FactionStep(AutomaStepKind.FiraksUpgrade) },
				2, AutomaOngoing.FiraksResearchAfterResearchLab, 0),
		};

		public static FactionCard Get(Race race) => All.First(f => f.Race == race);

		public static bool Plays(Race race) => All.Any(f => f.Race == race);
	}
}
