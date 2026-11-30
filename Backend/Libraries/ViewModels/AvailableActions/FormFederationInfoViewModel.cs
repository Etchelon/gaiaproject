using System.Collections.Generic;

namespace GaiaProject.ViewModels.AvailableActions
{
	public class FormFederationInfoViewModel
	{
		public class SuggestionViewModel
		{
			public List<string> Buildings { get; set; }
			public List<string> Satellites { get; set; }
			public int PowerValue { get; set; }
		}

		public class GroupViewModel
		{
			public List<string> HexIds { get; set; }
			public int PowerValue { get; set; }
		}

		public int RequiredPower { get; set; }
		public bool CanTakeMoreTokens { get; set; }
		public int MaxSatellites { get; set; }
		public List<SuggestionViewModel> Suggestions { get; set; }
		public bool MoreSuggestionsExist { get; set; }
		public bool SearchComplete { get; set; }
		public List<GroupViewModel> Groups { get; set; }
		public List<string> SatelliteHexes { get; set; }
	}
}
