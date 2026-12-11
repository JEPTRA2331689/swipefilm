// swipefilm/Auth/AppPaths.cs
namespace swipefilm.Auth
{
    /// <summary>
    /// Emplacement des données de l'instance. En Docker, tout tient dans un seul
    /// volume (SWIPEFILM_CONFIG_DIR=/config, posé par le Dockerfile) : réglages,
    /// clés des cookies et logs. En développement : config/ et logs/ du projet.
    /// </summary>
    public sealed class AppPaths
    {
        public string Config { get; }
        public string Logs { get; }

        /// <summary>Clés qui chiffrent les cookies de session. Null hors Docker :
        /// ASP.NET les garde déjà dans le profil de l'utilisateur.</summary>
        public string? Keys { get; }

        public AppPaths(string contentRoot, string? configDir)
        {
            // L'image ne contient ni config/ ni logs/ : s'ils existent, ce sont les
            // volumes d'un ancien docker-compose (ou le développement). On continue
            // de les utiliser, sinon l'instance repartirait de zéro.
            var legacyConfig = Path.Combine(contentRoot, "config");
            var legacyLogs = Path.Combine(contentRoot, "logs");

            Config = configDir is null || Directory.Exists(legacyConfig) ? legacyConfig : configDir;
            Logs = configDir is null || Directory.Exists(legacyLogs) ? legacyLogs : Path.Combine(Config, "logs");
            Keys = configDir is null ? null : Path.Combine(Config, "keys");

            Directory.CreateDirectory(Config);
        }
    }
}
