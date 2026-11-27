using System;
using GaiaProject.Common.Database;
using MongoDB.Bson.Serialization.Attributes;

namespace GaiaProject.Common.Entities
{
	public class BackgroundOperation : MongoEntity
	{
		public string OperationAuthorUsername { get; set; }

		[BsonRequired]
		public DateTime ExpirationDate { get; set; }

		[BsonIgnoreIfNull]
		public DateTime? CompletionDate { get; set; }
	}
}
