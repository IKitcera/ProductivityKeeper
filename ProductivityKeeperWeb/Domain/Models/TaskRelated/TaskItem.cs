using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;

namespace ProductivityKeeperWeb.Domain.Models.TaskRelated
{
    public class TaskItem
    {
        public int Id { get; set; }
        public string Text { get; set; }
        public bool IsChecked { get; set; }
        public int Position { get; set; } = 0;
        public float? ExecutionDuration { get; set; }
        // time actually spent on the task, summed over all its stopwatch sessions
        public int ActualDurationSeconds { get; set; } = 0;

        public DateTime? Deadline { get; set; }
        public DateTime? DoneDate { get; set; }

        //-----Habbits
        public bool IsRepeatable { get; set; } = false;
        public int? TimesToRepeat { get; set; }
        public int? GoalRepeatCount { get; set; }

        public double? HabbitIntervalInHours { get; set; }
        
        public IEnumerable<Subcategory> Subcategories { get; set; } = new List<Subcategory>();
        public ICollection<Tag> Tags { get => Subcategories
                .Select(s => Tag.GetTag(Id, s)).ToList(); } 

        [JsonIgnore]
        public DateTime DateOfCreation { get; set; }
        public TaskItem()
        {
            DateOfCreation = DateTime.Now;
        }
    }
}
