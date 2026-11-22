namespace DanskeVerber.Data;

public sealed record VerbSummary(string Infinitive, bool HasConjugation, bool? IsIrregular);

public sealed record FormHit(string Infinitive, string TenseName, int Person);

/// <summary>One stored form. Danish verbs don't agree with the subject, so there is one form per tense.</summary>
public sealed record VerbForm(int TenseId, string Value, string? Note, bool? Irregular);

public sealed class VerbDetail
{
    public int Id { get; init; }
    public string Infinitive { get; init; } = "";
    /// <summary>KaikkiVerbs' class, read from the past tense: ede (elskede), te (spiste), strong (gik), irregular (lagde, kunne).</summary>
    public string? ConjugationClass { get; init; }
    /// <summary>have, være or have|være.</summary>
    public string? Auxiliary { get; init; }
    /// <summary>Deponent verbs (mødes, synes) have only the s-forms.</summary>
    public bool Deponent { get; init; }
    public bool HasConjugation { get; init; }
    public bool? IsIrregular { get; init; }
    public int? IrregularForms { get; init; }
    public string? LemmaInfinitive { get; init; }
    public string? Etymology { get; init; }
    public string? Url { get; init; }
    public List<string> Definitions { get; } = [];
    public List<string> Pronunciations { get; } = [];
    public List<VerbForm> Forms { get; } = [];

    /// <summary>A class 1 or 2 verb where almost nothing matches its pattern: the Wiktionary table is most likely broken.</summary>
    public bool LooksUnreliable => IrregularForms >= 5 && ConjugationClass is "ede" or "te";
}

/// <summary>Tense ids, as KaikkiVerbs stores them for Danish.</summary>
public static class TenseId
{
    public const int Infinitive = 1, PassiveInfinitive = 2, PresentParticiple = 3, PastParticiple = 4, VerbalNoun = 6,
        Present = 10, Past = 11, PresentPassive = 15, PastPassive = 16, Imperative = 40;

    public static readonly IReadOnlyDictionary<int, string> Names = new Dictionary<int, string>
    {
        [Infinitive] = "navnemåde", [PassiveInfinitive] = "navnemåde passiv", [PresentParticiple] = "nutids tillægsform",
        [PastParticiple] = "datids tillægsform", [VerbalNoun] = "verbalsubstantiv", [Present] = "nutid", [Past] = "datid",
        [PresentPassive] = "nutid passiv", [PastPassive] = "datid passiv", [Imperative] = "bydemåde",
    };
}
