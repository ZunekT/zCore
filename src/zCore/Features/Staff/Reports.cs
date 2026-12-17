using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using Exiled.API.Features;

namespace zCore.Staff
{
    /// <summary>Zgłoszenia graczy: kolejka w panelu ADMIN, powiadomienie ekipy, webhook Discord, gdy nikogo z ekipy nie ma.</summary>
    public sealed class Reports
    {
        private readonly Plugin plugin;
        private readonly Dictionary<string, DateTime> cooldown = new();

        public Reports(Plugin plugin) => this.plugin = plugin;

        private StaffSystem Staff => plugin.Staff;

        public IEnumerable<Report> Open => Staff.Data.Reports.Where(r => r.Verdict == "")
            .OrderByDescending(r => Staff.Data.Reports.Count(x => x.Verdict == "" && x.TargetId == r.TargetId)).ThenBy(r => r.At);

        public int OpenCount => Staff.Data.Reports.Count(r => r.Verdict == "");

        public int Against(string userId) => Staff.Data.Reports.Count(r => r.TargetId == userId && r.At > DateTime.UtcNow.AddDays(-1));

        public bool File(Player reporter, Player target, string reason, out string response)
        {
            if (target == null || target == reporter) { response = "Wybierz innego gracza."; return false; }
            if (cooldown.TryGetValue(reporter.UserId, out var until) && until > DateTime.UtcNow)
            {
                response = $"Kolejne zgloszenie za {(int)(until - DateTime.UtcNow).TotalSeconds} s.";
                return false;
            }
            cooldown[reporter.UserId] = DateTime.UtcNow.AddSeconds(60);
            var report = new Report
            {
                Id = Staff.Data.NextReport++, ReporterId = reporter.UserId, Reporter = reporter.Nickname,
                TargetId = target.UserId, Target = target.Nickname, Reason = reason, At = DateTime.UtcNow,
            };
            Staff.Data.Reports.Add(report);
            if (Staff.Data.Reports.Count > 500) Staff.Data.Reports.RemoveAll(r => r.Verdict != "" && r.At < DateTime.UtcNow.AddDays(-7));
            Staff.Save();
            int staffOnline = 0;
            foreach (var admin in Player.List.Where(p => Staff.Has(p, Nodes.Reports)))
            {
                staffOnline++;
                if (Staff.OnDuty(admin))
                    Ui.Notify(admin, Overlay.Red, $"ZGLOSZENIE #{report.Id}", $"{reporter.Nickname} -> {target.Nickname}: {reason}");
            }
            if (staffOnline == 0) Webhook(report);
            response = $"Zgloszenie #{report.Id} wyslane do ekipy.";
            return true;
        }

        public string Take(Player admin, Report report)
        {
            report.TakenBy = admin.Nickname;
            Staff.Save();
            plugin.Admin.Audit(admin.Nickname, report.Target, "zgloszenie", $"#{report.Id} przejete", true);
            return $"Przejales zgloszenie #{report.Id}.";
        }

        public string Close(Player admin, Report report, bool valid)
        {
            report.Verdict = valid ? "zasadne" : "niezasadne";
            if (report.TakenBy == "") report.TakenBy = admin.Nickname;
            Staff.Save();
            plugin.Admin.Audit(admin.Nickname, report.Target, "zgloszenie", $"#{report.Id} {report.Verdict}", true);
            var reporter = Player.Get(report.ReporterId);
            if (reporter != null) Overlay.Toast(reporter, valid ? Overlay.Green : Overlay.Blue, $"ZGLOSZENIE #{report.Id}", valid ? "Uznane, dziekujemy." : "Zamkniete bez kary.");
            return $"#{report.Id}: {report.Verdict}.";
        }

        private void Webhook(Report report)
        {
            string url = plugin.Config.ReportWebhook;
            if (string.IsNullOrWhiteSpace(url) || !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return;
            string text = $"Zgloszenie #{report.Id} na {Server.Name}: {report.Reporter} -> {report.Target} ({report.TargetId}): {report.Reason}";
            string json = "{\"content\":\"" + text.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", " ") + "\"}";
            Task.Run(() =>
            {
                try
                {
                    using var client = new WebClient();
                    client.Headers[HttpRequestHeader.ContentType] = "application/json";
                    client.UploadData(url, Encoding.UTF8.GetBytes(json));
                }
                catch (Exception e) { Log.Warn("Webhook zgloszen • " + e.Message); }
            });
        }
    }
}
