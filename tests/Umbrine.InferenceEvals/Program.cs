using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Umbrine.InferenceEvals;
using Umbrine.ServiceDefaults;

int exitCode;
try
{
    var builder = Host.CreateApplicationBuilder(args);
    DirectEvaluationConfiguration.Apply(builder.Configuration);
    builder.AddServiceDefaults();
    using var host = builder.Build();
    await host.StartAsync();
    try
    {
        var cancellationToken = host
            .Services.GetRequiredService<IHostApplicationLifetime>()
            .ApplicationStopping;
        exitCode = await EvaluationRunner.RunAsync(builder.Configuration, cancellationToken);
    }
    finally
    {
        await host.StopAsync();
    }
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

return exitCode;
