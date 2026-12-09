using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.Options;

namespace StepWise.Signaling;

public static class SignalingFeature
{
    public static IServiceCollection AddStepWiseSignaling(this IServiceCollection services)
    {
        services.AddOptions<SignalTypes>();
        services.AddSingleton<SignalSerializer>();
        services.AddSingleton<SignalBus>();
        services.AddHostedService<PgNotifyService>();
        return services;
    }

    public static IServiceCollection AddSignal<T>(this IServiceCollection services, string name) where T : Signal =>
        services.Configure<SignalTypes>(types => types.DerivedTypes.Add(new(typeof(T), name)));
}

public class SignalTypes
{
    public List<JsonDerivedType> DerivedTypes { get; } = [];
}

public class SignalSerializer(IOptions<SignalTypes> types)
{
    private readonly JsonSerializerOptions _options = CreateOptions(types.Value);

    public string Serialize(Signal signal) => JsonSerializer.Serialize(signal, _options);
    public Signal? Deserialize(string payload) => JsonSerializer.Deserialize<Signal>(payload, _options);

    private static JsonSerializerOptions CreateOptions(SignalTypes types)
    {
        var resolver = new DefaultJsonTypeInfoResolver();
        resolver.Modifiers.Add(info =>
        {
            if (info.Type != typeof(Signal)) return;
            info.PolymorphismOptions = new() { TypeDiscriminatorPropertyName = "$type" };
            foreach (var type in types.DerivedTypes)
                info.PolymorphismOptions.DerivedTypes.Add(type);
        });
        return new(JsonSerializerDefaults.Web) { TypeInfoResolver = resolver };
    }
}
