using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Bson.Serialization.Serializers;

namespace MakeMyMarriage.Infrastructure.Persistence.MongoDB;

public static class MongoPersistenceConventions
{
    private const string PersistenceNamespace = "MakeMyMarriage.Infrastructure.Persistence.Documents";
    private static int _registered;

    public static void Register()
    {
        if (Interlocked.Exchange(ref _registered, 1) != 0)
        {
            return;
        }

        var conventions = new ConventionPack
        {
            new CamelCaseElementNameConvention(),
            new EnumRepresentationConvention(BsonType.String, topLevelOnly: false),
            new UtcDateTimeConvention()
        };

        ConventionRegistry.Register(
            "MakeMyMarriage.Persistence",
            conventions,
            type => type.Namespace is not null
                && (type.Namespace == PersistenceNamespace
                    || type.Namespace.StartsWith(PersistenceNamespace + ".", StringComparison.Ordinal)));
    }

    private sealed class UtcDateTimeConvention : ConventionBase, IMemberMapConvention
    {
        public void Apply(BsonMemberMap memberMap)
        {
            if (memberMap.MemberType == typeof(DateTime))
            {
                memberMap.SetSerializer(new DateTimeSerializer(DateTimeKind.Utc, BsonType.DateTime));
            }
        }
    }
}
