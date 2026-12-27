using Amazon.Lambda.DynamoDBEvents;
using Amazon.SimpleNotificationService;
using Amazon.SimpleNotificationService.Model;

namespace TicketHub.Lambda;

/// <summary>Lambda 2: e-mail do organizatora po sprzedaży (DynamoDB Streams -> Lambda -> SNS).</summary>
public class SaleNotificationHandler(IAmazonSimpleNotificationService sns, string topicArn)
{
    // Tego konstruktora używa AWS.
    public SaleNotificationHandler() : this(
        new AmazonSimpleNotificationServiceClient(),
        Environment.GetEnvironmentVariable("SNS_TOPIC_ARN") ?? throw new InvalidOperationException("Brak SNS_TOPIC_ARN"))
    {
    }

    public async Task HandleAsync(DynamoDBEvent dynamoEvent)
    {
        foreach (var record in dynamoEvent.Records)
        {
            // INSERT = nowy bilet. MODIFY to wejście na wydarzenie, bez e-maila.
            if (record.EventName != "INSERT") continue;

            var ticket = record.Dynamodb.NewImage;
            await sns.PublishAsync(new PublishRequest
            {
                TopicArn = topicArn,
                Subject = "TicketHub: sprzedano bilet",
                Message = $"Wydarzenie: {ticket["event_name"].S}\nNumer wydarzenia: {ticket["event_id"].N}"
            });
        }
    }
}
