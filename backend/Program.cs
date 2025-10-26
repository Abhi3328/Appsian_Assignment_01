// --- 1. ALL USING STATEMENTS ---
// Make sure TaskItem.cs uses "namespace backend.Models"
using backend.Models;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Concurrent;
using Microsoft.AspNetCore.Http;
// Add any other 'using' you need here

// --- 2. ALL TOP-LEVEL EXECUTABLE STATEMENTS ---
var builder = WebApplication.CreateBuilder(args);

// Add Swagger/OpenAPI for API documentation
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// This policy name will be used later
var MyAllowSpecificOrigins = "_myAllowSpecificOrigins";

// **IMPORTANT: Add CORS services**
builder.Services.AddCors(options =>
{
    options.AddPolicy(name: MyAllowSpecificOrigins,
      policy =>
      {
          policy.AllowAnyOrigin() // <-- THIS IS THE FIX
                .AllowAnyHeader()
                .AllowAnyMethod();
      });
});

// **Use in-memory data storage**
builder.Services.AddSingleton<ConcurrentDictionary<Guid, TaskItem>>();

var app = builder.Build();

// Configure HTTP Pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// **IMPORTANT: Use the CORS policy**
app.UseCors(MyAllowSpecificOrigins);

// Map API Endpoints
var taskApi = app.MapGroup("/api/tasks");

// GET /api/tasks
taskApi.MapGet("/", (ConcurrentDictionary<Guid, TaskItem> db) =>
{
    return Results.Ok(db.Values.OrderBy(t => t.Id));
});

// POST /api/tasks
taskApi.MapPost("/", (
    [FromBody] AddTaskRequest request,
    ConcurrentDictionary<Guid, TaskItem> db) =>
{
    var task = new TaskItem
    {
        Id = Guid.NewGuid(),
        Description = request.Description,
        IsCompleted = false
    };

    db[task.Id] = task;

    return Results.Created($"/api/tasks/{task.Id}", task);
});

// PUT /api/tasks/{id}
taskApi.MapPut("/{id}", (
    Guid id,
    [FromBody] UpdateTaskRequest request,
    ConcurrentDictionary<Guid, TaskItem> db) =>
{
    if (!db.TryGetValue(id, out var task))
    {
        return Results.NotFound();
    }

    task.IsCompleted = request.IsCompleted;
    db[id] = task;

    return Results.NoContent();
});

// DELETE /api/tasks/{id}
taskApi.MapDelete("/{id}", (Guid id, ConcurrentDictionary<Guid, TaskItem> db) =>
{
    if (db.TryRemove(id, out _))
    {
        return Results.NoContent();
    }

    return Results.NotFound();
});

// Run the App
app.Run();

// --- 3. ALL TYPE DECLARATIONS ---
// Records must be at the end of the file
record AddTaskRequest(string Description);
record UpdateTaskRequest(bool IsCompleted);