using InventoryHold.Domain.Entities;
using InventoryHold.Infrastructure.Configuration;
using Microsoft.Extensions.Options;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Driver;

namespace InventoryHold.Infrastructure.Persistence;

public sealed class MongoContext
{
    private static int _conventionsRegistered;

    public IMongoDatabase Database { get; }
    public IMongoCollection<InventoryItem> Inventory { get; }
    public IMongoCollection<HoldDocument> Holds { get; }

    public MongoContext(IOptions<MongoOptions> options)
    {
        RegisterConventionsOnce();

        var settings = MongoClientSettings.FromConnectionString(options.Value.ConnectionString);
        var client = new MongoClient(settings);
        Database = client.GetDatabase(options.Value.Database);
        Inventory = Database.GetCollection<InventoryItem>("inventory");
        Holds = Database.GetCollection<HoldDocument>("holds");
    }

    private static void RegisterConventionsOnce()
    {
        if (Interlocked.Exchange(ref _conventionsRegistered, 1) == 1) return;

        var pack = new ConventionPack
        {
            new CamelCaseElementNameConvention(),
            new IgnoreExtraElementsConvention(true)
        };
        ConventionRegistry.Register("inventoryhold-conventions", pack, _ => true);
    }
}
