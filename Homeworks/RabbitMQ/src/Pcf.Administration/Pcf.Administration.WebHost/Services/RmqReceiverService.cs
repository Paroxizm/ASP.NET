using System;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Pcf.Administration.Core.Services;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Pcf.Administration.WebHost.Services;

public class RmqReceiverService(IServiceProvider provider, IOptions<RmqOptions> options) : BackgroundService
{
    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await using var scope = provider.CreateAsyncScope();
        var appliedPromocodesUpdaterService = scope.ServiceProvider.GetRequiredService<AppliedPromocodesUpdaterService>();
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
                var body = ea.Body.ToArray();
                var message = JsonSerializer.Deserialize<PromoCodeNotification>(body);

                var updated = await appliedPromocodesUpdaterService.Update(message.PartnerManagerId);
                if (!updated.HasValue)
                {
                    logger.LogError("Internal error while updating applied promocodes for employee with id {partnerManagerId}", message.PartnerManagerId);
                    return;
                }
                
                if (!updated.Value)
                {
                    logger.LogError("Failed to find employee with id {partnerManagerId}", message.PartnerManagerId);
                    return;
                }

                // Подтверждаем, что сообщение обработано (autoAck: false)
                if (ch is AsyncEventingBasicConsumer internalConsumer)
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
    public Guid PartnerManagerId { get; set; }
}

public class RmqOptions
{
    public string HostName { get; set; }
    public string QueueName { get; set; }
    public string ExchangeName { get; set; }
    public int Port { get; set; }
    public string UserName { get; set; }
    public string Password { get; set; }
}