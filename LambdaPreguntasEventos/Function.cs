using Amazon.Lambda.Core;
using Amazon.SecretsManager;
using Amazon.SecretsManager.Model;
using Newtonsoft.Json;
using OpenAI;
using OpenAI.Chat;
using System.ClientModel;

[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace LambdaPreguntasEventos;

public class Function
{
    public class PreguntaRequest
    {
        public string Pregunta { get; set; }
    }

    public class RespuestaResponse
    {
        public string Respuesta { get; set; }
    }

    public class AzureOpenAISecrets
    {
        public string ApiKey { get; set; }
        public string Endpoint { get; set; }
        public string DeploymentName { get; set; }
    }

    public async Task<RespuestaResponse> FunctionHandler(PreguntaRequest input, ILambdaContext context)
    {
        context.Logger.LogLine($"Pregunta recibida: {input.Pregunta}");

        // 1 — Recuperar credenciales desde Secrets Manager
        AzureOpenAISecrets secrets = await GetSecretsAsync();

        // 2 — Crear cliente igual que el ejemplo del profesor
        ChatClient client = new(
            credential: new ApiKeyCredential(secrets.ApiKey),
            model: secrets.DeploymentName,
            options: new OpenAIClientOptions()
            {
                Endpoint = new Uri(secrets.Endpoint)
            });

        // 3 — Llamar al modelo
        ChatCompletion completion = await client.CompleteChatAsync(
        [
            new SystemChatMessage("Eres un asistente experto en conciertos y eventos musicales. " +
                                  "Responde en español de forma concisa."),
            new UserChatMessage(input.Pregunta)
        ]);

        string respuesta = completion.Content[0].Text;
        context.Logger.LogLine($"Respuesta: {respuesta}");

        return new RespuestaResponse { Respuesta = respuesta };
    }

    private async Task<AzureOpenAISecrets> GetSecretsAsync()
    {
        string secretName = "secretos-segundapractica-marcos";

        using AmazonSecretsManagerClient client = new AmazonSecretsManagerClient(
            Amazon.RegionEndpoint.USEast1
        );

        GetSecretValueResponse response = await client.GetSecretValueAsync(
            new GetSecretValueRequest { SecretId = secretName }
        );

        return JsonConvert.DeserializeObject<AzureOpenAISecrets>(response.SecretString);
    }
}