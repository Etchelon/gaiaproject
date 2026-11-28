using System;
using System.Linq;
using System.Reflection;
using System.Text.Json.Serialization;
using GaiaProject.ViewModels.Decisions;
using GaiaProject.ViewModels.Users;
using Xunit;

namespace Server.Test
{
	/// <summary>A subclass missing from its base class's [JsonDerivedType] list makes System.Text.Json throw when the view is written.</summary>
	public class ViewModelContractTests
	{
		[Theory]
		[InlineData(typeof(PendingDecisionViewModel))]
		[InlineData(typeof(NotificationViewModel))]
		public void EverySubclassIsListedAsDerivedType(Type baseType)
		{
			var listed = baseType.GetCustomAttributes<JsonDerivedTypeAttribute>().Select(a => a.DerivedType).ToHashSet();
			var missing = baseType.Assembly.GetTypes()
				.Where(t => t.IsClass && !t.IsAbstract && t.IsSubclassOf(baseType) && !listed.Contains(t))
				.Select(t => t.FullName)
				.ToList();

			Assert.True(missing.Count == 0, $"not listed in {baseType.Name}'s [JsonDerivedType]: {string.Join(", ", missing)}");
		}
	}
}
