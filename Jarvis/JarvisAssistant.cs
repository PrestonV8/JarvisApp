using Jarvis.Services;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Speech.Synthesis;

namespace Jarvis
{
    public class JarvisAssistant
    {
        private readonly TaskService _taskService;
        private readonly NoteService _noteService;
        private readonly HttpClient _httpClient;
        private readonly List<Message> _conversationHistory;
        private readonly string _model = "qwen";
        private readonly string _ollamaBaseUrl = "http://localhost:11434";
        private readonly string _ollamaChatUrl;
        private readonly SpeechSynthesizer _synthesizer;

        private const string SystemPrompt =
            "You are Jarvis, a highly intelligent, witty, and efficient personal assistant. " +
            "You are modeled after the AI assistant from Iron Man — calm, precise, and occasionally dry in humor. " +
            "You help the user with tasks, answer questions, and keep track of things they tell you. " +
            "Keep responses concise and helpful unless asked to elaborate. " +
            "Address the user respectfully. Never break character.";

        public JarvisAssistant(TaskService taskService, NoteService noteService)
        {
            _taskService = taskService;
            _noteService = noteService;

            _httpClient = new HttpClient();
            _httpClient.Timeout = TimeSpan.FromSeconds(120);
            _conversationHistory = new List<Message>();
            _ollamaChatUrl = $"{_ollamaBaseUrl}/api/chat";

            _synthesizer = new SpeechSynthesizer();
            _synthesizer.SetOutputToDefaultAudioDevice();
            _synthesizer.Rate = 1;
            _synthesizer.Volume = 100;
        }

        public void Speak(string text) 
        {
            _synthesizer.SpeakAsync(text);
        }

        // --- Connection Checks ---

