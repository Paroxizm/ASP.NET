#nullable enable
using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Pcf.ReceivingFromPartner.WebHost.Models;
using RabbitMQ.Client;

namespace Pcf.ReceivingFromPartner.WebHost.Services;

public class RmqSenderService(ILogger<RmqSenderService> logger, IOptions<RmqOptions> options) : IMessageBus, IDisposable, IAsyncDisposable
{
    private IConnection? _connection;
    private IChannel? _channel;

    private bool _connected;

    private async Task Connect(CancellationToken stoppingToken)
    {
        try
        {
            var factory = new ConnectionFactory
            {
                HostName = options.Value.HostName,
                Port = options.Value.Port,
                UserName = options.Value.UserName,
                Password = options.Value.Password
            };
        
            _connection = await factory.CreateConnectionAsync(stoppingToken);
            _channel = await _connection.CreateChannelAsync(cancellationToken: stoppingToken);

            var exchangeName = options.Value.ExchangeName;
        
            await _channel.ExchangeDeclareAsync(exchange: exchangeName,
                type: ExchangeType.Fanout, cancellationToken: stoppingToken);
            
            _connected = true;
        }
        catch (Exception e)
        {
            logger.LogError("Failed to connect to RabbitMQ: {message}", e.Message);
            await Disconnect(stoppingToken);
        }
    }

    private async Task Disconnect(CancellationToken stoppingToken)
    {
        if(_channel != null)
            await _channel.CloseAsync(cancellationToken: stoppingToken);
            
        if(_connection != null)
            await _connection.CloseAsync(cancellationToken: stoppingToken);
        
        _connected = false;
    }

    public async Task SendMessage<T>(T message)
    {
        try
        {
            if(!_connected)
                await Connect(CancellationToken.None);

            if (!_connected || _channel == null)
                return;
            
            
            var body = JsonSerializer.SerializeToUtf8Bytes(message);
         
            await _channel.BasicPublishAsync(
                exchange: options.Value.ExchangeName, 
                routingKey: string.Empty, 
                body: body);
        }
        catch (Exception e)
        {
            logger.LogError("Failed to send message: {message}", e.Message);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _connection?.Dispose();
        _channel?.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_connection != null) await _connection.DisposeAsync();
        if (_channel != null) await _channel.DisposeAsync();
        GC.SuppressFinalize(this);
    }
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