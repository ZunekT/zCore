using System;
using System.Collections.Generic;
using System.IO;
using Exiled.API.Features;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace zCore.Staff
{
    public sealed class Punishment
    {
        public string UserId { get; set; } = "";
        public string Nick { get; set; } = "";
        public string Type { get; set; } = "";
        public string Reason { get; set; } = "";
        public string Admin { get; set; } = "";
        public DateTime At { get; set; }
        public string Length { get; set; } = "";
    }

    public sealed class Note
    {
        public string Admin { get; set; } = "";
        public DateTime At { get; set; }
        public string Text { get; set; } = "";
    }

    public sealed class Report
    {
        public int Id { get; set; }
        public string ReporterId { get; set; } = "";
        public string Reporter { get; set; } = "";
        public string TargetId { get; set; } = "";
        public string Target { get; set; } = "";
        public string Reason { get; set; } = "";
        public DateTime At { get; set; }
        public string TakenBy { get; set; } = "";
        /// <summary>Puste = otwarte, inaczej „zasadne” albo „niezasadne”.</summary>
        public string Verdict { get; set; } = "";
    }

    /// <summary>Wybory gracza z zakładki VIP: klasa, kolor odznaki, motyw menu.</summary>
    public sealed class VipChoice
    {
        public string Class { get; set; } = "";
        public string Badge { get; set; } = "";
        public string Theme { get; set; } = "";
        public bool Gradient { get; set; }
    }

    /// <summary>Wszystko, co trzyma ekipa: rangi, kary, notatki, zgłoszenia, moduły. Jeden plik YAML, wspólny dla serwerów sieci.</summary>
    public sealed class StaffData
    {
        public RankBook Book { get; set; } = new();
        public List<Punishment> Punishments { get; set; } = new();
        public Dictionary<string, List<Note>> Notes { get; set; } = new();
        public List<Report> Reports { get; set; } = new();
        public int NextReport { get; set; } = 1;
        /// <summary>Moduł → tryb: on, off, staff albo liczba 1–99 (procent graczy). Brak wpisu = on.</summary>
        public Dictionary<string, string> Modules { get; set; } = new();
        public Dictionary<string, double> DutyHours { get; set; } = new();
        public Dictionary<string, VipChoice> Vip { get; set; } = new();
        public bool Maintenance { get; set; }

        private static readonly ISerializer Writer = new SerializerBuilder().WithNamingConvention(UnderscoredNamingConvention.Instance).Build();
        private static readonly IDeserializer Reader = new DeserializerBuilder().WithNamingConvention(UnderscoredNamingConvention.Instance)
            .IgnoreUnmatchedProperties().Build();

        public static StaffData Load(string path)
        {
            StaffData data = null;
            if (File.Exists(path)) data = Reader.Deserialize<StaffData>(File.ReadAllText(path));
            data ??= new StaffData();
            if (data.Book.Ranks.Count == 0) data.Book.Ranks = RankBook.Defaults();
            return data;
        }

        public bool Save(string path)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                AtomicFile.Write(path, Writer.Serialize(this));
                return true;
            }
            catch (Exception e)
            {
                Log.Error("Zapis staff.yml • " + e.Message);
                return false;
            }
        }
    }
}
