namespace DanskeVerber.Data;

/// <summary>One displayed piece of text; irregular pieces are highlighted.</summary>
public sealed record Piece(string Text, bool Irregular);

/// <summary>One tense: its Danish name, the English one, and the form.</summary>
public sealed class Row
{
    /// <summary>The anchor in the tense guide: "foernutid".</summary>
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string English { get; init; } = "";
    public bool Compound { get; init; }
    public List<Piece> Primary { get; } = [];
    public List<VerbForm> Variants { get; } = [];
}

/// <summary>A group of tenses shown as one table: Aktiv, Passiv, Bydemåde, the infinite forms.</summary>
public sealed class Section
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string English { get; init; } = "";
    public List<Row> Rows { get; } = [];
    public string? Footnote { get; set; }
}

public sealed class ConjugationView
{
    public List<Section> Sections { get; } = [];
    public string? AuxiliaryNote { get; set; }
}

/// <summary>
/// Arranges the stored simple tenses and builds the compound ones (not in the source data): førnutid
/// and førdatid from have/være + the past participle, the future with vil, the conditional with
/// ville, and the passive with blive. Danish verbs have one form for every person
/// (jeg/du/han/vi/I/de spiser), so each tense is one row.
/// </summary>
public static class ConjugationBuilder
{
    public static ConjugationView Build(VerbDetail verb, IReadOnlyDictionary<(string Aux, int Tense), string> auxForms)
    {
        var view = new ConjugationView();
        var cells = verb.Forms.GroupBy(f => f.TenseId).ToDictionary(g => g.Key, g => g.ToList());
        List<VerbForm> Cell(int tense) => cells.GetValueOrDefault(tense) ?? [];
        string Aux(string verbName, int tense) => auxForms.GetValueOrDefault((verbName, tense)) ?? verbName;

        // have or være. Verbs that take both (gå: har/er gået) show both.
        var both = verb.Auxiliary == "have|være";
        var aux = verb.Auxiliary == "være" ? "være" : "have";
        view.AuxiliaryNote = both
            ? "Wiktionary gives both have and være for this verb. Være stresses the result or the new state (han er gået hjem, brevet er glemt), have the action itself (han har gået en tur, jeg har glemt brevet)."
            : verb.Auxiliary is null ? "The source gives no auxiliary; compound tenses are shown with have." : null;
        string Perfect(int tense) => both ? $"{Aux("have", tense)}/{Aux("være", tense)}" : Aux(aux, tense);
        var auxInfinitive = both ? "have/være" : aux;

        var participleForm = Cell(TenseId.PastParticiple).FirstOrDefault();
        var participle = participleForm is null ? null : new Piece(participleForm.Value, participleForm.Irregular == true);
        var infinitive = new Piece(verb.Infinitive, false);

        Row Simple(string id, string name, string english, int tense, string prefix = "")
        {
            var forms = Cell(tense);
            var row = new Row { Id = id, Name = name, English = english };
            if (forms.Count > 0)
            {
                if (prefix.Length > 0) row.Primary.Add(new(prefix, false));
                row.Primary.Add(new(forms[0].Value, forms[0].Irregular == true));
                row.Variants.AddRange(forms.Skip(1));
            }
            return row;
        }

        Row Compound(string id, string name, string english, params Piece?[] pieces)
        {
            var row = new Row { Id = id, Name = name, English = english, Compound = true };
            if (pieces.All(p => p is not null))
                for (var i = 0; i < pieces.Length; i++)
                    row.Primary.Add(i < pieces.Length - 1 ? pieces[i]! with { Text = pieces[i]!.Text + " " } : pieces[i]!);
            return row;
        }

        Piece Word(string text) => new(text, false);

        // Infinite forms.
        var infinite = new Section { Id = "infinitte-former", Name = "Infinitte former", English = "infinitive and participles" };
        infinite.Rows.Add(Simple("navnemaade", "navnemåde", "infinitive", TenseId.Infinitive, "at "));
        infinite.Rows.Add(Compound("navnemaade", "førnutids navnemåde", "perfect infinitive", Word("at"), Word(auxInfinitive), participle));
        infinite.Rows.Add(Simple("nutids-tillaegsform", "nutids tillægsform", "present participle", TenseId.PresentParticiple));
        infinite.Rows.Add(Simple("datids-tillaegsform", "datids tillægsform", "past participle", TenseId.PastParticiple));
        infinite.Rows.Add(Simple("verbalsubstantiv", "verbalsubstantiv", "verbal noun", TenseId.VerbalNoun));

        // Active.
        var active = new Section { Id = "aktiv", Name = "Aktiv", English = "active" };
        active.Rows.Add(Simple("nutid", "nutid", "present", TenseId.Present));
        active.Rows.Add(Simple("datid", "datid", "past", TenseId.Past));
        active.Rows.Add(Compound("foernutid", "førnutid", "present perfect", Word(Perfect(TenseId.Present)), participle));
        active.Rows.Add(Compound("foerdatid", "førdatid", "past perfect", Word(Perfect(TenseId.Past)), participle));
        active.Rows.Add(Compound("fremtid", "fremtid", "future", Word(Aux("ville", TenseId.Present)), infinitive));
        active.Rows.Add(Compound("foerfremtid", "førfremtid", "future perfect", Word(Aux("ville", TenseId.Present)), Word(auxInfinitive), participle));
        active.Rows.Add(Compound("betinget", "betinget", "conditional", Word(Aux("ville", TenseId.Past)), infinitive));
        active.Rows.Add(Compound("betinget-foernutid", "betinget førnutid", "conditional perfect", Word(Aux("ville", TenseId.Past)), Word(auxInfinitive), participle));
        if (verb.Deponent)
            active.Footnote = "A deponent verb: it has only the s-forms, but they are active in meaning (vi mødes = we meet).";

        // Passive: the s-passive from the source, the blive-passive built from the participle.
        var passive = new Section { Id = "passiv", Name = "Passiv", English = "passive" };
        if (!verb.Deponent)
        {
            passive.Rows.Add(Simple("s-passiv", "navnemåde (s-passiv)", "infinitive", TenseId.PassiveInfinitive, "at "));
            passive.Rows.Add(Simple("s-passiv", "nutid (s-passiv)", "present", TenseId.PresentPassive));
            passive.Rows.Add(Simple("s-passiv", "datid (s-passiv)", "past", TenseId.PastPassive));
            // The blive passive needs a transitive verb. Wiktionary lists s-forms for some intransitive verbs too
            // (der gås), so only verbs with a past s-passive and not taking være alone get one (not gå, være, kunne).
            if (Cell(TenseId.PastPassive).Count > 0 && verb.Auxiliary != "være")
            {
                passive.Rows.Add(Compound("blive-passiv", "nutid (blive-passiv)", "present", Word(Aux("blive", TenseId.Present)), participle));
                passive.Rows.Add(Compound("blive-passiv", "datid (blive-passiv)", "past", Word(Aux("blive", TenseId.Past)), participle));
                passive.Rows.Add(Compound("blive-passiv", "førnutid", "present perfect", Word(Aux("være", TenseId.Present)), Word(Aux("blive", TenseId.PastParticiple)), participle));
                passive.Rows.Add(Compound("blive-passiv", "førdatid", "past perfect", Word(Aux("være", TenseId.Past)), Word(Aux("blive", TenseId.PastParticiple)), participle));
                passive.Rows.Add(Compound("blive-passiv", "fremtid", "future", Word(Aux("ville", TenseId.Present)), Word("blive"), participle));
            }
        }

        var imperative = new Section { Id = "bydemaade", Name = "Bydemåde", English = "imperative" };
        imperative.Rows.Add(Simple("bydemaade", "bydemåde", "imperative", TenseId.Imperative));

        view.Sections.AddRange([active, passive, imperative, infinite]);
        foreach (var section in view.Sections) section.Rows.RemoveAll(r => r.Primary.Count == 0);
        view.Sections.RemoveAll(s => s.Rows.Count == 0);
        return view;
    }
}
