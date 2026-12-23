using System.Collections.Generic;
using System.Linq;
using Dafda.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Dafda.Tests.Configuration;

public class TestKafkaOptions
{
    private static KafkaOptions FullOptions() => new()
    {
        BootstrapServers = "broker:9092",
        GroupId = "my-group",
        EnableAutoCommit = false,
        AllowAutoCreateTopics = true,
        SecurityProtocol = "SASL_SSL",
        SaslMechanisms = "PLAIN",
        SaslUsername = "user",
        SaslPassword = "secret",
        SslCaLocation = "/certs/ca.pem",
        BrokerVersionFallback = "0.10.0.0",
        ApiVersionFallbackMs = "0",
        LogConnectionClose = false,
    };

    [Fact]
    public void maps_typed_properties_to_consumer_configuration()
    {
        var options = new ConsumerOptions();

        options.WithKafkaOptions(FullOptions());

        var configuration = options.Builder.Build().KafkaConfiguration.ToDictionary(x => x.Key, x => x.Value);
        Assert.Equal("broker:9092", configuration["bootstrap.servers"]);
        Assert.Equal("my-group", configuration["group.id"]);
        Assert.Equal("false", configuration["enable.auto.commit"]);
        Assert.Equal("true", configuration["allow.auto.create.topics"]);
        Assert.Equal("SASL_SSL", configuration["security.protocol"]);
        Assert.Equal("PLAIN", configuration["sasl.mechanisms"]);
        Assert.Equal("user", configuration["sasl.username"]);
        Assert.Equal("secret", configuration["sasl.password"]);
        Assert.Equal("/certs/ca.pem", configuration["ssl.ca.location"]);
        Assert.Equal("0.10.0.0", configuration["broker.version.fallback"]);
        Assert.Equal("0", configuration["api.version.fallback.ms"]);
        Assert.Equal("false", configuration["log.connection.close"]);
    }

    [Fact]
    public void maps_typed_properties_to_producer_configuration_without_consumer_only_keys()
    {
        var options = new ProducerOptions();

        options.WithKafkaOptions(FullOptions());

        var configuration = options.Builder.Build().KafkaConfiguration.ToDictionary(x => x.Key, x => x.Value);
        Assert.Equal("broker:9092", configuration["bootstrap.servers"]);
        Assert.Equal("SASL_SSL", configuration["security.protocol"]);
        Assert.Equal("true", new ProducerOptionsWith(o => o.LogConnectionClose = true).Get("log.connection.close"));
        Assert.False(configuration.ContainsKey("group.id"));
        Assert.False(configuration.ContainsKey("enable.auto.commit"));
        Assert.False(configuration.ContainsKey("allow.auto.create.topics"));
    }

    [Fact]
    public void maps_typed_properties_to_outbox_producer_configuration()
    {
        var builder = new ProducerConfigurationBuilder();
        var options = new OutboxProducerOptions(builder, new ServiceCollection());

        options.WithKafkaOptions(FullOptions());

        var configuration = builder.Build().KafkaConfiguration.ToDictionary(x => x.Key, x => x.Value);
        Assert.Equal("broker:9092", configuration["bootstrap.servers"]);
        Assert.Equal("user", configuration["sasl.username"]);
        Assert.False(configuration.ContainsKey("group.id"));
        Assert.False(configuration.ContainsKey("enable.auto.commit"));
        Assert.False(configuration.ContainsKey("allow.auto.create.topics"));
    }

    [Fact]
    public void skips_unset_and_blank_values()
    {
        var options = new ConsumerOptions();

        options.WithKafkaOptions(new KafkaOptions
        {
            BootstrapServers = "broker:9092",
            GroupId = "my-group",
            SaslUsername = " ",
            SaslPassword = "",
            Additional = new Dictionary<string, string> { ["client.id"] = " " },
        });

        var keys = options.Builder.Build().KafkaConfiguration.Select(x => x.Key).ToArray();
        Assert.DoesNotContain("sasl.username", keys);
        Assert.DoesNotContain("sasl.password", keys);
        Assert.DoesNotContain("security.protocol", keys);
        Assert.DoesNotContain("log.connection.close", keys);
        Assert.DoesNotContain("enable.auto.commit", keys);
        Assert.DoesNotContain("allow.auto.create.topics", keys);
        Assert.DoesNotContain("client.id", keys);
    }

    [Fact]
    public void applies_additional_settings_with_typed_properties_taking_precedence()
    {
        var value = new ProducerOptionsWith(o =>
        {
            o.BootstrapServers = "typed:9092";
            o.Additional = new Dictionary<string, string>
            {
                ["client.id"] = "my-client",
                ["bootstrap.servers"] = "additional:9092",
            };
        });

        Assert.Equal("my-client", value.Get("client.id"));
        Assert.Equal("typed:9092", value.Get("bootstrap.servers"));
    }

    private class ProducerOptionsWith
    {
        private readonly IDictionary<string, string> _configuration;

        public ProducerOptionsWith(System.Action<KafkaOptions> configure)
        {
            var kafkaOptions = new KafkaOptions { BootstrapServers = "broker:9092" };
            configure(kafkaOptions);
            var options = new ProducerOptions();
            options.WithKafkaOptions(kafkaOptions);
            _configuration = options.Builder.Build().KafkaConfiguration.ToDictionary(x => x.Key, x => x.Value);
        }

        public string Get(string key) => _configuration[key];
    }
}
