using System.IO.Compression;
using Microsoft.Data.Sqlite;

namespace DanskeVerber.Data;

/// <summary>
/// Read-only access to verbs.sqlite, the Danish database built by KaikkiVerbs from Wiktionary
/// (kaikki.org). The gzipped file is downloaded once per page load, inflated into the in-memory
/// Emscripten file system and opened with Microsoft.Data.Sqlite. Blazor WebAssembly is
/// single-threaded, so one shared connection is enough.
/// </summary>
/// <remarks>
/// KaikkiVerbs stores what Wiktionary has, in a layout shared by all its languages. Danish has one form
/// per tense (person 0). The regular/irregular marking from <see cref="RegularConjugator"/> is worked
/// out here.
/// </remarks>
public sealed class VerbDatabase(HttpClient http)
{
    private const string DataUrl = "data/verbs.sqlite.gz";
    private const string LocalPath = "/verbs.sqlite";

    private Task? _loading;
    private SqliteConnection? _db;
    private Dictionary<(string Aux, int Tense), string>? _auxForms;
    private readonly Dictionary<int, Analysis> _analyses = [];

    public int VerbCount { get; private set; }

    public Task EnsureLoadedAsync() => _loading ??= LoadAsync();

    private async Task LoadAsync()
    {
        var bytes = await http.GetByteArrayAsync(DataUrl);

        // GitHub Pages serves the .gz as-is; a dev server may already have decoded it.
        var isGzip = bytes.Length > 2 && bytes[0] == 0x1f && bytes[1] == 0x8b;
        await using (var file = File.Create(LocalPath))
        {
            if (isGzip)
            {
                await using var gz = new GZipStream(new MemoryStream(bytes), CompressionMode.Decompress);
                await gz.CopyToAsync(file);
            }
            else
            {
                await file.WriteAsync(bytes);
            }
        }

        _db = new SqliteConnection($"Data Source={LocalPath};Mode=ReadOnly;Pooling=False");
        _db.Open();
        VerbCount = Scalar<long>("SELECT count(*) FROM verb WHERE has_conjugation = 1") is var n ? (int)n : 0;
    }

    private SqliteConnection Db => _db ?? throw new InvalidOperationException("Database not loaded; call EnsureLoadedAsync first.");

    public List<VerbSummary> SearchInfinitives(string prefix, int limit = 12)
    {
        using var cmd = Db.CreateCommand();
        cmd.CommandText = """
            SELECT id, infinitive, has_conjugation, conjugation_class FROM verb
            WHERE infinitive LIKE $p || '%' ESCAPE '\'
            ORDER BY infinitive = $exact DESC, has_conjugation DESC, length(infinitive), infinitive
            LIMIT $limit
            """;
        cmd.Parameters.AddWithValue("$p", EscapeLike(prefix));
        cmd.Parameters.AddWithValue("$exact", prefix);
        cmd.Parameters.AddWithValue("$limit", limit);
        var rows = new List<(int Id, string Infinitive, bool HasConjugation, string? Class)>();
        using (var r = cmd.ExecuteReader())
            while (r.Read()) rows.Add((r.GetInt32(0), r.GetString(1), r.GetBoolean(2), Str(r, 3)));
        return rows.Select(x => new VerbSummary(x.Infinitive, x.HasConjugation,
            x.HasConjugation ? Analyze(x.Id, x.Infinitive, x.Class).IsIrregular : null)).ToList();
    }

    /// <summary>Reverse lookup: which verbs have this exact form ("gik" → gå). A full scan.</summary>
    public List<FormHit> FindForm(string value, int limit = 8)
    {
        using var cmd = Db.CreateCommand();
        cmd.CommandText = """
            SELECT v.infinitive, f.tense_id
            FROM form f JOIN verb v ON v.id = f.verb_id
            WHERE f.value = $v AND f.tense_id <> 1 AND NOT (f.tense_id = 16 AND v.auxiliary = 'være')
            GROUP BY v.id, f.tense_id
            ORDER BY min(f.variant), length(v.infinitive), v.infinitive, f.tense_id
            LIMIT $limit
            """;
        cmd.Parameters.AddWithValue("$v", value);
        cmd.Parameters.AddWithValue("$limit", limit);
        using var r = cmd.ExecuteReader();
        var list = new List<FormHit>();
        while (r.Read())
            if (TenseId.Names.TryGetValue(r.GetInt32(1), out var name))
                list.Add(new(r.GetString(0), name, 0));
        return list;
    }

    public string? RandomInfinitive()
    {
        // Skip tables that are probably broken in the source.
        for (var attempt = 0; attempt < 20; attempt++)
        {
            int id;
            string infinitive;
            string? cls;
            using (var cmd = Db.CreateCommand())
            {
                cmd.CommandText = "SELECT id, infinitive, conjugation_class FROM verb WHERE has_conjugation = 1 ORDER BY random() LIMIT 1";
                using var r = cmd.ExecuteReader();
                if (!r.Read()) return null;
                (id, infinitive, cls) = (r.GetInt32(0), r.GetString(1), Str(r, 2));
            }
            if (cls is not ("ede" or "te") || (Analyze(id, infinitive, cls).IrregularForms ?? 0) < 5) return infinitive;
        }
        return null;
    }

