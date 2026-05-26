using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Jarvis.Models
{
    public class TaskModel
    {
        public string Title { get; set; }
        public DateOnly DueDate { get; set; }
        public bool IsCompleted { get; set; }
        public Guid Id { get; set; }
        public DateTime CreatedDate { get; set; }

        public TaskModel()
        {
            Id = Guid.NewGuid();
            CreatedDate = DateTime.Now;
            IsCompleted = false;
        }
    }
}
