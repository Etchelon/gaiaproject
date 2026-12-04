using System;
using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Actions
{
	/// <summary>Takes one artifact from the Twilight for 6 power tokens (LF p.9).</summary>
	public class ExamineArtifactAction : PlayerAction
	{
		public override ActionType Type => ActionType.ExamineArtifact;
		public ArtifactType Artifact { get; set; }

		public override string ToString()
		{
			// A posted number that names no artifact has no description, and describing a move must never throw
			var artifact = Enum.IsDefined(Artifact) ? Artifact.ToDescription() : Artifact.ToString();
			return $"examines the artifact {artifact}";
		}
	}
}
