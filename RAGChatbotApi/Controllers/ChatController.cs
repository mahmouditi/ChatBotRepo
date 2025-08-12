
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RAGChatbotApi.Models;
using RAGChatbotApi.Services;

namespace RAGChatbotApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ChatController : ControllerBase
    {
        private readonly VectorStoreService _vectorStore;
        private readonly GeminiService _geminiService;
        private readonly ChatMemoryService _chatMemory;

        public ChatController(VectorStoreService vectorStore, GeminiService geminiService, ChatMemoryService chatMemory)
        {
            _vectorStore = vectorStore;
            _geminiService = geminiService;
            _chatMemory = chatMemory;
        }

        [HttpPost("ask")]
        public async Task<IActionResult> Ask([FromBody] QuestionDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Question))
                return BadRequest("The question field is required.");

            var normalized = dto.Question.ToLower().Trim();

            // ✅ Handle "How many products" manually without LLM
            if (normalized.Contains("how many products") || normalized.Contains("كم عدد المنتجات") || normalized.Contains("عدد المنتجات"))
            {
                var count = _vectorStore.GetProductCount();
                return Ok(new { answer = $"There are {count} products in the store." });
            }

            // ✅ Use memory + context
            //var sessionId = HttpContext.Connection.Id;
            var sessionId = Request.Headers["X-Session-Id"].FirstOrDefault() ?? HttpContext.Connection.Id;

            var context = await _vectorStore.SearchAsync(dto.Question);
            var history = _chatMemory.GetConversationHistory(sessionId);
            var fullPrompt = $"Conversation so far:\n{history}\n\nUser: {dto.Question}\nAnswer:";

            var answer = await _geminiService.GenerateAnswerAsync(fullPrompt, context);
            _chatMemory.AddToMemory(sessionId, dto.Question, answer);

            return Ok(new { answer });
        }

        [HttpGet("memory")]
        public IActionResult GetMemory([FromHeader(Name = "X-Session-Id")] string sessionId)
        {
            if (string.IsNullOrWhiteSpace(sessionId))
                return BadRequest("Missing X-Session-Id header.");

            var history = _chatMemory.GetConversationHistory(sessionId);
            return Ok(new { sessionId, history });
        }



    }
}

