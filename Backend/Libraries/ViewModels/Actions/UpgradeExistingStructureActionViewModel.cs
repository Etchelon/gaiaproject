using GaiaProject.Engine.Enums;

namespace GaiaProject.ViewModels.Actions
{
	public class UpgradeExistingStructureActionViewModel : ActionViewModel
	{
		public override ActionType Type => ActionType.UpgradeExistingStructure;
		public string HexId { get; }
		public BuildingType TargetBuilding { get; }
		public bool AndPass { get; }

		public UpgradeExistingStructureActionViewModel(string hexId, BuildingType targetBuilding, bool andPass)
		{
			HexId = hexId;
			TargetBuilding = targetBuilding;
			// A research lab or an academy gives a tech tile (RB p.13), so andPass is dropped for them and the upgrade is played
			// as a plain one. The Space Giants' planetary institute also gives a tile (LF p.13), but this view cannot see the
			// race: andPass is kept for it and the engine refuses it, so the route answers handled false
			// (UpgradeExistingStructureActionHandler.Validate)
			AndPass = targetBuilding switch
			{
				BuildingType.ResearchLab => false,
				BuildingType.AcademyLeft => false,
				BuildingType.AcademyRight => false,
				_ => andPass
			};
		}
	}
}
