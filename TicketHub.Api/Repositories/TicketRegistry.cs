using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using TicketHub.Api.Models;

namespace TicketHub.Api.Repositories;

/// <summary>Zapisuje sprzedany bilet w DynamoDB.</summary>
/// <remarks>
/// Lambda przy wejściu działa poza VPC i nie widzi RDS, dlatego numer biletu musi
/// trafić także tutaj. Ten sam zapis uruchamia (przez DynamoDB Streams) Lambdę,
/// która wysyła e-mail do organizatora.
/// </remarks>
public class TicketRegistry(IAmazonDynamoDB dynamoDb, string tableName) : ITicketRegistry
{
    public Task RegisterAsync(Order order, Event ev) =>
        dynamoDb.PutItemAsync(new PutItemRequest
        {
            TableName = tableName,
            Item = new Dictionary<string, AttributeValue>
            {
                ["order_number"] = new() { S = order.Number },
                ["event_id"] = new() { N = ev.Id.ToString() },
                ["event_name"] = new() { S = ev.Name }
            }
        });
}
