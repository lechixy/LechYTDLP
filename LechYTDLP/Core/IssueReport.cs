using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace LechYTDLP.Core
{
    /// <summary>Prepares a bug report for GitHub from the app's logs.</summary>
    public static class IssueReport
    {
        // GitHub refuses longer addresses. Encoding makes some characters up to nine times longer.
        private const int MaxUrlLength = 7500;

        // Values that follow these options are private.
        private static readonly Regex Secret = new(
            @"(?<=(?:^|\s)(?:-u|-p|--(?:username|password|twofactor|video-password|ap-username|ap-password|client-certificate-password|proxy|add-headers?|netrc-cmd|cookies-from-browser|extractor-args))[= ]+)(?:""[^""]*""|\S+)");

        // "[youtube] dQw4w9WgXcQ: Downloading webpage" names the video.
        private static readonly Regex VideoId = new(@"(?<=\[[\w:+-]+\] )(?!Destination:)\S+(?=: )");
        private static readonly Regex PlaylistName = new(@"(?<=playlist:? ).+", RegexOptions.IgnoreCase);

        public static string ScrubLog(string line, string? userName)
        {
            line = Secret.Replace(line, "<hidden>");
            line = VideoId.Replace(line, "<id>");
            if (line.StartsWith('[')) line = PlaylistName.Replace(line, "<name>");
            return ReportScrubber.Scrub(line, userName);
        }

        public static string BuildBody(IEnumerable<(string Name, string Value)> environment, IEnumerable<string> logs) =>
            "## What happened?\n\n\n\n## Steps to reproduce\n\n1. \n\n## Environment\n\n" +
            string.Join("\n", environment.Select(item => $"- {item.Name}: {item.Value}")) +
            "\n\n## Logs\n\n```\n" + string.Join("\n", logs).Replace("```", "'''") + "\n```\n";

        /// <summary>Builds the report with as many of the newest log lines as fit in a link.</summary>
        public static string FitBody(string repository, IReadOnlyList<(string Name, string Value)> environment, IReadOnlyList<string> logs)
        {
            var first = logs.Count;
            var body = BuildBody(environment, []);
            while (first > 0)
            {
                var longer = BuildBody(environment, logs.Skip(first - 1));
                if (BuildUrl(repository, longer).Length > MaxUrlLength) break;
                body = longer;
                first--;
            }
            return body;
        }

        public static string BuildUrl(string repository, string body) =>
            $"{repository}/issues/new?labels=bug&body={Uri.EscapeDataString(body)}";
    }
}
