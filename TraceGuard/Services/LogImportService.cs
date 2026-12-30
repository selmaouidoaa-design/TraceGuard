using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TraceGuard.Data;
using TraceGuard.Models;

namespace TraceGuard.Services;

public class ImportResult
{
    public int Imported { get; set; }
    public int Rejected { get; set; }
    public List<string> Errors { get; } = new();   // seules les premières erreurs sont gardées
    public string? FatalError { get; set; }        // fichier entièrement illisible
}

public class LogImportService
{
    private const int MaxErrorsShown = 20;
    private readonly ApplicationDbContext _db;

    public LogImportService(ApplicationDbContext db)
    {
        _db = db;
    }

    // Enregistrement brut, avant validation : tout est du texte
    private sealed class RawRecord
    {
        public string Position { get; set; } = string.Empty;   // "ligne 5" ou "élément 3"
        public string RawData { get; set; } = string.Empty;    // contenu original, conservé pour l'investigation
        public string? Timestamp { get; set; }
        public string? EventType { get; set; }
        public string? SourceIp { get; set; }
        public string? UserName { get; set; }
        public string? Message { get; set; }
    }

    // Une ligne CSV après découpage en champs
    private sealed class CsvRow
    {
        public int Line { get; set; }                           // numéro de la ligne dans le fichier
        public string Raw { get; set; } = string.Empty;         // texte original de la ligne
        public List<string> Fields { get; set; } = new();
    }

    public async Task<ImportResult> ImportAsync(Stream stream, string extension, string sourceName)
    {
        var result = new ImportResult();

        // 1. Lecture
        List<RawRecord> records;
        try
        {
            records = extension == ".json" ? await ReadJsonAsync(stream) : ReadCsv(stream);
        }
        catch (Exception ex) when (ex is JsonException or InvalidDataException)
        {
            result.FatalError = "Fichier illisible : " + ex.Message;
            return result;
        }

        // 2. La source : on la retrouve par son nom, sinon on la prépare (elle ne sera enregistrée
        //    que si au moins un événement est valide)
        var source = await _db.LogSources.FirstOrDefaultAsync(s => s.Name == sourceName)
                     ?? new LogSource { Name = sourceName };

        // 3. Validation et normalisation, enregistrement par enregistrement
        var events = new List<SecurityEvent>();
        foreach (var record in records)
        {
            var (securityEvent, error) = Validate(record, source);
            if (securityEvent is not null)
            {
                events.Add(securityEvent);
            }
            else
            {
                result.Rejected++;
                if (result.Errors.Count < MaxErrorsShown)
                {
                    result.Errors.Add($"{record.Position} : {error}");
                }
            }
        }

        // 4. Un seul SaveChanges : tout est enregistré ou rien (transaction implicite)
        if (events.Count > 0)
        {
            _db.SecurityEvents.AddRange(events);
            await _db.SaveChangesAsync();
        }

        result.Imported = events.Count;
        return result;
    }

    // ---------- Lecture JSON ----------
    private static async Task<List<RawRecord>> ReadJsonAsync(Stream stream)
    {
        using var doc = await JsonDocument.ParseAsync(stream);
        if (doc.RootElement.ValueKind != JsonValueKind.Array)
        {
            throw new JsonException("Le fichier JSON doit contenir un tableau d'objets.");
        }

        var records = new List<RawRecord>();
        var index = 0;
        foreach (var element in doc.RootElement.EnumerateArray())
        {
            index++;
            records.Add(new RawRecord
            {
                Position = $"élément {index}",
                RawData = element.GetRawText(),
                Timestamp = JsonField(element, "timestamp"),
                EventType = JsonField(element, "eventType"),
                SourceIp = JsonField(element, "sourceIp"),
                UserName = JsonField(element, "userName"),
                Message = JsonField(element, "message")
            });
        }
        return records;
    }

