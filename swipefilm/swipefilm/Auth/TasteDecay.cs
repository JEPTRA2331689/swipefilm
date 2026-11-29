namespace swipefilm.Auth
{
    /// <summary>
    /// Évolution des goûts dans le temps : un profil long terme dont chaque dimension
    /// s'efface à son rythme, et un profil court terme (~45 jours) mélangés au scoring.
    /// </summary>
    public static class TasteDecay
    {
        // Demi-vies du profil long terme, en jours : les goûts de fond bougent lentement,
        // les envies thématiques vite.
        public const float GenreHalfLife = 540f;
        public const float LanguageHalfLife = 540f;
        public const float PeopleHalfLife = 270f;   // acteurs, réalisateurs, créateurs
        public const float KeywordHalfLife = 120f;

        public const float ShortHalfLife = 21f;
        public const float ShortWindowDays = 45f;

        // Un dislike s'efface 3x plus vite qu'un like : « pas ce soir » ≠ « jamais ».
        private const float NegativeHalfLifeFactor = 0.33f;

        public const string Genre = "genre", People = "people", Actor = "actor",
            Keyword = "keyword", Language = "language";

        /// <summary>
        /// Poids d'un signal long terme selon son âge. Plus un titre a été revu, plus il
        /// s'efface lentement : un revisionnage marque un goût durable.
        /// </summary>
        public static float LongTerm(double ageDays, float halfLife, int viewCount = 1, bool negative = false)
        {
            var hl = halfLife * (1f + MathF.Log(Math.Max(viewCount, 1)));
            if (negative) hl *= NegativeHalfLifeFactor;

            var factor = MathF.Pow(0.5f, (float)Math.Max(ageDays, 0) / hl);
            var floor = negative ? 0f : viewCount >= 3 ? 0.35f : 0.1f;
            return Math.Max(factor, floor);
        }

        /// <summary>Poids d'un signal dans le profil court terme ; 0 hors de la fenêtre.</summary>
        public static float ShortTerm(double ageDays, bool negative = false)
        {
            if (ageDays > ShortWindowDays) return 0f;
            var hl = negative ? ShortHalfLife * NegativeHalfLifeFactor : ShortHalfLife;
            return MathF.Pow(0.5f, (float)Math.Max(ageDays, 0) / hl);
        }

        /// <summary>
        /// Part du long terme : élevée si les deux profils concordent ou si le court terme
        /// manque de données, plus basse quand l'utilisateur change de goûts (dérive).
        /// </summary>
        public static float Alpha(int shortSignals, float similarity)
        {
            if (shortSignals < 5) return 0.9f;
            var drift = 1f - Math.Clamp(similarity, 0f, 1f);
            return Math.Clamp(0.85f - 0.6f * drift, 0.4f, 0.85f);
        }

        /// <summary>Mélange long/court terme d'un vecteur de poids.</summary>
        public static Dictionary<string, float> Blend(
            Dictionary<string, float> longTerm, Dictionary<string, float>? shortTerm, float alpha)
        {
            if (shortTerm is null || shortTerm.Count == 0) return longTerm;

            var blended = new Dictionary<string, float>(longTerm.Count + shortTerm.Count);
            foreach (var key in longTerm.Keys.Union(shortTerm.Keys))
                blended[key] = alpha * longTerm.GetValueOrDefault(key, 0f)
                             + (1f - alpha) * shortTerm.GetValueOrDefault(key, 0f);
            return blended;
        }

        /// <summary>Accumule les signaux de la fenêtre courte, dimension par dimension.</summary>
        public sealed class ShortTermBuilder
        {
            private readonly Dictionary<string, (Dictionary<string, float> W, Dictionary<string, int> N)> _dims = [];
            public int Signals { get; private set; }

            public void Add(string dimension, string[] items, float signal, bool additive,
                Action<string[], float, Dictionary<string, float>, Dictionary<string, int>> ema,
                Action<string[], float, Dictionary<string, float>, Dictionary<string, int>> add)
            {
                if (!_dims.TryGetValue(dimension, out var d))
                    _dims[dimension] = d = (new Dictionary<string, float>(), new Dictionary<string, int>());
                (additive ? add : ema)(items, signal, d.W, d.N);
            }

            public void CountSignal() => Signals++;

            public Dictionary<string, Dictionary<string, float>> Build(
                Func<Dictionary<string, float>, Dictionary<string, int>, Dictionary<string, float>> normalize) =>
                _dims.ToDictionary(kv => kv.Key, kv => normalize(kv.Value.W, kv.Value.N));
        }

        /// <summary>Similarité long/court terme sur genres + mots-clés, base du calcul d'alpha.</summary>
        public static float ProfileSimilarity(
            Dictionary<string, float> longGenres, Dictionary<string, float> longKeywords,
            Dictionary<string, Dictionary<string, float>> shortTerm)
        {
            static Dictionary<string, float> Merge(Dictionary<string, float> g, Dictionary<string, float> k) =>
                g.Select(kv => ($"g:{kv.Key}", kv.Value))
                 .Concat(k.Select(kv => ($"k:{kv.Key}", kv.Value)))
                 .ToDictionary(x => x.Item1, x => x.Item2);

            return CosineSimilarity(
                Merge(longGenres, longKeywords),
                Merge(shortTerm.GetValueOrDefault(Genre, []), shortTerm.GetValueOrDefault(Keyword, [])));
        }

        public static float CosineSimilarity(Dictionary<string, float> a, Dictionary<string, float> b)
        {
            var dot = a.Keys.Intersect(b.Keys).Sum(k => a[k] * b[k]);
            var normA = MathF.Sqrt(a.Values.Sum(v => v * v));
            var normB = MathF.Sqrt(b.Values.Sum(v => v * v));
            return normA == 0 || normB == 0 ? 0f : dot / (normA * normB);
        }
    }
}
