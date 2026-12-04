using System.Collections.Generic;
using GaiaProject.Engine.Enums;
using GaiaProject.Engine.Logic.LostFleet;
using GaiaProject.Engine.Model;

namespace GaiaProject.Engine.Logic.Entities.Effects
{
	/// <summary>The artifact leaves its place on the Twilight, which stays empty, and is the player's from now on (LF p.9).</summary>
	public class ArtifactTakenEffect : Effect
	{
		public ArtifactType Artifact { get; }

		public ArtifactTakenEffect(ArtifactType artifact)
		{
			Artifact = artifact;
		}

		public override void ApplyTo(GaiaProjectGame game)
		{
			var places = LostFleetRules.Ship(game, Spaceship.Twilight).Artifacts;
			places[places.IndexOf(Artifact)] = null;
			var player = game.GetPlayer(PlayerId);
			(player.State.Artifacts ??= new List<ArtifactType>()).Add(Artifact);
			// LF p.15: a mine artifact colonizes its planet, without a hex: its type is the player's from now on
			var planet = ArtifactRules.PlanetOf(Artifact);
			if (planet.HasValue && !player.State.KnownPlanetTypes.Contains(planet.Value))
			{
				player.State.KnownPlanetTypes.Add(planet.Value);
			}
			game.RecordEvent(ActionId, new MoveEvent { Kind = MoveEventKind.ArtifactTaken, PlayerId = PlayerId, Artifact = Artifact });
			game.LogEffect(this, $"Takes the artifact {Artifact.ToDescription()} from the Twilight.");
		}
	}
}
