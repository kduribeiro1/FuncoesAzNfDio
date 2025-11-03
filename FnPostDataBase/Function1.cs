using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System.Threading.Tasks;

namespace FnPostDataBase;

public class Function1
{
    private readonly ILogger<Function1> _logger;

    public Function1(ILogger<Function1> logger)
    {
        _logger = logger;
    }

    [Function("movie")]
    [CosmosDBOutput(
        databaseName: "%DatabaseName%",
        containerName: "movies",
        Connection = "CosmosDBConnection", CreateIfNotExists = true, PartitionKey = "id")]
    public async Task<object?> Run([HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequest req)
    {
        _logger.LogInformation("C# HTTP trigger function processed a request.");

        MovieRequest? movieRequest = null;

        var content = await new StreamReader(req.Body).ReadToEndAsync();

        try
        {
            movieRequest = JsonConvert.DeserializeObject<MovieRequest>(content);
        }
        catch (JsonException jsonEx)
        {
            _logger.LogError(jsonEx, "Error deserializing request body.");
            return new BadRequestObjectResult("Invalid JSON format.");
        }

        return JsonConvert.SerializeObject(movieRequest);
    }
}