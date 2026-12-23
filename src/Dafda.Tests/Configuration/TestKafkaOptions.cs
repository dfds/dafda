using System.Collections.Generic;
using System.Linq;
using Dafda.Configuration;
using Dafda.Tests.TestDoubles;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Dafda.Tests.Configuration;

public class TestKafkaOptions
{
    private static KafkaOptions FullOptions() => new()
    {
        BootstrapServers = "broker:9092",
        SecurityProtocol = "SASL_SSL",
        SaslMechanisms = "PLAIN",
        SaslUsername = "user",
        SaslPassword = "secret",
        SslCaLocation = "/certs/ca.pem",
        BrokerVersionFallback = "0.10.0.0",
        ApiVersionFallbackMs = "0",
    };

    private static readonly Dictionary<string, string> ExpectedFullConfiguration = new()
    {
        ["bootstrap.servers"] = "broker:9092",
        ["security.protocol"] = "SASL_SSL",
        ["sasl.mechanisms"] = "PLAIN",
        ["sasl.username"] = "user",
        ["sasl.password"] = "secret",
        ["ssl.ca.location"] = "/certs/ca.pem",
        ["broker.version.fallback"] = "0.10.0.0",
        ["api.version.fallback.ms"] = "0",
    };

    [Fact]
    public void maps_typed_properties_to_consumer_configuration()
    {
        var configuration = ConsumerConfiguration(FullOptions());

        AssertContainsAll(ExpectedFullConfiguration, configuration);
    }

    [Fact]
    public void maps_typed_properties_to_producer_configuration()
    {
        var configuration = ProducerConfiguration(FullOptions());

        AssertContainsAll(ExpectedFullConfiguration, configuration);
    }

    [Fact]
    public void maps_typed_properties_to_outbox_producer_configuration()
    {
        var configuration = OutboxProducerConfiguration(FullOptions());

        AssertContainsAll(ExpectedFullConfiguration, configuration);
    }

    [Fact]
    public void skips_unset_and_blank_values()
    {
        var configuration = ProducerConfiguration(new KafkaOptions
        {
            BootstrapServers = "broker:9092",
            SaslUsername = " ",
            SaslPassword = "",
            Additional = new Dictionary<string, string> { ["client.id"] = " " },
        });

        Assert.DoesNotContain("sasl.username", configuration.Keys);
        Assert.DoesNotContain("sasl.password", configuration.Keys);
        Assert.DoesNotContain("security.protocol", configuration.Keys);
        Assert.DoesNotContain("client.id", configuration.Keys);
    }

    [Fact]
    public void applies_additional_settings_with_typed_properties_taking_precedence_for_consumers()
    {
        var configuration = ConsumerConfiguration(OptionsWithAdditional());

        Assert.Equal("my-client", configuration["client.id"]);
        Assert.Equal("typed:9092", configuration["bootstrap.servers"]);
    }

    [Fact]
    public void applies_additional_settings_with_typed_properties_taking_precedence_for_producers()
    {
        var configuration = ProducerConfiguration(OptionsWithAdditional());

        Assert.Equal("my-client", configuration["client.id"]);
        Assert.Equal("typed:9092", configuration["bootstrap.servers"]);
    }

    [Fact]
    public void applies_additional_settings_with_typed_properties_taking_precedence_for_outbox_producers()
    {
        var configuration = OutboxProducerConfiguration(OptionsWithAdditional());

        Assert.Equal("my-client", configuration["client.id"]);
        Assert.Equal("typed:9092", configuration["bootstrap.servers"]);
    }

    [Fact]
    public void throws_when_combined_with_configuration_source_on_consumer()
    {
        var options = new ConsumerOptions();
        options.WithGroupId("my-group");
        options.WithKafkaOptions(FullOptions());
        options.WithConfigurationSource(new ConfigurationSourceStub());

        Assert.Throws<InvalidConfigurationException>(() => options.Builder.Build());
    }

    [Fact]
    public void throws_when_configuration_source_is_set_before_kafka_options_on_consumer()
    {
        var options = new ConsumerOptions();
        options.WithGroupId("my-group");
        options.WithConfigurationSource(new ConfigurationSourceStub());
        options.WithKafkaOptions(FullOptions());

        Assert.Throws<InvalidConfigurationException>(() => options.Builder.Build());
    }

    [Fact]
    public void throws_when_combined_with_configuration_source_on_producer()
    {
        var options = new ProducerOptions();
        options.WithKafkaOptions(FullOptions());
        options.WithConfigurationSource(new ConfigurationSourceStub());

        Assert.Throws<InvalidConfigurationException>(() => options.Builder.Build());
    }

    [Fact]
    public void throws_when_combined_with_configuration_source_on_outbox_producer()
    {
        var builder = new ProducerConfigurationBuilder();
        var options = new OutboxProducerOptions(builder, new ServiceCollection());
        options.WithKafkaOptions(FullOptions());
        options.WithConfigurationSource(new ConfigurationSourceStub());

        Assert.Throws<InvalidConfigurationException>(() => builder.Build());
    }

    private static KafkaOptions OptionsWithAdditional() => new()
    {
        BootstrapServers = "typed:9092",
        Additional = new Dictionary<string, string>
        {
            ["client.id"] = "my-client",
            ["bootstrap.servers"] = "additional:9092",
        },
    };

    private static void AssertContainsAll(IDictionary<string, string> expected, IDictionary<string, string> actual)
    {
        foreach (var entry in expected)
        {
            Assert.True(actual.TryGetValue(entry.Key, out var value), $"Missing key {entry.Key}");
            Assert.Equal(entry.Value, value);
        }
    }

    private static IDictionary<string, string> ConsumerConfiguration(KafkaOptions kafkaOptions)
    {
        var options = new ConsumerOptions();
        options.WithGroupId("my-group");
        options.WithKafkaOptions(kafkaOptions);
        return options.Builder.Build().KafkaConfiguration.ToDictionary(x => x.Key, x => x.Value);
    }

    private static IDictionary<string, string> ProducerConfiguration(KafkaOptions kafkaOptions)
    {
        var options = new ProducerOptions();
        options.WithKafkaOptions(kafkaOptions);
        return options.Builder.Build().KafkaConfiguration.ToDictionary(x => x.Key, x => x.Value);
    }

    private static IDictionary<string, string> OutboxProducerConfiguration(KafkaOptions kafkaOptions)
    {
        var builder = new ProducerConfigurationBuilder();
        var options = new OutboxProducerOptions(builder, new ServiceCollection());
        options.WithKafkaOptions(kafkaOptions);
        return builder.Build().KafkaConfiguration.ToDictionary(x => x.Key, x => x.Value);
    }
}