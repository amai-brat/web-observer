using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace WebObserver.CoreApi.Infrastructure.Notifications;

/// <summary>
/// Читает уведомления из RabbitMQ и отправляет письма.
/// </summary>
public sealed class NotificationConsumer(
    IOptions<RabbitMqOptions> options,
    IEmailSender emailSender,
    ILogger<NotificationConsumer> logger) : BackgroundService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private readonly RabbitMqOptions _options = options.Value;

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            logger.LogInformation("Email notification consumer is disabled");
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ConsumeAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Email notification consumer stopped; reconnecting");
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(_options.ReconnectDelaySeconds), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task ConsumeAsync(CancellationToken cancellationToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _options.HostName,
            Port = _options.Port,
            UserName = _options.UserName,
            Password = _options.Password,
            VirtualHost = _options.VirtualHost,
            AutomaticRecoveryEnabled = true,
            NetworkRecoveryInterval = TimeSpan.FromSeconds(_options.ReconnectDelaySeconds),
            RequestedConnectionTimeout = TimeSpan.FromSeconds(5),
        };

        await using var connection = await factory.CreateConnectionAsync(cancellationToken);
        var channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);

        await channel.ExchangeDeclareAsync(
            exchange: _options.Exchange,
            type: ExchangeType.Direct,
            durable: true,
            autoDelete: false,
            cancellationToken: cancellationToken);
        await channel.QueueDeclareAsync(
            queue: _options.Queue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: cancellationToken);
        await channel.QueueBindAsync(
            queue: _options.Queue,
            exchange: _options.Exchange,
            routingKey: _options.RoutingKey,
            cancellationToken: cancellationToken);
        await channel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: _options.PrefetchCount,
            global: false,
            cancellationToken: cancellationToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, eventArgs) =>
        {
            await HandleDeliveryAsync(channel, eventArgs, cancellationToken);
        };
        await channel.BasicConsumeAsync(
            queue: _options.Queue,
            autoAck: false,
            consumer: consumer,
            cancellationToken: cancellationToken);

        logger.LogInformation(
            "Listening for email notifications in RabbitMQ queue {Queue} (exchange {Exchange}, routing key {RoutingKey})",
            _options.Queue,
            _options.Exchange,
            _options.RoutingKey);

        await Task.Delay(Timeout.Infinite, cancellationToken);
    }

    private async Task HandleDeliveryAsync(IChannel channel, BasicDeliverEventArgs eventArgs, CancellationToken cancellationToken)
    {
        try
        {
            var message = JsonSerializer.Deserialize<EmailNotificationMessage>(eventArgs.Body.Span, JsonOptions);
            if (message is null || string.IsNullOrWhiteSpace(message.RecipientEmail))
            {
                logger.LogWarning("Discarding invalid email notification message");
                await TryRejectAsync(channel, eventArgs.DeliveryTag);
                return;
            }

            await emailSender.SendAsync(message, cancellationToken);
            await channel.BasicAckAsync(eventArgs.DeliveryTag, multiple: false, cancellationToken: cancellationToken);

            logger.LogInformation(
                "Email notification sent to {Recipient} for resource {ResourceId} (trigger {Trigger}, event {EventId})",
                message.RecipientEmail,
                message.TrackedResourceId,
                message.Trigger,
                message.EventId);
        }
        catch (JsonException exception)
        {
            logger.LogError(exception, "Discarding malformed email notification message");
            await TryRejectAsync(channel, eventArgs.DeliveryTag);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            await TryRequeueAsync(channel, eventArgs.DeliveryTag);
        }
        catch (Exception exception)
        {
            var retryCount = GetRetryCount(eventArgs.BasicProperties);
            if (retryCount >= _options.MaxRetries)
            {
                logger.LogError(
                    exception,
                    "Email notification delivery failed after {Attempts} attempts; discarding message",
                    retryCount + 1);
                await TryRejectAsync(channel, eventArgs.DeliveryTag);
                return;
            }

            logger.LogWarning(
                exception,
                "Email notification delivery failed; retrying in {DelaySeconds}s (attempt {Attempt})",
                _options.RetryDelaySeconds,
                retryCount + 1);

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(_options.RetryDelaySeconds), cancellationToken);
                var properties = CreateRetryProperties(eventArgs.BasicProperties, retryCount + 1);
                await channel.BasicPublishAsync(
                    exchange: _options.Exchange,
                    routingKey: _options.RoutingKey,
                    mandatory: false,
                    basicProperties: properties,
                    body: eventArgs.Body,
                    cancellationToken: cancellationToken);
                await channel.BasicAckAsync(eventArgs.DeliveryTag, multiple: false, cancellationToken: cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                await TryRequeueAsync(channel, eventArgs.DeliveryTag);
            }
            catch (Exception republishException)
            {
                logger.LogError(republishException, "Failed to schedule email notification retry; requeueing message");
                await TryRequeueAsync(channel, eventArgs.DeliveryTag);
            }
        }
    }

    private static BasicProperties CreateRetryProperties(IReadOnlyBasicProperties original, int retryCount)
    {
        var headers = original.Headers is null
            ? new Dictionary<string, object?>()
            : new Dictionary<string, object?>(original.Headers);
        headers["x-retry-count"] = retryCount;

        return new BasicProperties
        {
            Persistent = true,
            ContentType = original.ContentType,
            ContentEncoding = original.ContentEncoding,
            Headers = headers,
        };
    }

    private static int GetRetryCount(IReadOnlyBasicProperties? properties)
    {
        if (properties?.Headers is null || !properties.Headers.TryGetValue("x-retry-count", out var value) || value is null)
        {
            return 0;
        }

        return value switch
        {
            int count => count,
            long count => (int)count,
            byte[] bytes when int.TryParse(Encoding.UTF8.GetString(bytes), out var parsed) => parsed,
            _ => int.TryParse(value.ToString(), out var parsed) ? parsed : 0,
        };
    }

    private static async Task TryRequeueAsync(IChannel channel, ulong deliveryTag)
    {
        try
        {
            await channel.BasicNackAsync(deliveryTag, multiple: false, requeue: true, cancellationToken: CancellationToken.None);
        }
        catch
        {
            // The channel is already closed during shutdown; RabbitMQ will redeliver unacked messages.
        }
    }

    private static async Task TryRejectAsync(IChannel channel, ulong deliveryTag)
    {
        try
        {
            await channel.BasicRejectAsync(deliveryTag, requeue: false, cancellationToken: CancellationToken.None);
        }
        catch
        {
            // The channel is already closed during shutdown; RabbitMQ will redeliver unacked messages.
        }
    }
}
