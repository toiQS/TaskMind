var builder = DistributedApplication.CreateBuilder(args);

builder.AddProject<Projects.TaskMind_APIs>("taskmind-apis");
builder.AddProject<Projects.TaskMind_Apps>("taskmind-apps");

builder.Build().Run();
