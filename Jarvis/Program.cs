using Jarvis.Services;
using System;
using System.Threading.Tasks;

namespace Jarvis
{
    class Program
    {
        static async Task Main(string[] args)
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("===========================================");
            Console.WriteLine("        J.A.R.V.I.S - Online         ");
            Console.WriteLine("  Just A Rather Very Intelligent System  ");
            Console.WriteLine("===========================================");
            Console.ResetColor();
            Console.WriteLine();

            //var assistant = new JarvisAssistant();
            var storageService = new StorageService();
            var taskService = new TaskService(storageService);
            var noteService = new NoteService(storageService);
            var assistant = new JarvisAssistant(taskService, noteService);

            // --- Step 1: Check Ollama is running ---
            Console.Write("Checking Ollama connection...  ");
            bool isConnected = await assistant.IsOllamaRunningAsync();

            if (!isConnected)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("FAILED");
                Console.WriteLine();
                Console.WriteLine("ERROR: Cannot reach Ollama at http://localhost:11434");
                Console.WriteLine("Please run 'ollama serve' in your terminal and try again.");
                Console.ResetColor();
                Console.WriteLine("\nPress any key to exit...");
                Console.ReadKey();
                return;
            }

            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("Connected");
            Console.ResetColor();

            // --- Step 2: Check model is available ---
            Console.Write("Checking model availability... ");
            bool modelReady = await assistant.IsModelAvailableAsync();

            if (!modelReady)
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine("NOT FOUND");
                Console.WriteLine();
                Console.WriteLine("WARNING: Model 'qwen' was not found in Ollama.");
                Console.WriteLine("Please run: ollama pull qwen");
                Console.ResetColor();
                Console.WriteLine("\nPress any key to exit...");
                Console.ReadKey();
                return;
            }

            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("qwen ready");
            Console.ResetColor();

            // --- Step 3: All good, start chat ---
            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("Jarvis is online. How can I assist you?");
            Console.ResetColor();
            Console.WriteLine();
            Console.WriteLine("Type your message and press Enter. Type 'exit' to quit.");
            Console.WriteLine("Available commands:");
            Console.WriteLine("  add task <title>          — Add a new task");
            Console.WriteLine("  complete task <title>     — Mark a task complete");
            Console.WriteLine("  delete task <title>       — Delete a task");
            Console.WriteLine("  list tasks                — Show pending tasks");
            Console.WriteLine("  show completed            — Show completed tasks");
            Console.WriteLine("  add note <title>: <text>  — Save a note");
            Console.WriteLine("  delete note <title>       — Delete a note");
            Console.WriteLine("  list notes                — Show all notes");
            Console.WriteLine("  clear                     — Reset conversation");
            Console.WriteLine("  exit                      — Quit Jarvis");
            Console.WriteLine();
            Console.WriteLine();

            while (true)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.Write("You: ");
                Console.ResetColor();

                string input = Console.ReadLine()?.Trim();

                if (string.IsNullOrEmpty(input)) continue;

                if (input.ToLower() == "exit")
                {
                    Console.ForegroundColor = ConsoleColor.Cyan;
                    Console.WriteLine("Jarvis: Goodbye. Stay brilliant.");
                    Console.ResetColor();
                    break;
                }

                if (input.ToLower() == "clear")
                {
                    assistant.ClearHistory();
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine("Jarvis: Conversation history cleared. Fresh start, sir.");
                    Console.ResetColor();
                    Console.WriteLine();
                    continue;
                }

                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.Write("Jarvis: ");
                Console.ResetColor();

                string response = await assistant.ChatAsync(input);
                Console.WriteLine(response);
                assistant.Speak(response);
                Console.WriteLine();
            }
        }
    }
}