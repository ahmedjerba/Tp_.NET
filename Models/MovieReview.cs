using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ASP_NET_Tp.Models;

public class MovieReview
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public int MovieId { get; set; }

    public string Author { get; set; } = string.Empty;

    public int Rating { get; set; }

    public string Comment { get; set; } = string.Empty;

    public List<string> Tags { get; set; } = new();

    public Dictionary<string, object> Extra { get; set; } = new();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
