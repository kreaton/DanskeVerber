namespace DanskeVerber.Data;

/// <summary>
/// The regular Danish paradigms. Class 1 adds -ede/-et in the past (elske → elskede, elsket), class 2
/// adds -te/-t (spise → spiste, spist); both are regular, so a verb is compared with the pattern of its
/// own class. Strong and irregular verbs are compared with class 1, which marks their past forms
/// (gik, gået, lagde) as irregular.
/// </summary>
/// <remarks>
/// Regular spelling rules: a double final consonant is single at the end of a word and before -te/-t
/// (glemme → glem!, glemte, glemt), and verbs that end in a stressed vowel add the endings to the whole
/// infinitive (bo → bor, boede, boet, boes; gå → går, gående; befri → befrier).
/// </remarks>
public static class RegularConjugator
{
    /// <summary>The accepted regular forms per tense, or null for verbs the model doesn't cover (deponents such as mødes).</summary>
    public static Dictionary<int, HashSet<string>>? Generate(string infinitive, string? conjugationClass)
    {
        if (infinitive.Length < 2 || infinitive.Contains(' ') || infinitive.EndsWith('s')) return null;

        // elske → elsk, glemme → glemm (glem), true → tru, bo → bo.
        var endsInE = infinitive.EndsWith('e') && infinitive.Length > 2;
        var stem = endsInE ? infinitive[..^1] : infinitive;
        var single = stem.Length > 2 && stem[^1] == stem[^2] && !IsVowel(stem[^1]) ? stem[..^1] : stem;

        var (past, participle) = conjugationClass == "te"
            ? (single + "te", single + "t")
            : (stem + "ede", stem + "et");

        return new Dictionary<int, HashSet<string>>
        {
            [TenseId.Infinitive] = [infinitive],
            [TenseId.PassiveInfinitive] = Passive(infinitive, endsInE),
            [TenseId.PresentParticiple] = [endsInE ? infinitive + "nde" : infinitive + "ende"],
            [TenseId.PastParticiple] = [participle],
            // bo → bor; fornye → fornyer, befri → befrier, du → duer
            [TenseId.Present] = endsInE ? [infinitive + "r"] : [infinitive + "r", infinitive + "er"],
            [TenseId.Past] = [past],
            [TenseId.PresentPassive] = Passive(infinitive, endsInE),
            [TenseId.PastPassive] = [past + "s"],
            [TenseId.Imperative] = [single],
        };
    }

    /// <summary>elskes; after a final stressed vowel -es or -s (boes, flås).</summary>
    private static HashSet<string> Passive(string infinitive, bool endsInE) =>
        endsInE ? [infinitive + "s"] : [infinitive + "s", infinitive + "es"];

    private static bool IsVowel(char c) => "aeiouyæøå".Contains(char.ToLowerInvariant(c));
}
