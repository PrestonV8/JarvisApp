using Jarvis.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Jarvis.Services
{
    public class TaskService
    {
        private List<TaskModel> _tasks;
        private readonly StorageService _storageService;

        public TaskService(StorageService storageService) 
        {
            _storageService = storageService;
            _tasks = _storageService.LoadTasks();
        }

        public TaskModel AddTask(string title, DateOnly dueDate) 
        {
            var task = new TaskModel();
            task.Title = title;
            task.DueDate = dueDate;

            _tasks.Add(task);
            _storageService.SaveTasks(_tasks);

            return task;
        }

        public bool CompleteTask(Guid id) 
        {
            var task = _tasks.FirstOrDefault(t => t.Id == id);

            if (task == null)
            {
                return false;
            }

            task.IsCompleted = true;                  // ← actually complete it
            _storageService.SaveTasks(_tasks);        // ← persist the change
            return true;
        }

        public bool DeleteTask(Guid id) 
        {
            var task = _tasks.FirstOrDefault(t => t.Id == id);

            if (task == null)
            {
                return false;
            }

            _tasks.Remove(task);                      // ← actually remove it
            _storageService.SaveTasks(_tasks);        // ← persist the change
            return true;
        }

        public List<TaskModel> GetAllTasks() 
        {
            return _tasks;
        }

        public List<TaskModel> GetPendingTasks() 
        {
            List<TaskModel> pendingTasks = new List<TaskModel>();
            foreach (var task in _tasks) 
            {
                if (task.IsCompleted == false) 
                {
                    pendingTasks.Add(task);
                }
            }

            return pendingTasks;
        }

        public List<TaskModel> GetCompletedTasks() 
        {
            List<TaskModel> completedTasks = new List<TaskModel>();
            foreach (var task in _tasks) 
            {
                if (task.IsCompleted == true) 
                {
                    completedTasks.Add(task);
                }
            }

            return completedTasks;
        }
    }
}
