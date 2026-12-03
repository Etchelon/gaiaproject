using System.Collections.Generic;
using GaiaProject.Engine.Enums;

namespace GaiaProject.ViewModels.Board
{
	public class ShipViewModel
	{
		public Spaceship Id { get; set; }
		public List<ShuttleViewModel> Shuttles { get; set; }
	}

	public class ShuttleViewModel
	{
		public string PlayerId { get; set; }
		/// <summary>1 to 4.</summary>
		public int Space { get; set; }
	}
}
