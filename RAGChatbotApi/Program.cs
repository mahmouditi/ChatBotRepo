using RAGChatbotApi.Services;
using System.Text.Json;

namespace RAGChatbotApi
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.

            builder.Services.AddControllers()
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
                });
           
            builder.Services.AddOpenApi();

            builder.Services.AddSingleton<EmbeddingService>();
            builder.Services.AddSingleton<VectorStoreService>();
            builder.Services.AddSingleton<GeminiService>();

            builder.Services.AddSingleton<ChatMemoryService>();
            builder.Services.AddLogging();

            builder.Services.AddControllers();

            // Enable CORS for Angular frontend
            builder.Services.AddCors(options =>
            {
                options.AddPolicy("AllowAngular",
                    policy =>
                    {
                        policy.WithOrigins("http://localhost:4200") // Angular dev server
                              .AllowAnyHeader()
                              .AllowAnyMethod();
                    });
            });

            var app = builder.Build();

            // Load vector data (awaited properly)
            using (var scope = app.Services.CreateScope())
            {
                var vectorStore = scope.ServiceProvider.GetRequiredService<VectorStoreService>();

                // Ensure path is correct
                var path = Path.Combine(AppContext.BaseDirectory, "Data", "products.json");
                await vectorStore.LoadChunksAsync(path);
            }

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
            }
            app.UseStaticFiles(); // Add this before UseRouting or after UseAuthorization
            app.UseHttpsRedirection();

            app.UseCors("AllowAngular");
            app.UseAuthorization();

            app.MapControllers();

            app.Run();
        }
    }
}
