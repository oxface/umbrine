using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Umbrine.InferenceEvals;
using Umbrine.ServiceDefaults;

var builder = Host.CreateApplicationBuilder(args);
builder.AddServiceDefaults();
using var host = builder.Build();
await host.StartAsync();
int exitCode;
try
{
    var cancellationToken = host
        .Services.GetRequiredService<IHostApplicationLifetime>()
        .ApplicationStopping;
    exitCode = await EvaluationRunner.RunAsync(builder.Configuration, cancellationToken);
}
catch (OperationCanceledException)
{
    Console.Error.WriteLine("Evaluation cancelled; inspect any partial results before restarting.");
    exitCode = 130;
}
catch (Exception error)
{
    // Provider/configuration exception text can contain content or credentials.
    Console.Error.WriteLine(
        $"Evaluation failed ({error.GetType().Name}). Check the documented configuration keys."
    );
    exitCode = 1;
}

await host.StopAsync();
return exitCode;
