using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using System.Threading.Tasks;

namespace FnGetMovieDetail;

public class Function1
{
    private readonly ILogger<Function1> _logger;
    private readonly CosmosClient _cosmosClient;

    public Function1(ILogger<Function1> logger, CosmosClient cosmosClient)
    {
        _logger = logger;
        _cosmosClient = cosmosClient;
    }

    [Function("detail")]
    public async Task<HttpResponseData> Run([HttpTrigger(AuthorizationLevel.Function, "get")] HttpRequestData req)
    {
        _logger.LogInformation("C# HTTP trigger function processed a request.");
        var container = _cosmosClient.GetContainer("DioFlixDB", "movies");

        var id = req.Query["id"];
        var sqlQueryText = "SELECT * FROM c WHERE c.id = @id";
        var queryDefinition = new QueryDefinition(sqlQueryText).WithParameter("@id", id);
        var queryResultSetIterator = container.GetItemQueryIterator<MovieResult>(queryDefinition);
        var movies = new List<MovieResult>();

        while (queryResultSetIterator.HasMoreResults)
        {
            var currentResultSet = await queryResultSetIterator.ReadNextAsync();
            foreach (var movie in currentResultSet)
            {
                movies.Add(movie);
            }
        }
        var response = req.CreateResponse(System.Net.HttpStatusCode.OK);
        await response.WriteAsJsonAsync(movies.FirstOrDefault());
        return response;
    }
}