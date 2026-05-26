using Jarvis.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace Jarvis.Services
{
    public class NoteService
    {
        private readonly StorageService _storageService;
        private List<NoteModel> _notes;

        public NoteService(StorageService storageService) 
        {
            _storageService = storageService;
            _notes = _storageService.LoadNotes();
        }

        public NoteModel AddNote(string title, string content) 
        {
            NoteModel note = new NoteModel 
            {
                Title = title,
                Content = content
            };

            _notes.Add(note);
            _storageService.SaveNote(_notes);

            return note;
        }

        public bool DeleteNote(Guid id)
        {
            var note = _notes.FirstOrDefault(n => n.Id == id);

            if (note == null)
            {
                return false;
            }

            _notes.Remove(note);
            _storageService.SaveNote(_notes);

            return true;
        }

        public List<NoteModel> GetAllNotes() 
        {
            return _notes;
        }
    }
}