        public async Task<bool> IsOllamaRunningAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync(_ollamaBaseUrl);
                return response.IsSuccessStatusCode;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> IsModelAvailableAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync($"{_ollamaBaseUrl}/api/tags");
                var body = await response.Content.ReadAsStringAsync();
                return body.Contains(_model);
            }
            catch
            {
                return false;
            }
        }

        // --- Chat ---

        public async Task<string> ChatAsync(string userMessage)
        {
            string lowerInput = userMessage.ToLower();

            // --- Task Intents ---
            if (lowerInput.Contains("show tasks") || lowerInput.Contains("list tasks"))
            {
                return HandleShowTasks();
            }

            if (lowerInput.Contains("show completed") || lowerInput.Contains("list completed"))
            {
                return HandleShowCompletedTasks();
            }

            if (lowerInput.StartsWith("add task"))
            {
                string title = userMessage.Substring("add task".Length).Trim();
                return HandleAddTask(title);
            }

            if (lowerInput.StartsWith("complete task"))
            {
                string title = userMessage.Substring("complete task".Length).Trim();
                return HandleCompleteTask(title);
            }

            if (lowerInput.StartsWith("delete task"))
            {
                string title = userMessage.Substring("delete task".Length).Trim();
                return HandleDeleteTask(title);
            }

            // --- Note Intents ---
            if (lowerInput.Contains("show notes") || lowerInput.Contains("list notes"))
            {
                return HandleShowNotes();
            }

            if (lowerInput.StartsWith("add note"))
            {
                // Expected format: "add note Title: Content"
                string remainder = userMessage.Substring("add note".Length).Trim();
                return HandleAddNote(remainder);
            }

            if (lowerInput.StartsWith("delete note"))
            {
                string title = userMessage.Substring("delete note".Length).Trim();
                return HandleDeleteNote(title);
            }

            // --- Fall through to Ollama ---
            _conversationHistory.Add(new Message
            {
                Role = "user",
                Content = userMessage
            });

            var requestPayload = new OllamaChatRequest
            {
                Model = _model,
                Messages = BuildMessages(),
                Stream = false
            };

            try
            {
                var json = JsonSerializer.Serialize(requestPayload, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                });

                var content = new StringContent(json, Encoding.UTF8, "application/json");
                var response = await _httpClient.PostAsync(_ollamaChatUrl, content);

                if (!response.IsSuccessStatusCode)
                {
                    return $"[Error: Ollama returned status {response.StatusCode}. Is Ollama running?]";
                }

                var responseBody = await response.Content.ReadAsStringAsync();
                var ollamaResponse = JsonSerializer.Deserialize<OllamaChatResponse>(responseBody, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                string assistantReply = ollamaResponse?.Message?.Content ?? "[No response received]";

                _conversationHistory.Add(new Message
                {
                    Role = "assistant",
                    Content = assistantReply
                });

                return assistantReply;
            }
            catch (HttpRequestException)
            {
                return "[Error: Could not connect to Ollama. Make sure it's running with: ollama serve]";
            }
            catch (TaskCanceledException)
            {
                return "[Error: Request timed out. The model may be loading — try again in a moment.]";
            }
            catch (Exception ex)
            {
                return $"[Unexpected error: {ex.Message}]";
            }
        }

        // --- Task Handlers ---

        private string HandleShowTasks()
        {
            var tasks = _taskService.GetPendingTasks();

            if (tasks.Count == 0)
            {
                return "You have no pending tasks, sir.";
            }

            var sb = new StringBuilder();
            sb.AppendLine("Here are your pending tasks:");

            foreach (var task in tasks)
            {
                sb.AppendLine($"  - {task.Title} (Due: {task.DueDate})");
            }

            return sb.ToString();
        }

        private string HandleShowCompletedTasks()
        {
            var tasks = _taskService.GetCompletedTasks();

            if (tasks.Count == 0)
            {
                return "You have no completed tasks, sir.";
            }

            var sb = new StringBuilder();
            sb.AppendLine("Here are your completed tasks:");

            foreach (var task in tasks)
            {
                sb.AppendLine($"  - {task.Title}");
            }

            return sb.ToString();
        }

        private string HandleAddTask(string title)
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                return "Please provide a task title. Example: add task Buy groceries";
            }

            // Default due date to one week from today if none provided
            var task = _taskService.AddTask(title, DateOnly.FromDateTime(DateTime.Now.AddDays(7)));
            return $"Task added: \"{task.Title}\" (Due: {task.DueDate}), sir.";
        }

        private string HandleCompleteTask(string title)
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                return "Please provide the task name to complete. Example: complete task Buy groceries";
            }

            // Find task by title (case-insensitive)
            var tasks = _taskService.GetAllTasks();
            var match = tasks.Find(t => t.Title.ToLower().Contains(title.ToLower()));

            if (match == null)
            {
                return $"I couldn't find a task matching \"{title}\", sir.";
            }

            _taskService.CompleteTask(match.Id);
            return $"Task \"{match.Title}\" marked as complete, sir.";
        }

        private string HandleDeleteTask(string title)
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                return "Please provide the task name to delete. Example: delete task Buy groceries";
            }

            var tasks = _taskService.GetAllTasks();
            var match = tasks.Find(t => t.Title.ToLower().Contains(title.ToLower()));

            if (match == null)
            {
                return $"I couldn't find a task matching \"{title}\", sir.";
            }

            _taskService.DeleteTask(match.Id);
            return $"Task \"{match.Title}\" deleted, sir.";
        }

        // --- Note Handlers ---

        private string HandleShowNotes()
        {
            var notes = _noteService.GetAllNotes();

            if (notes.Count == 0)
            {
                return "You have no saved notes, sir.";
            }

            var sb = new StringBuilder();
            sb.AppendLine("Here are your notes:");

            foreach (var note in notes)
            {
                sb.AppendLine($"  - {note.Title}: {note.Content}");
            }

            return sb.ToString();
        }

        private string HandleAddNote(string remainder)
        {
            if (string.IsNullOrWhiteSpace(remainder))
            {
                return "Please provide a title and content. Example: add note WiFi Password: ABC123";
            }

            // Expected format: "Title: Content"
            var parts = remainder.Split(':', 2);

            if (parts.Length < 2)
            {
                return "Please use the format: add note Title: Content";
            }

            string title = parts[0].Trim();
            string content = parts[1].Trim();

            var note = _noteService.AddNote(title, content);
            return $"Note saved: \"{note.Title}\", sir.";
        }

        private string HandleDeleteNote(string title)
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                return "Please provide the note title to delete. Example: delete note WiFi Password";
            }

            var notes = _noteService.GetAllNotes();
            var match = notes.Find(n => n.Title.ToLower().Contains(title.ToLower()));

            if (match == null)
            {
                return $"I couldn't find a note matching \"{title}\", sir.";
            }

            _noteService.DeleteNote(match.Id);
            return $"Note \"{match.Title}\" deleted, sir.";
        }

        public void ClearHistory()
        {
            _conversationHistory.Clear();
        }

        private List<Message> BuildMessages()
        {
            var messages = new List<Message>
            {
                new Message { Role = "system", Content = SystemPrompt }
            };

            int startIndex = Math.Max(0, _conversationHistory.Count - 20);
            for (int i = startIndex; i < _conversationHistory.Count; i++)
            {
                messages.Add(_conversationHistory[i]);
            }

            return messages;
        }
    }

    // --- Data Models ---

    public class Message
    {
        public string Role { get; set; }
        public string Content { get; set; }
    }

    public class OllamaChatRequest
    {
        public string Model { get; set; }
        public List<Message> Messages { get; set; }
        public bool Stream { get; set; }
    }

    public class OllamaChatResponse
    {
        public Message Message { get; set; }
        public bool Done { get; set; }
    }
}