    public VerbDetail? GetVerb(string infinitive)
    {
        int id;
        string? cls, auxiliary, etymology, url, lemma;
        bool hasConjugation;
        using (var cmd = Db.CreateCommand())
        {
            cmd.CommandText = """
                SELECT v.id, v.infinitive, v.conjugation_class, v.auxiliary, v.has_conjugation, l.infinitive, v.etymology, v.url
                FROM verb v LEFT JOIN verb l ON l.id = v.lemma_id
                WHERE v.infinitive = $inf
                """;
            cmd.Parameters.AddWithValue("$inf", infinitive);
            using var r = cmd.ExecuteReader();
            if (!r.Read()) return null;
            id = r.GetInt32(0);
            infinitive = r.GetString(1);
            cls = Str(r, 2);
            auxiliary = Str(r, 3);
            hasConjugation = r.GetBoolean(4);
            lemma = Str(r, 5);
            etymology = Str(r, 6);
            url = Str(r, 7);
        }

        var analysis = hasConjugation ? Analyze(id, infinitive, cls) : null;
        var verb = new VerbDetail
        {
            Id = id,
            Infinitive = infinitive,
            ConjugationClass = cls,
            Auxiliary = auxiliary,
            Deponent = infinitive.EndsWith('s'),
            HasConjugation = hasConjugation,
            IsIrregular = analysis?.IsIrregular,
            IrregularForms = analysis?.IrregularForms,
            LemmaInfinitive = lemma,
            Etymology = etymology,
            Url = url,
        };
        if (analysis is not null) verb.Forms.AddRange(analysis.Forms);

        ReadTexts("SELECT text FROM definition WHERE verb_id = $id ORDER BY seq", id, verb.Definitions);
        ReadTexts("SELECT ipa FROM pronunciation WHERE verb_id = $id ORDER BY seq", id, verb.Pronunciations);
        return verb;
    }

    /// <summary>Primary forms of have, være, blive, ville and skulle, used to build the compound tenses.</summary>
    public IReadOnlyDictionary<(string Aux, int Tense), string> AuxiliaryForms()
    {
        if (_auxForms is not null) return _auxForms;
        _auxForms = [];
        using var cmd = Db.CreateCommand();
        cmd.CommandText = """
            SELECT v.infinitive, f.tense_id, f.value FROM form f JOIN verb v ON v.id = f.verb_id
            WHERE v.infinitive IN ('have', 'være', 'blive', 'ville', 'skulle') AND f.variant = 0
            """;
        using var r = cmd.ExecuteReader();
        while (r.Read())
            _auxForms[(r.GetString(0), r.GetInt32(1))] = r.GetString(2);
        return _auxForms;
    }

    private sealed record Analysis(List<VerbForm> Forms, bool? IsIrregular, int? IrregularForms);

    /// <summary>A verb's forms, each compared with the regular pattern of its class (cached per verb).</summary>
    private Analysis Analyze(int id, string infinitive, string? cls)
    {
        if (_analyses.TryGetValue(id, out var cached)) return cached;

        var model = RegularConjugator.Generate(infinitive, cls);
        var forms = new List<VerbForm>();
        var irregularPrimary = 0;
        using (var cmd = Db.CreateCommand())
        {
            // Wiktionary's table template builds the past s-passive as past + s for every verb. For the verbs
            // that take only være (gå, visne, eksplodere: intransitive verbs of motion or change) that gives forms
            // nobody uses (gikkes, visnedes), so they are left out here and in FindForm. The present (der gås) stays.
            cmd.CommandText = """
                SELECT f.tense_id, f.variant, f.value, f.note FROM form f JOIN verb v ON v.id = f.verb_id
                WHERE f.verb_id = $id AND NOT (f.tense_id = 16 AND v.auxiliary = 'være')
                ORDER BY f.tense_id, f.variant
                """;
            cmd.Parameters.AddWithValue("$id", id);
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                var (tense, variant, value, note) = (r.GetInt32(0), r.GetInt32(1), r.GetString(2), Str(r, 3));
                bool? irregular = model is not null && model.TryGetValue(tense, out var expected) ? !expected.Contains(value) : null;
                if (variant == 0 && irregular == true && tense != TenseId.Infinitive) irregularPrimary++;
                forms.Add(new VerbForm(tense, value, note, irregular));
            }
        }
        return _analyses[id] = new Analysis(forms,
            model is null ? null : irregularPrimary > 0, model is null ? null : irregularPrimary);
    }

    private void ReadTexts(string sql, int verbId, List<string> target)
    {
        using var cmd = Db.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddWithValue("$id", verbId);
        using var r = cmd.ExecuteReader();
        while (r.Read()) target.Add(r.GetString(0));
    }

    private T? Scalar<T>(string sql)
    {
        using var cmd = Db.CreateCommand();
        cmd.CommandText = sql;
        return cmd.ExecuteScalar() is T t ? t : default;
    }

    private static string? Str(SqliteDataReader r, int i) => r.IsDBNull(i) ? null : r.GetString(i);

    private static string EscapeLike(string s) => s.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}
