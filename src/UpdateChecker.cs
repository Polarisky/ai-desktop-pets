using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Threading;
using System.Windows;

namespace AiDesktopPets
{
    public class UpdateCheckResult
    {
        public bool Success { get; set; }
        public bool HasUpdate { get; set; }
        public string LatestVersion { get; set; }
        public string ReleaseUrl { get; set; }
        public string ErrorMessage { get; set; }
    }

    /// <summary>
    /// Strictly manual GitHub Release checker.
    /// NEVER runs automatically at startup or in background timers — preserving our 100% offline-by-default privacy guarantee.
    /// </summary>
    public static class UpdateChecker
    {
        public static void CheckAsync(Action<UpdateCheckResult> onCompleted)
        {
            var t = new Thread(() =>
            {
                UpdateCheckResult res = FetchLatest();
                try
                {
                    if (Application.Current != null && Application.Current.Dispatcher != null)
                    {
                        Application.Current.Dispatcher.BeginInvoke(new Action(() =>
                        {
                            if (onCompleted != null) onCompleted(res);
                        }));
                    }
                    else if (onCompleted != null)
                    {
                        onCompleted(res);
                    }
                }
                catch { }
            })
            {
                IsBackground = true,
                Name = "ManualUpdateCheck"
            };
            t.Start();
        }

        public static void ShowInteractiveResult(UpdateCheckResult res)
        {
            if (res == null || !res.Success)
            {
                string err = (res != null && !string.IsNullOrEmpty(res.ErrorMessage)) ? res.ErrorMessage : L10n.T("无法连接 GitHub API", "Could not reach GitHub API");
                MessageBox.Show(
                    L10n.T(
                        "检查更新失败：" + err + "\n\n你也可以手动打开 GitHub Releases 查看：\n" + AppMeta.ReleasesUrl,
                        "Update check failed: " + err + "\n\nYou can also check GitHub Releases manually:\n" + AppMeta.ReleasesUrl),
                    L10n.T("AI 桌宠 · 检查更新", "AI Desktop Pets - Check for Updates"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            if (res.HasUpdate)
            {
                var choice = MessageBox.Show(
                    L10n.T(
                        string.Format("发现新版本 v{0}！（当前版本 v{1}）\n\n是否立即在浏览器中打开发布页面下载最新便携包？", res.LatestVersion, AppMeta.Version),
                        string.Format("New version v{0} is available! (Current: v{1})\n\nOpen the GitHub release page in your browser?", res.LatestVersion, AppMeta.Version)),
                    L10n.T("AI 桌宠 · 发现新版本", "AI Desktop Pets - Update Available"),
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Information);
                if (choice == MessageBoxResult.Yes)
                {
                    try
                    {
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = string.IsNullOrEmpty(res.ReleaseUrl) ? AppMeta.ReleasesUrl : res.ReleaseUrl,
                            UseShellExecute = true
                        });
                    }
                    catch { }
                }
            }
            else
            {
                MessageBox.Show(
                    L10n.T(
                        string.Format("当前已是最新版本 v{0} 啦！✨", AppMeta.Version),
                        string.Format("You are already on the latest version v{0}! ✨", AppMeta.Version)),
                    L10n.T("AI 桌宠 · 检查更新", "AI Desktop Pets - Up to Date"),
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
        }

        private static UpdateCheckResult FetchLatest()
        {
            try
            {
                // .NET Framework 4.x requires explicit TLS 1.2 (3072) for api.github.com
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;

                string apiUrl = "https://api.github.com/repos/" + AppMeta.RepoSlug + "/releases/latest";
                var req = (HttpWebRequest)WebRequest.Create(apiUrl);
                req.Method = "GET";
                req.UserAgent = "AiDesktopPets/" + AppMeta.Version;
                req.Accept = "application/vnd.github+json";
                req.Timeout = 6000;
                req.ReadWriteTimeout = 6000;

                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var sr = new StreamReader(resp.GetResponseStream()))
                {
                    string json = sr.ReadToEnd();
                    string tag = ExtractJsonStr(json, "tag_name").Trim().TrimStart('v', 'V');
                    string htmlUrl = ExtractJsonStr(json, "html_url");
                    if (string.IsNullOrEmpty(tag))
                    {
                        return new UpdateCheckResult { Success = false, ErrorMessage = "Empty release tag" };
                    }

                    bool newer = IsNewerVersion(tag, AppMeta.Version);
                    return new UpdateCheckResult
                    {
                        Success = true,
                        HasUpdate = newer,
                        LatestVersion = tag,
                        ReleaseUrl = string.IsNullOrEmpty(htmlUrl) ? AppMeta.ReleasesUrl : htmlUrl
                    };
                }
            }
            catch (Exception ex)
            {
                return new UpdateCheckResult
                {
                    Success = false,
                    ErrorMessage = ex.Message
                };
            }
        }

        private static bool IsNewerVersion(string latest, string current)
        {
            try
            {
                Version vLatest = new Version(NormalizeThreePart(latest));
                Version vCur = new Version(NormalizeThreePart(current));
                return vLatest > vCur;
            }
            catch
            {
                return !string.Equals(latest, current, StringComparison.OrdinalIgnoreCase);
            }
        }

        private static string NormalizeThreePart(string v)
        {
            int dash = v.IndexOf('-');
            if (dash > 0) v = v.Substring(0, dash);
            string[] parts = v.Split('.');
            if (parts.Length == 1) return parts[0] + ".0.0";
            if (parts.Length == 2) return parts[0] + "." + parts[1] + ".0";
            return parts[0] + "." + parts[1] + "." + parts[2];
        }

        private static string ExtractJsonStr(string json, string key)
        {
            if (string.IsNullOrEmpty(json)) return "";
            string needle = "\"" + key + "\"";
            int idx = json.IndexOf(needle, StringComparison.Ordinal);
            if (idx < 0) return "";
            int colon = json.IndexOf(':', idx + needle.Length);
            if (colon < 0) return "";
            int i = colon + 1;
            while (i < json.Length && (json[i] == ' ' || json[i] == '\t')) i++;
            if (i >= json.Length || json[i] != '"') return "";
            i++;
            int start = i;
            while (i < json.Length && json[i] != '"')
            {
                if (json[i] == '\\') i++;
                i++;
            }
            return json.Substring(start, Math.Max(0, Math.Min(i, json.Length) - start));
        }
    }
}
