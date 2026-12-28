namespace Protocolai.Api.Http;

internal static class ContentSniffing
{
    /// <summary>
    /// Impede que o navegador interprete uma resposta como outro tipo de conteúdo, como um arquivo enviado
    /// por usuário aberto como página. Deve ser o primeiro middleware.
    /// </summary>
    public static IApplicationBuilder UseNoSniff(this IApplicationBuilder app) =>
        app.Use((context, next) =>
        {
            // O tratador de exceções limpa os cabeçalhos; OnStarting roda depois dele.
            context.Response.OnStarting(() =>
            {
                context.Response.Headers.XContentTypeOptions = "nosniff";
                return Task.CompletedTask;
            });
            return next(context);
        });
}