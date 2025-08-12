using RAGChatbotApi.Models;
using System.Text.Json;
namespace RAGChatbotApi.Services
{
        public class VectorStoreService
        {
            private readonly List<(string ChunkText, float[] Embedding)> _chunks = new();
            private readonly EmbeddingService _embeddingService;

            public VectorStoreService(EmbeddingService embeddingService)
            {
                _embeddingService = embeddingService;
            }

        public async Task LoadChunksAsync(string jsonPath)
        {
            var json = await File.ReadAllTextAsync(jsonPath);
            var products = JsonSerializer.Deserialize<List<Product>>(json);

            foreach (var product in products)
            {
                var chunk = $"{product.Name}. Brand: {product.Brand}. Type: {product.Type}. Price: {product.Price}. Description: {product.Description}";
                var embedding = await _embeddingService.GetEmbeddingAsync(chunk);
                _chunks.Add((chunk, embedding));
            }
        }
        public async Task<List<Product>> GetAllProductsAsync()
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Data", "products.json");
            var json = await File.ReadAllTextAsync(path);
            return JsonSerializer.Deserialize<List<Product>>(json);
        }
        public async Task<List<string>> SearchAsync(string query, int topK = 5)
            {
                var queryEmbedding = await _embeddingService.GetEmbeddingAsync(query);
                return _chunks
                    .Select(c => new { c.ChunkText, Score = CosineSimilarity(queryEmbedding, c.Embedding) })
                    .OrderByDescending(x => x.Score)
                    .Take(topK)
                    .Select(x => x.ChunkText)
                    .ToList();
            }
            private float CosineSimilarity(float[] a, float[] b)
            {
                float dot = 0, normA = 0, normB = 0;
                for (int i = 0; i < a.Length; i++)
                {
                    dot += a[i] * b[i];
                    normA += a[i] * a[i];
                    normB += b[i] * b[i];
                }
                return dot / (float)(Math.Sqrt(normA) * Math.Sqrt(normB));
            }
            public int GetProductCount()
            {
                return _chunks.Count;
            }
        }
}
