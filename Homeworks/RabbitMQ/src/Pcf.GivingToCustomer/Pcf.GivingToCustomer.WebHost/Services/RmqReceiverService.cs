#nullable enable
using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Pcf.GivingToCustomer.Core.Dto;
using Pcf.GivingToCustomer.Core.Services;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Pcf.GivingToCustomer.WebHost.Services;

public class RmqReceiverService(IServiceProvider provider, IOptions<RmqOptions> options) : BackgroundService
{
    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var scope = provider.CreateAsyncScope();
        var giverService = scope.ServiceProvider.GetRequiredService<PromoCodesGiverService>();
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<RmqReceiverService>>();

        var factory = new ConnectionFactory
        {
            HostName = options.Value.HostName,
            Port = options.Value.Port,
            UserName = options.Value.UserName,
            Password = options.Value.Password
        };

        
        await using var connection = await factory.CreateConnectionAsync(stoppingToken);
        await using var channel = await connection.CreateChannelAsync(cancellationToken: stoppingToken);

        var exchangeName = options.Value.ExchangeName;
        
        await channel.ExchangeDeclareAsync(exchange: exchangeName,
            type: ExchangeType.Fanout, cancellationToken: stoppingToken);
        
        var queueName = options.Value.QueueName;

        await channel.QueueDeclareAsync(
            queue: queueName,
            durable: false,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);

        await channel.QueueBindAsync(
            queue: queueName, 
            exchange: exchangeName, 
            routingKey: string.Empty, 
            cancellationToken: stoppingToken);
        
        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (ch, ea) =>
        {
            try
            {
                if (ch is not AsyncEventingBasicConsumer internalConsumer)
                {
                    logger.LogError("Consumer type not supported");
                    return;
                }

                var body = ea.Body.ToArray();
                var message = JsonSerializer.Deserialize<PromoCodeNotification>(body);
                
                if (message == null || message.PromoCode == null)
                {
                    logger.LogWarning("Failed to deserialize message from queue");
                    return;
                }

                var updated = await giverService.GivePromoCodes(message.PromoCode.PreferenceId, message.PromoCode);
                if (!updated.HasValue)
                {
                    logger.LogError("Internal error while updating applied promocodes for employee with id {partnerManagerId}", message.PartnerManagerId);
                    return;
                }

                if (!updated.Value)
                {
                    logger.LogWarning("Failed to find appropriate items by their id");
                    await internalConsumer.Channel.BasicRejectAsync(ea.DeliveryTag, false, cancellationToken: stoppingToken);
                    return;
                }
                
                await internalConsumer.Channel.BasicAckAsync(ea.DeliveryTag, multiple: false, cancellationToken: stoppingToken);
            }
            catch (Exception e)
            {
                logger.LogError(e, "Failed to process message: {message}", e.Message);
            }
        };

        // Подписываемся на очередь
        await channel.BasicConsumeAsync(
            queue: queueName,
            autoAck: false, // ручное подтверждение
            consumer: consumer,
            cancellationToken: stoppingToken);

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}

public class PromoCodeNotification
{
    public PromoCodeDto? PromoCode { get; set; }
    public Guid PartnerManagerId { get; set; }
}

public class RmqOptions
{
    [JsonInclude]
    public string HostName { get; set; } = string.Empty;
    
    [JsonInclude]
    public string QueueName { get; set; } = string.Empty;
    
    [JsonInclude]
    public string ExchangeName { get; set; } = string.Empty;
    
    [JsonInclude]
    public int Port { get; set; }
    
    [JsonInclude]
    public string UserName { get; set; } = string.Empty;
    
    [JsonInclude]
    public string Password { get; set; } = string.Empty;
}