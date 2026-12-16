using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace MindArena.Core.Update
{
    [Serializable]
    public sealed class ReleaseInfo
    {
        public string TagName;
        public string ReleaseName;
        public string ReleaseNotes;
        public string HtmlUrl;
        public string ApkFileName;
        public string ApkDownloadUrl;
        public long ApkSizeBytes;

        public bool HasApk => !string.IsNullOrEmpty(ApkDownloadUrl);
        public string ApkSizeMbText => ApkSizeBytes > 0
            ? (ApkSizeBytes / (1024.0 * 1024.0)).ToString("F2", CultureInfo.InvariantCulture) + " MB"
            : "크기 확인 중";
    }

    public sealed class UpdateCheckResult
    {
        public bool Success;
        public bool UpdateAvailable;
        public string CurrentVersion;
        public ReleaseInfo LatestRelease;
        public string ErrorMessage;
    }

    /// <summary>
    /// Pure-C# GitHub Releases API parser & Semantic Version comparator.
    /// Zero external JSON dependencies; 100% unit-tested in .NET 6.
    /// </summary>
    public static class UpdateCheckerCore
    {
        public const string DefaultOwner = "tradergod";
        public const string DefaultRepo = "DevilsPlan";

        public static string GetLatestReleaseApiUrl(string owner = DefaultOwner, string repo = DefaultRepo) =>
            $"https://api.github.com/repos/{owner}/{repo}/releases/latest";

        public static string GetReleasesPageUrl(string owner = DefaultOwner, string repo = DefaultRepo) =>
            $"https://github.com/{owner}/{repo}/releases";

        public static (int Major, int Minor, int Patch) ParseSemVer(string version)
        {
            if (string.IsNullOrWhiteSpace(version)) return (0, 0, 0);
            string cleaned = version.Trim();
            if (cleaned.StartsWith("v", StringComparison.OrdinalIgnoreCase))
                cleaned = cleaned.Substring(1);
            int dash = cleaned.IndexOf('-');
            if (dash >= 0) cleaned = cleaned.Substring(0, dash);
            int plus = cleaned.IndexOf('+');
            if (plus >= 0) cleaned = cleaned.Substring(0, plus);

            string[] parts = cleaned.Split('.');
            int maj = parts.Length > 0 && int.TryParse(parts[0], out int a) ? a : 0;
            int min = parts.Length > 1 && int.TryParse(parts[1], out int b) ? b : 0;
            int pat = parts.Length > 2 && int.TryParse(parts[2], out int c) ? c : 0;
            return (maj, min, pat);
        }

        /// <summary>
        /// Returns < 0 if a < b, 0 if equal, > 0 if a > b.
        /// </summary>
        public static int CompareSemVer(string a, string b)
        {
            var va = ParseSemVer(a);
            var vb = ParseSemVer(b);
            if (va.Major != vb.Major) return va.Major.CompareTo(vb.Major);
            if (va.Minor != vb.Minor) return va.Minor.CompareTo(vb.Minor);
            return va.Patch.CompareTo(vb.Patch);
        }

        public static bool IsNewerVersion(string currentVersion, string latestTag) =>
            CompareSemVer(currentVersion, latestTag) < 0;

        public static int ComputeAndroidVersionCode(string version)
        {
            var (maj, min, pat) = ParseSemVer(version);
            int code = maj * 10000 + min * 100 + pat;
            return code > 0 ? code : 1;
        }

        public static UpdateCheckResult EvaluateGitHubReleaseJson(string currentVersion, string json)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return new UpdateCheckResult
                {
                    Success = false,
                    CurrentVersion = currentVersion,
                    ErrorMessage = "GitHub 릴리즈 응답이 비어 있습니다."
                };
            }

            string tag = ExtractJsonString(json, "tag_name");
            if (string.IsNullOrEmpty(tag))
            {
                string apiMsg = ExtractJsonString(json, "message");
                return new UpdateCheckResult
                {
                    Success = false,
                    CurrentVersion = currentVersion,
                    ErrorMessage = string.IsNullOrEmpty(apiMsg) ? "릴리즈 태그 정보를 찾을 수 없습니다." : $"GitHub API: {apiMsg}"
                };
            }

            string relName = ExtractJsonString(json, "name");
            string htmlUrl = ExtractJsonString(json, "html_url");
            string body = UnescapeJsonString(ExtractJsonString(json, "body"));

            // Find the first .apk asset inside the "assets" array
            string apkName = "";
            string apkUrl = "";
            long apkSize = 0;

            int assetsIdx = json.IndexOf("\"assets\"", StringComparison.Ordinal);
            if (assetsIdx >= 0)
            {
                string assetsChunk = json.Substring(assetsIdx);
                var apkUrlMatch = Regex.Match(assetsChunk, "\"browser_download_url\"\\s*:\\s*\"([^\"]+\\.apk)\"", RegexOptions.IgnoreCase);
                if (apkUrlMatch.Success)
                {
                    apkUrl = apkUrlMatch.Groups[1].Value;
                    // Look backward slightly from the matched download URL for its asset object's "name" and "size"
                    int windowStart = Math.Max(0, apkUrlMatch.Index - 1200);
                    string window = assetsChunk.Substring(windowStart, apkUrlMatch.Index - windowStart);

                    var nameMatches = Regex.Matches(window, "\"name\"\\s*:\\s*\"([^\"]+\\.apk)\"", RegexOptions.IgnoreCase);
                    if (nameMatches.Count > 0)
                        apkName = nameMatches[nameMatches.Count - 1].Groups[1].Value;

                    var sizeMatches = Regex.Matches(window, "\"size\"\\s*:\\s*(\\d+)");
                    if (sizeMatches.Count > 0 && long.TryParse(sizeMatches[sizeMatches.Count - 1].Groups[1].Value, out long sz))
                        apkSize = sz;
                }
            }

            if (string.IsNullOrEmpty(apkName) && !string.IsNullOrEmpty(apkUrl))
            {
                int slash = apkUrl.LastIndexOf('/');
                apkName = slash >= 0 ? apkUrl.Substring(slash + 1) : $"MindArena-{tag}.apk";
            }

            var info = new ReleaseInfo
            {
                TagName = tag,
                ReleaseName = string.IsNullOrEmpty(relName) ? tag : relName,
                ReleaseNotes = TrimNotes(body, 420),
                HtmlUrl = string.IsNullOrEmpty(htmlUrl) ? GetReleasesPageUrl() : htmlUrl,
                ApkFileName = apkName,
                ApkDownloadUrl = apkUrl,
                ApkSizeBytes = apkSize
            };

            return new UpdateCheckResult
            {
                Success = true,
                CurrentVersion = currentVersion,
                LatestRelease = info,
                UpdateAvailable = IsNewerVersion(currentVersion, tag) && info.HasApk
            };
        }

        private static string ExtractJsonString(string json, string key)
        {
            var m = Regex.Match(json, $"\"{Regex.Escape(key)}\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
            return m.Success ? m.Groups[1].Value : "";
        }

        private static string UnescapeJsonString(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            return raw
                .Replace("\\r\\n", "\n")
                .Replace("\\n", "\n")
                .Replace("\\t", "  ")
                .Replace("\\\"", "\"")
                .Replace("\\\\", "\\");
        }

        private static string TrimNotes(string notes, int maxLen)
        {
            if (string.IsNullOrWhiteSpace(notes)) return "최신 버전 업데이트가 출시되었습니다.";
            string s = notes.Trim();
            return s.Length <= maxLen ? s : s.Substring(0, maxLen) + "...";
        }
    }
}
