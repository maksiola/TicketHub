using System.Text.Json;
using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.Model;
using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Core;

// Mówi Lambdzie, jak zamieniać JSON na obiekty C#. Wystarczy raz na cały projekt.
[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace TicketHub.Lambda;

/// <summary>To, co wysyła obsługa przy wejściu.</summary>
public record TicketCheckRequest(string? OrderNumber, int EventId);

/// <summary>Lambda 1: sprawdza bilet przy wejściu (API Gateway -> Lambda -> DynamoDB).</summary>
public class TicketCheckHandler(IAmazonDynamoDB dynamoDb, string tableName)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    // Tego konstruktora używa AWS.
    public TicketCheckHandler() : this(
        new AmazonDynamoDBClient(),
        Environment.GetEnvironmentVariable("TICKETS_TABLE") ?? throw new InvalidOperationException("Brak TICKETS_TABLE"))
    {
    }

    public async Task<APIGatewayProxyResponse> HandleAsync(APIGatewayProxyRequest request)
    {
        TicketCheckRequest? check;
        try
        {
            check = JsonSerializer.Deserialize<TicketCheckRequest>(request.Body ?? "", Json);
        }
        catch (JsonException)
        {
            check = null;
        }
        if (check is null || string.IsNullOrWhiteSpace(check.OrderNumber))
            return Response(400, "Podaj orderNumber i eventId");

        // Obsługa może wpisać kod małymi literami albo ze spacją na końcu.
        var code = check.OrderNumber.Trim().ToUpperInvariant();
        var key = new Dictionary<string, AttributeValue> { ["order_number"] = new() { S = code } };
        var eventId = check.EventId.ToString();

        if (await MarkUsedAsync(key, eventId))
            return Response(200, "WAZNY");

        // Nie udało się: sprawdź dlaczego.
        var found = await dynamoDb.GetItemAsync(new GetItemRequest
        {
            TableName = tableName, Key = key, ConsistentRead = true
        });
        if (found.Item is null || found.Item.Count == 0) return Response(404, "NIE_ISTNIEJE");
        if (found.Item["event_id"].N != eventId) return Response(409, "INNE_WYDARZENIE");
        return Response(409, "JUZ_UZYTY");
    }

    /// <summary>Oznacza wejście tylko wtedy, gdy bilet istnieje i nie był jeszcze użyty.</summary>
    /// <remarks>
    /// DynamoDB sprawdza warunek i zapisuje w jednym kroku, więc dwie osoby z tym samym
    /// numerem przy dwóch bramkach nie wejdą obie.
    /// </remarks>
    private async Task<bool> MarkUsedAsync(Dictionary<string, AttributeValue> key, string eventId)
    {
        try
        {
            await dynamoDb.UpdateItemAsync(new UpdateItemRequest
            {
                TableName = tableName,
                Key = key,
                UpdateExpression = "SET used_at = :now",
                ConditionExpression = "event_id = :event AND attribute_not_exists(used_at)",
                ExpressionAttributeValues = new Dictionary<string, AttributeValue>
                {
                    [":now"] = new() { S = DateTime.UtcNow.ToString("O") },
                    [":event"] = new() { N = eventId }
                }
            });
            return true;
        }
        catch (ConditionalCheckFailedException)
        {
            return false;
        }
    }

    private static APIGatewayProxyResponse Response(int status, string result) => new()
    {
        StatusCode = status,
        Headers = new Dictionary<string, string> { ["Content-Type"] = "application/json" },
        Body = JsonSerializer.Serialize(new { result })
    };
}
