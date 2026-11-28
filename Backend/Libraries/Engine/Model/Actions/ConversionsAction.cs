using System.Collections.Generic;
using GaiaProject.Engine.Enums;

namespace GaiaProject.Engine.Model.Actions
{
	public class ConversionsAction : PlayerAction
	{
		public override ActionType Type => ActionType.Conversions;
		public List<Conversion> Conversions { get; set; }

		public override string ToString()
		{
			return $"performs conversions";
		}
	}
}