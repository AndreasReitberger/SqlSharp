using System;

namespace AndreasReitberger.SQL.Events
{
    public class DatabaseQueryResultEventArgs : EventArgs
    {
        public string SqlCommand { get; set; } = string.Empty;
        public TimeSpan Duration { get; set; }
    }
}
