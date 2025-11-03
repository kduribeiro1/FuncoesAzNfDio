using Azure.Storage.Blobs;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace FnPostDataStorage;

public class FnPostDataStorage
{
    private readonly ILogger<FnPostDataStorage> _logger;

    public FnPostDataStorage(ILogger<FnPostDataStorage> logger)
    {
        _logger = logger;
    }

    [Function("dataStorage")]
    public async Task<IActionResult> Run([HttpTrigger(AuthorizationLevel.Function, "post")] HttpRequest req)
    {
        _logger.LogInformation("Processando a imagem no storage");

        try
        {
            if (!req.Headers.TryGetValue("file-type", out var fileTypeHeader))
            {
                return new BadRequestObjectResult("O cabeçalho 'file-type' é obrigatório.");
            }

            var fileType = fileTypeHeader.ToString().ToLower();
            var form = await req.ReadFormAsync();
            var file = form.Files["file"];
            if (file == null || file.Length == 0)
            {
                return new BadRequestObjectResult("Nenhum arquivo foi enviado.");
            }

            string connectionString = Environment.GetEnvironmentVariable("AzureWebJobsStorage") ?? "";
            string containerName = fileType;

            BlobClient blobClient = new BlobClient(connectionString, containerName, file.FileName);
            BlobContainerClient containerClient = new BlobContainerClient(containerName, containerName);

            await containerClient.CreateIfNotExistsAsync();
            await containerClient.SetAccessPolicyAsync(Azure.Storage.Blobs.Models.PublicAccessType.Blob);

            string blobName = file.FileName;
            var blob = containerClient.GetBlobClient(blobName);
            using (var stream = file.OpenReadStream())
            {
                await blob.UploadAsync(stream, overwrite: true);
            }

            _logger.LogInformation($"Arquivo {file.FileName} enviado com sucesso para o container {containerName}.");
            return new OkObjectResult(new { message = "Arquivo enviado com sucesso.", fileName = file.FileName, url = blob.Uri.ToString() });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao enviar o arquivo para o storage.");
            return new StatusCodeResult(StatusCodes.Status500InternalServerError);
        }
    }
}