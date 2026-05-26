using Jarvis.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace Jarvis.Services
{
    public class StorageService
    {
        private readonly string _tasksFilePath;
        private readonly string _notesFilePath;

        public StorageService() 
        {
            _tasksFilePath = @"C:\Users\prest\source\repos\JarvisApp\Jarvis\tasks.json";
            _notesFilePath = @"C:\Users\prest\source\repos\JarvisApp\Jarvis\notes.json";
        }

        public void SaveTasks(List<TaskModel> tasks) 
        {
            var options = new JsonSerializerOptions
            {
                WriteIndented = true
            };

            string json = JsonSerializer.Serialize(tasks);
            File.WriteAllText(_tasksFilePath, json);
        }

        public List<TaskModel> LoadTasks() 
        {
            // Add this check in between
            string json = File.ReadAllText(_tasksFilePath);

            if (string.IsNullOrWhiteSpace(json))
            {
                return new List<TaskModel>();
            }

            return JsonSerializer.Deserialize<List<TaskModel>>(json);
        }

        public void SaveNote(List<NoteModel> notes) 
        {
            var options = new JsonSerializerOptions
            {
                WriteIndented = true
            };

            string json = JsonSerializer.Serialize(notes, options);
            File.WriteAllText(_notesFilePath, json);
        }

        public List<NoteModel> LoadNotes() 
        {
            // Add this check in between
            string json = File.ReadAllText(_tasksFilePath);

            if (string.IsNullOrWhiteSpace(json))
            {
                return new List<NoteModel>();
            }

            return JsonSerializer.Deserialize<List<NoteModel>>(json);
        }
    }
}
