using System;
using System.Collections.Generic;

namespace Dafda.Configuration;

/// <summary>
/// Typed Kafka client settings designed to be bound with the .NET options pattern, e.g.
/// <c>services.AddOptions&lt;KafkaOptions&gt;().Bind(configuration.GetSection("Kafka"))</c>,
/// and applied to Dafda with <c>WithKafkaOptions(...)</c> on <see cref="ConsumerOptions"/>,
/// <see cref="ProducerOptions"/> or <see cref="OutboxProducerOptions"/>.
/// <para>
/// Only properties that are set (non-null, non-whitespace) are passed on to Kafka, so Dafda and
/// librdkafka defaults apply to everything left unset.
/// </para>
/// </summary>
public sealed class KafkaOptions
{
    /// <summary>Maps to <c>bootstrap.servers</c>.</summary>
    public string BootstrapServers { get; set; }

    /// <summary>Maps to <c>group.id</c>. Only applied to consumers.</summary>
    public string GroupId { get; set; }

    /// <summary>Maps to <c>enable.auto.commit</c>. Only applied to consumers. Not applied when <c>null</c>.</summary>
    public bool? EnableAutoCommit { get; set; }

    /// <summary>Maps to <c>allow.auto.create.topics</c>. Only applied to consumers. Not applied when <c>null</c>.</summary>
    public bool? AllowAutoCreateTopics { get; set; }

    /// <summary>Maps to <c>security.protocol</c>, e.g. <c>SASL_SSL</c>.</summary>
    public string SecurityProtocol { get; set; }

    /// <summary>Maps to <c>sasl.mechanisms</c>, e.g. <c>PLAIN</c>.</summary>
    public string SaslMechanisms { get; set; }

    /// <summary>Maps to <c>sasl.username</c>.</summary>
    public string SaslUsername { get; set; }

    /// <summary>Maps to <c>sasl.password</c>.</summary>
    public string SaslPassword { get; set; }

    /// <summary>Maps to <c>ssl.ca.location</c>.</summary>
    public string SslCaLocation { get; set; }

    /// <summary>Maps to <c>broker.version.fallback</c>.</summary>
    public string BrokerVersionFallback { get; set; }

    /// <summary>Maps to <c>api.version.fallback.ms</c>.</summary>
    public string ApiVersionFallbackMs { get; set; }

    /// <summary>Maps to <c>log.connection.close</c>. Not applied when <c>null</c>.</summary>
    public bool? LogConnectionClose { get; set; }

    /// <summary>
    /// Any other librdkafka settings, keyed by their librdkafka name (e.g. <c>client.id</c>).
    /// Typed properties take precedence over entries for the same key.
    /// </summary>
    public IDictionary<string, string> Additional { get; set; } = new Dictionary<string, string>();

    internal IDictionary<string, string> ToConsumerConfiguration()
    {
        var configuration = ToClientConfiguration();
        AddIfSet(configuration, ConfigurationKey.GroupId, GroupId);
        AddIfSet(configuration, ConfigurationKey.EnableAutoCommit, EnableAutoCommit);
        AddIfSet(configuration, ConfigurationKey.AllowAutoCreateTopics, AllowAutoCreateTopics);
        return configuration;
    }

    internal IDictionary<string, string> ToProducerConfiguration()
    {
        return ToClientConfiguration();
    }

    private IDictionary<string, string> ToClientConfiguration()
    {
        var configuration = new Dictionary<string, string>();

        if (Additional != null)
        {
            foreach (var entry in Additional)
            {
                AddIfSet(configuration, entry.Key, entry.Value);
            }
        }

        AddIfSet(configuration, ConfigurationKey.BootstrapServers, BootstrapServers);
        AddIfSet(configuration, ConfigurationKey.SecurityProtocol, SecurityProtocol);
        AddIfSet(configuration, ConfigurationKey.SaslMechanisms, SaslMechanisms);
        AddIfSet(configuration, ConfigurationKey.SaslUsername, SaslUsername);
        AddIfSet(configuration, ConfigurationKey.SaslPassword, SaslPassword);
        AddIfSet(configuration, ConfigurationKey.SslCaLocation, SslCaLocation);
        AddIfSet(configuration, ConfigurationKey.BrokerVersionFallback, BrokerVersionFallback);
        AddIfSet(configuration, ConfigurationKey.ApiVersionFallbackMs, ApiVersionFallbackMs);

        AddIfSet(configuration, "log.connection.close", LogConnectionClose);

        return configuration;
    }

    private static void AddIfSet(IDictionary<string, string> configuration, string key, bool? value)
    {
        if (value.HasValue)
        {
            configuration[key] = value.Value ? "true" : "false";
        }
    }

    private static void AddIfSet(IDictionary<string, string> configuration, string key, string value)
    {
        if (!string.IsNullOrWhiteSpace(key) && !string.IsNullOrWhiteSpace(value))
        {
            configuration[key] = value;
        }
    }
}

/// <summary>
/// Extensions for applying <see cref="KafkaOptions"/> to Dafda consumers and producers.
/// </summary>
public static class KafkaOptionsExtensions
{
    /// <summary>
    /// Apply the Kafka settings from <paramref name="kafkaOptions"/> to the consumer.
    /// </summary>
    /// <param name="options">The consumer options.</param>
    /// <param name="kafkaOptions">Typed Kafka settings, typically resolved from <c>IOptions&lt;KafkaOptions&gt;</c>.</param>
    public static void WithKafkaOptions(this ConsumerOptions options, KafkaOptions kafkaOptions)
    {
        if (options == null) throw new ArgumentNullException(nameof(options));
        if (kafkaOptions == null) throw new ArgumentNullException(nameof(kafkaOptions));

        foreach (var entry in kafkaOptions.ToConsumerConfiguration())
        {
            options.WithConfiguration(entry.Key, entry.Value);
        }
    }

    /// <summary>
    /// Apply the Kafka settings from <paramref name="kafkaOptions"/> to the producer.
    /// <see cref="KafkaOptions.GroupId"/> is ignored.
    /// </summary>
    /// <param name="options">The producer options.</param>
    /// <param name="kafkaOptions">Typed Kafka settings, typically resolved from <c>IOptions&lt;KafkaOptions&gt;</c>.</param>
    public static void WithKafkaOptions(this ProducerOptions options, KafkaOptions kafkaOptions)
    {
        if (options == null) throw new ArgumentNullException(nameof(options));
        if (kafkaOptions == null) throw new ArgumentNullException(nameof(kafkaOptions));

        foreach (var entry in kafkaOptions.ToProducerConfiguration())
        {
            options.WithConfiguration(entry.Key, entry.Value);
        }
    }

    /// <summary>
    /// Apply the Kafka settings from <paramref name="kafkaOptions"/> to the outbox producer.
    /// <see cref="KafkaOptions.GroupId"/> is ignored.
    /// </summary>
    /// <param name="options">The outbox producer options.</param>
    /// <param name="kafkaOptions">Typed Kafka settings, typically resolved from <c>IOptions&lt;KafkaOptions&gt;</c>.</param>
    public static void WithKafkaOptions(this OutboxProducerOptions options, KafkaOptions kafkaOptions)
    {
        if (options == null) throw new ArgumentNullException(nameof(options));
        if (kafkaOptions == null) throw new ArgumentNullException(nameof(kafkaOptions));

        foreach (var entry in kafkaOptions.ToProducerConfiguration())
        {
            options.WithConfiguration(entry.Key, entry.Value);
        }
    }
}
