using System;
using System.Collections.Generic;
using System.Linq;
using Dafda.Producing;
using Dafda.Serializing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Dafda.Configuration
{
    internal sealed class ProducerConfigurationBuilder
    {
        private static readonly string[] DefaultConfigurationKeys =
        {
            ConfigurationKey.BootstrapServers,
            ConfigurationKey.BrokerVersionFallback,
            ConfigurationKey.ApiVersionFallbackMs,
            ConfigurationKey.SslCaLocation,
            ConfigurationKey.SaslUsername,
            ConfigurationKey.SaslPassword,
            ConfigurationKey.SaslMechanisms,
            ConfigurationKey.SecurityProtocol,
        };

        private static readonly string[] RequiredConfigurationKeys =
        {
            ConfigurationKey.BootstrapServers
        };

        private readonly IDictionary<string, string> _configurations = new Dictionary<string, string>();
        private readonly IList<NamingConvention> _namingConventions = new List<NamingConvention>();

        private ConfigurationSource _configurationSource = ConfigurationSource.Null;
        private bool _kafkaOptionsApplied;
        private MessageIdGenerator _messageIdGenerator = MessageIdGenerator.Default;
        private Func<IServiceProvider, KafkaProducer> _kafkaProducerFactory;
        private static readonly IPayloadSerializer _defaultPayloadSerializer = new DefaultPayloadSerializer();
        private readonly TopicPayloadSerializerRegistry _topicPayloadSerializerRegistry = new TopicPayloadSerializerRegistry(() => _defaultPayloadSerializer);

        public ProducerConfigurationBuilder WithConfigurationSource(ConfigurationSource configurationSource)
        {
            _configurationSource = configurationSource;
            return this;
        }

        public ProducerConfigurationBuilder WithNamingConvention(Func<string, string> converter)
        {
            _namingConventions.Add(NamingConvention.UseCustom(converter));
            return this;
        }

        internal ProducerConfigurationBuilder WithNamingConvention(NamingConvention namingConvention)
        {
            _namingConventions.Add(namingConvention);
            return this;
        }

        public ProducerConfigurationBuilder WithEnvironmentStyle(string prefix = null, params string[] additionalPrefixes)
        {
            WithNamingConvention(NamingConvention.UseEnvironmentStyle(prefix));

            foreach (var additionalPrefix in additionalPrefixes)
            {
                WithNamingConvention(NamingConvention.UseEnvironmentStyle(additionalPrefix));
            }

            return this;
        }

        public ProducerConfigurationBuilder WithConfiguration(string key, string value)
        {
            _configurations[key] = value;
            return this;
        }

        internal ProducerConfigurationBuilder WithKafkaOptions(KafkaOptions kafkaOptions)
        {
            foreach (var entry in kafkaOptions.ToConfiguration())
            {
                WithConfiguration(entry.Key, entry.Value);
            }

            _kafkaOptionsApplied = true;
            return this;
        }

        public ProducerConfigurationBuilder WithBootstrapServers(string bootstrapServers)
        {
            return WithConfiguration(ConfigurationKey.BootstrapServers, bootstrapServers);
        }

        public ProducerConfigurationBuilder WithMessageIdGenerator(MessageIdGenerator messageIdGenerator)
        {
            _messageIdGenerator = messageIdGenerator;
            return this;
        }

        internal ProducerConfigurationBuilder WithKafkaProducerFactory(Func<IServiceProvider, KafkaProducer> inlineFactory)
        {
            _kafkaProducerFactory = inlineFactory;
            return this;
        }

        public ProducerConfigurationBuilder WithDefaultPayloadSerializer(Func<IPayloadSerializer> payloadSerializerFactory)
        {
            _topicPayloadSerializerRegistry.SetDefaultPayloadSerializer(payloadSerializerFactory);
            return this;
        }

        public ProducerConfigurationBuilder WithPayloadSerializer(string topic, Func<IPayloadSerializer> payloadSerializerFactory)
        {
            _topicPayloadSerializerRegistry.Register(topic, payloadSerializerFactory);
            return this;
        }
        
        internal ProducerConfiguration Build()
        {
            if (_kafkaOptionsApplied && _configurationSource != ConfigurationSource.Null)
            {
                throw new InvalidConfigurationException(
                    "WithKafkaOptions cannot be combined with WithConfigurationSource. Configure Kafka with one or the other.");
            }

            var configurations = new ConfigurationBuilder()
                .WithConfigurationKeys(DefaultConfigurationKeys)
                .WithRequiredConfigurationKeys(RequiredConfigurationKeys)
                .WithNamingConventions(_namingConventions.ToArray())
                .WithConfigurationSource(_configurationSource)
                .WithConfigurations(_configurations)
                .Build();

            if (_kafkaProducerFactory == null)
            {
                _kafkaProducerFactory = provider =>
                {
                    var loggerFactory = provider.GetRequiredService<ILoggerFactory>();
                    return new KafkaProducer(loggerFactory, configurations, _topicPayloadSerializerRegistry);
                };
            }

            return new ProducerConfiguration(
                configurations,
                _messageIdGenerator,
                _kafkaProducerFactory
            );
        }
    }
}