    private static string? JsonField(JsonElement element, string name)
    {
        if (element.ValueKind != JsonValueKind.Object) return null;

        foreach (var property in element.EnumerateObject())
        {
            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                return property.Value.ValueKind switch
                {
                    JsonValueKind.String => property.Value.GetString(),
                    JsonValueKind.Null or JsonValueKind.Undefined => null,
                    _ => property.Value.GetRawText()
                };
            }
        }
        return null;
    }

    // ---------- Lecture CSV ----------
    private static List<RawRecord> ReadCsv(Stream stream)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8);   // gère aussi le BOM
        var text = reader.ReadToEnd();

        var rows = ParseCsv(text);
        var records = new List<RawRecord>();
        if (rows.Count == 0) return records;

        // En-tête : noms de colonnes en minuscules, la position dans la liste = l'index du champ
        var header = rows[0].Fields.Select(h => h.Trim().ToLowerInvariant()).ToList();
        if (!header.Contains("timestamp") || !header.Contains("eventtype"))
        {
            throw new InvalidDataException("En-tête CSV invalide : les colonnes 'timestamp' et 'eventType' sont obligatoires.");
        }

        string? Get(CsvRow row, string name)
        {
            var index = header.IndexOf(name);
            return index >= 0 && index < row.Fields.Count ? row.Fields[index] : null;
        }

        foreach (var row in rows.Skip(1))
        {
            records.Add(new RawRecord
            {
                Position = $"ligne {row.Line}",
                RawData = row.Raw,
                Timestamp = Get(row, "timestamp"),
                EventType = Get(row, "eventtype"),
                SourceIp = Get(row, "sourceip"),
                UserName = Get(row, "username"),
                Message = Get(row, "message")
            });
        }
        return records;
    }

    // Découpe un texte CSV en lignes et en champs.
    // Gère : les champs entre guillemets, les virgules dans un champ entre guillemets,
    // les guillemets doublés ("") et les retours à la ligne dans un champ entre guillemets.
    private static List<CsvRow> ParseCsv(string text)
    {
        var rows = new List<CsvRow>();
        var fields = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;
        var line = 1;          // numéro de la ligne courante dans le fichier
        var rowStartLine = 1;  // ligne où commence l'enregistrement en cours
        var rowStart = 0;      // position du premier caractère de l'enregistrement en cours

        void EndRow(int rowEnd)
        {
            fields.Add(field.ToString());
            field.Clear();

            // Une ligne vide (un seul champ vide) est ignorée
            var isBlank = fields.Count == 1 && string.IsNullOrWhiteSpace(fields[0]);
            if (!isBlank)
            {
                rows.Add(new CsvRow
                {
                    Line = rowStartLine,
                    Raw = text.Substring(rowStart, rowEnd - rowStart),
                    Fields = fields
                });
            }
            fields = new List<string>();
        }

        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];

            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        field.Append('"');   // deux guillemets de suite = un guillemet
                        i++;
                    }
                    else
                    {
                        inQuotes = false;    // guillemet fermant
                    }
                }
                else
                {
                    if (c == '\n') line++;
                    field.Append(c);
                }
            }
            else if (c == '"' && field.Length == 0)
            {
                inQuotes = true;             // guillemet ouvrant, au début d'un champ
            }
            else if (c == ',')
            {
                fields.Add(field.ToString());
                field.Clear();
            }
            else if (c == '\r' || c == '\n')
            {
                var rowEnd = i;
                if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n') i++;   // fin de ligne Windows
                EndRow(rowEnd);
                line++;
                rowStart = i + 1;
                rowStartLine = line;
            }
            else
            {
                field.Append(c);
            }
        }

        if (inQuotes)
        {
            throw new InvalidDataException($"Guillemet non fermé à partir de la ligne {rowStartLine}.");
        }

        if (rowStart < text.Length)
        {
            EndRow(text.Length);             // dernière ligne sans retour à la ligne final
        }

        return rows;
    }

    // ---------- Validation et normalisation ----------
    private static (SecurityEvent? Event, string? Error) Validate(RawRecord r, LogSource source)
    {
        // Date : obligatoire, convertie en UTC (sans fuseau indiqué, on suppose UTC)
        if (string.IsNullOrWhiteSpace(r.Timestamp))
            return (null, "date (timestamp) manquante");

        if (!DateTimeOffset.TryParse(r.Timestamp.Trim(), CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal, out var timestamp))
            return (null, $"date illisible : '{Cut(r.Timestamp, 40)}'");

        // Type d'événement : obligatoire, 100 caractères maximum
        var eventType = r.EventType?.Trim();
        if (string.IsNullOrEmpty(eventType))
            return (null, "type d'événement (eventType) manquant");
        if (eventType.Length > 100)
            return (null, "type d'événement trop long (100 caractères maximum)");

        // Adresse IP : facultative, mais valide si présente
        string? ip = null;
        var ipText = r.SourceIp?.Trim();
        if (!string.IsNullOrEmpty(ipText))
        {
            // IPAddress.TryParse accepte des formes ambiguës comme "1" : on exige un '.' (IPv4) ou ':' (IPv6)
            if ((!ipText.Contains('.') && !ipText.Contains(':')) || !IPAddress.TryParse(ipText, out var address))
                return (null, $"adresse IP invalide : '{Cut(ipText, 45)}'");
            ip = address.ToString();
        }

        // Utilisateur : facultatif, 100 caractères maximum
        var userName = r.UserName?.Trim();
        if (string.IsNullOrEmpty(userName)) userName = null;
        if (userName is { Length: > 100 })
            return (null, "nom d'utilisateur trop long (100 caractères maximum)");

        // Message : coupé à 1000 caractères (le contenu complet reste dans RawData)
        var message = Cut((r.Message ?? string.Empty).Trim(), 1000);

        var securityEvent = new SecurityEvent
        {
            Timestamp = timestamp.UtcDateTime,
            EventType = eventType,
            SourceIp = ip,
            UserName = userName,
            Message = message,
            RawData = r.RawData,
            LogSource = source
        };
        return (securityEvent, null);
    }

    private static string Cut(string text, int max)
        => text.Length <= max ? text : text[..max];
}