using GaiaProject.Engine.Enums;

namespace GaiaProject.ViewModels.Actions
{
	public class ExamineArtifactActionViewModel : ActionViewModel
	{
		public override ActionType Type => ActionType.ExamineArtifact;
		/// <summary>The artifact taken from the Twilight.</summary>
		public ArtifactType Artifact { get; }

		public ExamineArtifactActionViewModel(ArtifactType artifact)
		{
			Artifact = artifact;
		}
	}
}
