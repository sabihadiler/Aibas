using System;
using System.Collections.Generic;

namespace BankTooln.UI.Models
{
    public class SearchTracker<T>
    {
        public string Query { get; private set; } = string.Empty;
        public List<T> Matches { get; } = new List<T>();
        public int CurrentIndex { get; private set; } = -1;

        public string CounterText => Matches.Count > 0 ? $"{CurrentIndex + 1} / {Matches.Count}" : "0 / 0";
        public bool HasMatches => Matches.Count > 0;

        public void Clear()
        {
            Query = string.Empty;
            Matches.Clear();
            CurrentIndex = -1;
        }

        public void Initialize(string query, IEnumerable<T> allItems, Func<T, string, bool> predicate)
        {
            Clear();
            Query = query;

            if (string.IsNullOrWhiteSpace(query))
            {
                return;
            }

            foreach (var item in allItems)
            {
                if (predicate(item, query))
                {
                    Matches.Add(item);
                }
            }

            if (Matches.Count > 0)
            {
                CurrentIndex = 0;
            }
        }

        public void Initialize(string query, List<T> matches)
        {
            Clear();
            Query = query;
            
            if (string.IsNullOrWhiteSpace(query))
            {
                return;
            }

            Matches.AddRange(matches);
            if (Matches.Count > 0)
            {
                CurrentIndex = 0;
            }
        }

        public T? GetCurrentMatch()
        {
            if (CurrentIndex >= 0 && CurrentIndex < Matches.Count)
            {
                return Matches[CurrentIndex];
            }
            return default;
        }

        public void NavigateNext()
        {
            if (Matches.Count > 0)
            {
                CurrentIndex = (CurrentIndex + 1) % Matches.Count;
            }
        }

        public void NavigatePrev()
        {
            if (Matches.Count > 0)
            {
                CurrentIndex = (CurrentIndex - 1 + Matches.Count) % Matches.Count;
            }
        }
    }
}
