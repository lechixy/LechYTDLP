using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace LechYTDLP.Core
{
    public sealed record CommandLineLink(string Url, string? Preset);

    /// <summary>Links to add when the app is started from a terminal: lechytdlp --preset 720p link1 link2 --preset mp3 link3</summary>
    public sealed class CommandLineRequest
    {
        // Short names for the presets with long keywords.
        private static readonly Dictionary<string, string> Aliases = new(StringComparer.OrdinalIgnoreCase)
        {
            ["ask"] = "illchoose",
            ["best"] = "bestquality",
            ["video"] = "bestvideo",
            ["audio"] = "bestaudio",
            ["mp3"] = "extractaudiomp3",
            ["mp4"] = "compatible1080pmp4",
        };

        public List<CommandLineLink> Links { get; set; } = [];
        /// <summary>Arguments that could not be used.</summary>
        public List<string> Problems { get; set; } = [];

        public bool Help { get; set; }

        /// <summary>A preset applies to the links after it, until the next preset. Links before any preset use the one chosen in the app.</summary>
        public static CommandLineRequest Parse(IReadOnlyList<string> args, IReadOnlyCollection<string> presets, Func<string, string> readFile)
        {
            var request = new CommandLineRequest();
            string? preset = null;
            var presetIsWrong = false;

            void AddLinks(IEnumerable<string> links)
            {
                // Downloading with another preset than the one asked for would be worse than not downloading.
                if (!presetIsWrong) request.Links.AddRange(links.Select(link => new CommandLineLink(link, preset)));
            }

            for (var i = 0; i < args.Count; i++)
            {
                var (name, value) = SplitOption(args[i]);

                if (name is "--preset" or "-p" or "--file" or "-f")
                {
                    if (value == null && i + 1 < args.Count) value = args[++i];
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        request.Problems.Add(args[^1]);
                    }
                    else if (name is "--preset" or "-p")
                    {
                        var keyword = Aliases.GetValueOrDefault(value, value);
                        preset = presets.FirstOrDefault(known => known.Equals(keyword, StringComparison.OrdinalIgnoreCase));
                        presetIsWrong = preset == null;
                        if (presetIsWrong) request.Problems.Add($"{name} {value}");
                    }
                    else
                    {
                        try
                        {
                            AddLinks(LinkList.Parse(readFile(value)));
                        }
                        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
                        {
                            request.Problems.Add($"{name} {value}");
                        }
                    }
                }
                else if (name is "--help" or "-h" or "/?") request.Help = true;
                else if (LinkList.IsLink(args[i])) AddLinks([args[i]]);
                else request.Problems.Add(args[i]);
            }

            return request;
        }

        private static (string Name, string? Value) SplitOption(string arg)
        {
            var equals = arg.StartsWith("--", StringComparison.Ordinal) ? arg.IndexOf('=') : -1;
            return equals < 0 ? (arg, null) : (arg[..equals], arg[(equals + 1)..]);
        }
    }
}
