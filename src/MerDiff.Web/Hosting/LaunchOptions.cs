namespace MerDiff.Web.Hosting;

/// <summary>
/// The <c>merdiff</c> command line: <c>merdiff [path] [--port N] [--no-browser]</c>, plus
/// <c>--help</c> and <c>--version</c>. Anything else starting with <c>--</c> (such as
/// <c>--urls</c> or <c>--environment</c>) is passed through to ASP.NET Core.
/// </summary>
/// <param name="RepositoryPath">A folder to open in Local Repo mode, as a full path, or null.</param>
/// <param name="Port">The port to listen on; 0 picks a free one.</param>
/// <param name="PortSpecified">True when <c>--port</c> was given.</param>
/// <param name="OpenBrowser">Whether to open the browser once the app is running.</param>
/// <param name="ShowHelp">True for <c>--help</c>.</param>
/// <param name="ShowVersion">True for <c>--version</c>.</param>
/// <param name="HostArgs">Arguments passed through to ASP.NET Core.</param>
/// <param name="Error">Why the command line is invalid, or null.</param>
public sealed record LaunchOptions(
    string? RepositoryPath,
    int Port,
    bool PortSpecified,
    bool OpenBrowser,
    bool ShowHelp,
    bool ShowVersion,
    IReadOnlyList<string> HostArgs,
    string? Error)
{
    /// <summary>The text printed for <c>merdiff --help</c>.</summary>
    public const string HelpText = """
        MerDiff: a visual diff for Mermaid diagrams.

        Usage:
          merdiff [path] [options]

        Arguments:
          path            A folder in a Git repository to open in Repository mode.
                          Leave it out to start on the Files page.

        Options:
          --port <n>      Listen on this port. By default a free port is chosen.
          --no-browser    Don't open the browser; just print the link.
          --version       Print the version and exit.
          -h, --help      Print this help and exit.

        MerDiff listens on 127.0.0.1 only and prints a link with a one-time key.
        Only that link can use it. Press Ctrl+C to stop it.
        """;

    /// <summary>Parses command-line arguments.</summary>
    /// <param name="args">The arguments, without the program name.</param>
    /// <returns>The options; check <see cref="Error"/> first.</returns>
    public static LaunchOptions Parse(IReadOnlyList<string> args)
    {
        string? path = null;
        int port = 0;
        bool portSpecified = false, openBrowser = true, help = false, version = false;
        var hostArgs = new List<string>();

        LaunchOptions Fail(string error) => new(null, 0, false, false, false, false, [], error);

        for (var i = 0; i < args.Count; i++)
        {
            var arg = args[i];
            switch (arg)
            {
                case "-h" or "--help" or "-?":
                    help = true;
                    continue;
                case "--version":
                    version = true;
                    continue;
                case "--no-browser":
                    openBrowser = false;
                    continue;
            }

            if (arg == "--port" || arg.StartsWith("--port=", StringComparison.Ordinal))
            {
                var value = arg == "--port" ? (i + 1 < args.Count ? args[++i] : "") : arg["--port=".Length..];
                if (!int.TryParse(value, out port) || port is < 0 or > 65535)
                {
                    return Fail($"'{value}' isn't a valid port. Use a number from 0 to 65535.");
                }

                portSpecified = true;
                continue;
            }

            if (arg.StartsWith("--", StringComparison.Ordinal))
            {
                // Pass ASP.NET Core options through, with their value when it's a separate argument.
                hostArgs.Add(arg);
                if (!arg.Contains('=') && i + 1 < args.Count && !args[i + 1].StartsWith('-'))
                {
                    hostArgs.Add(args[++i]);
                }

                continue;
            }

            if (arg.StartsWith('-'))
            {
                return Fail($"Unknown option '{arg}'.");
            }

            if (path is not null)
            {
                return Fail($"Only one path can be given, but found '{path}' and '{arg}'.");
            }

            path = Path.GetFullPath(arg);
        }

        return new LaunchOptions(path, port, portSpecified, openBrowser, help, version, hostArgs, null);
    }
}
