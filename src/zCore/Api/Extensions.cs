using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Exiled.API.Features;

namespace zCore.API
{
    public abstract class Extension
    {
        internal static bool ValidId(string id) => id != null && Regex.IsMatch(id, @"^[a-z0-9][a-z0-9._-]{1,63}\z");

        protected Extension(string id, string name)
        {
            if (!ValidId(id) || string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Niepoprawne ID lub nazwa.");
            Id = id;
            Name = name;
        }

        internal string InstanceKey { get; } = Guid.NewGuid().ToString("N");
        public string Id { get; }
        public string Name { get; }
    }

    public sealed class Registry<T> where T : Extension
    {
        private readonly Dictionary<string, T> entries = new();
        private bool closed;
        internal Registry() { }
        private IReadOnlyList<T> snapshot;
        public IReadOnlyList<T> Items => snapshot ??= Array.AsReadOnly(entries.Values.ToArray());
        internal T Find(string id) => id != null && entries.TryGetValue(id, out var item) ? item : null;

        public IDisposable Register(T extension)
        {
            if (closed) throw new ObjectDisposedException(nameof(Registry<T>));
            if (extension == null) throw new ArgumentNullException(nameof(extension));
            entries.Add(extension.Id, extension);
            snapshot = null;
            return new Handle(() => { entries.Remove(extension.Id); snapshot = null; });
        }

        internal bool Has(T item) => item != null && entries.TryGetValue(item.Id, out var current) && current == item;
        internal void Close() { closed = true; entries.Clear(); snapshot = null; }

        private sealed class Handle : IDisposable
        {
            private Action remove;
            public Handle(Action remove) => this.remove = remove;
            public void Dispose() { remove?.Invoke(); remove = null; }
        }
    }

    public sealed class TabletApp : Extension
    {
        public TabletApp(string id, string name, Func<Player, string> read, Func<Player, string> activate = null,
            Func<Player, bool> available = null) : base(id, name)
        {
            Read = read ?? throw new ArgumentNullException(nameof(read));
            Activate = activate;
            Available = available ?? (_ => true);
        }
        internal Func<Player, bool> Available { get; }
        internal Func<Player, string> Read { get; }
        internal Func<Player, string> Activate { get; }
    }

    public sealed class Contract : Extension
    {
        public Contract(string id, string name, Func<Player, bool> available, Func<Player, bool> completed)
            : base(id, name)
        {
            Available = available ?? throw new ArgumentNullException(nameof(available));
            Completed = completed ?? throw new ArgumentNullException(nameof(completed));
        }
        internal Func<Player, bool> Available { get; }
        internal Func<Player, bool> Completed { get; }
    }

    public sealed class RoundEvent : Extension
    {
        public RoundEvent(string id, string name, Action start, Action stop, int seconds = 60) : base(id, name)
        {
            Start = start ?? throw new ArgumentNullException(nameof(start));
            Stop = stop ?? throw new ArgumentNullException(nameof(stop));
            if (id == "stop" || Enum.TryParse<Features.Incident>(id, true, out _))
                throw new ArgumentException("ID zarezerwowane przez zCore.", nameof(id));
            Seconds = Math.Min(600, Math.Max(5, seconds));
        }
        public int Seconds { get; }
        internal Action Start { get; }
        internal Action Stop { get; }
    }
}
