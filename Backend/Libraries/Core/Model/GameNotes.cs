using MongoDB.Bson.Serialization.Attributes;

namespace GaiaProject.Core.Model
{
    public class GameNotes
    {
        [BsonRequired]
        public string GameId { get; set; }

        [BsonRequired]
        public string UserId { get; set; }

        [BsonRequired]
        public string Notes { get; set; }
    }
}