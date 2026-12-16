using NovaisBoost.Server.Cli;

return await ServerCli.RunAsync(
    args,
    Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development",
    Environment.GetEnvironmentVariable("ConnectionStrings__Database"),
    Environment.GetEnvironmentVariable("Admin__TotpEncryptionKey"),
    Console.Out,
    CancellationToken.None);
