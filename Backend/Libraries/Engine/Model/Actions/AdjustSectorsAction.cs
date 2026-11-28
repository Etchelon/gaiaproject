using System.Collections.Generic;
using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Actions
{
	public class AdjustSectorsAction : PlayerAction
	{
		public override ActionType Type => ActionType.AdjustSectors;
		public List<SectorAdjustment> Adjustments { get; set; }

		public class SectorAdjustment
		{
			public string SectorId { get; set; }
			public int Rotation { get; set; }
		}
	}
}