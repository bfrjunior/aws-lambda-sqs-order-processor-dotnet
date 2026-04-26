using Amazon.Lambda.Core;
using Amazon.Lambda.SQSEvents;
using System.Text.Json;

[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace OrderProcessorLambda;

public class Function
{
    public async Task<SQSBatchResponse> FunctionHandler(SQSEvent sqsEvent, ILambdaContext context)
    {
        context.Logger.LogInformation($"Recebidas {sqsEvent.Records.Count} mensagens.");

        var response = new SQSBatchResponse { BatchItemFailures = [] };

        foreach (var message in sqsEvent.Records)
        {
            try
            {
                var order = JsonSerializer.Deserialize<OrderMessage>(message.Body)!;
                context.Logger.LogInformation(
                    $"Processando pedido {order.OrderId} — {order.ProductName} x{order.Quantity} para {order.CustomerEmail}");

                if (order.Quantity <= 0)
                    throw new Exception($"Quantidade inválida no pedido {order.OrderId}");

                context.Logger.LogInformation($"Pedido {order.OrderId} processado com sucesso.");
            }
            catch (Exception ex)
            {
                context.Logger.LogError($"Erro ao processar mensagem {message.MessageId}: {ex.Message}");
                response.BatchItemFailures.Add(new SQSBatchResponse.BatchItemFailure
                {
                    ItemIdentifier = message.MessageId
                });
            }
        }

        return response;
    }
}
public record OrderMessage(Guid OrderId, string CustomerEmail, string ProductName, int Quantity, decimal TotalAmount);