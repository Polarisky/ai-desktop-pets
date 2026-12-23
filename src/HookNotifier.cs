using System;
using System.Net.Sockets;
using System.Text;

namespace AiDesktopPetsHook
{
    /// <summary>
    /// Zero-dependency, ultra-fast, fail-open hook notifier for Antigravity and Codex lifecycle hooks.
    /// Avoids loading System.Web.Extensions so cold startup stays minimal (~30-50ms).
    /// Usage: pet-hook.exe <antigravity|codex> <EventName>
    /// </summary>
    internal static class Program
    {
        private const int DefaultPort = 47831;

        private static int Main(string[] args)
        {
            string source = (args.Length >= 1) ? args[0].Trim().ToLowerInvariant() : "unknown";
            string eventName = (args.Length >= 2) ? args[1].Trim() : "Unknown";

            try
            {
                string stdinText = Console.IsInputRedirected ? Console.In.ReadToEnd() : "";

                string sessionId = ExtractFirst(stdinText, "conversationId", "session_id", "sessionId", "thread_id", "threadId");
                if (string.IsNullOrEmpty(sessionId)) sessionId = "default";

                string evFromJson = ExtractFirst(stdinText, "hookEventName", "hook_event_name");
                if (!string.IsNullOrEmpty(evFromJson)) eventName = evFromJson;

                string toolName = ExtractToolName(stdinText);
                string errStr = ExtractFirst(stdinText, "error", "errorMessage");
                string termReason = ExtractFirst(stdinText, "terminationReason", "termination_reason");
                bool hasError = !string.IsNullOrEmpty(errStr) ||
                                (!string.IsNullOrEmpty(termReason) && termReason.IndexOf("ERROR", StringComparison.OrdinalIgnoreCase) >= 0);

                int port = DefaultPort;
                string envPort = Environment.GetEnvironmentVariable("AI_PET_UDP_PORT");
                int parsedPort;
                if (!string.IsNullOrEmpty(envPort) && int.TryParse(envPort, out parsedPort) && parsedPort > 1024 && parsedPort <= 65535)
                {
                    port = parsedPort;
                }

                long ts = (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds;
                var sb = new StringBuilder(256);
                sb.Append("{\"source\":\""); AppendEscaped(sb, source);
                sb.Append("\",\"eventName\":\""); AppendEscaped(sb, eventName);
                sb.Append("\",\"sessionId\":\""); AppendEscaped(sb, sessionId);
                sb.Append("\",\"toolName\":\""); AppendEscaped(sb, toolName);
                sb.Append("\",\"detail\":\""); AppendEscaped(sb, termReason);
                sb.Append("\",\"hasError\":"); sb.Append(hasError ? "true" : "false");
                sb.Append(",\"timestampMs\":"); sb.Append(ts);
                sb.Append('}');

                byte[] bytes = Encoding.UTF8.GetBytes(sb.ToString());
                using (var udp = new UdpClient())
                {
                    udp.Send(bytes, bytes.Length, "127.0.0.1", port);
                }
            }
            catch
            {
                // Fail-open silently
            }

            if (source == "antigravity" &&
                (string.Equals(eventName, "PreToolUse", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(eventName, "Stop", StringComparison.OrdinalIgnoreCase)))
            {
                Console.Out.Write("{\"decision\":\"allow\"}");
            }
            else
            {
                Console.Out.Write("{}");
            }
            return 0;
        }

        private static string ExtractToolName(string json)
        {
            if (string.IsNullOrEmpty(json)) return "";
            int tcIdx = json.IndexOf("\"toolCall\"", StringComparison.Ordinal);
            if (tcIdx >= 0)
            {
                string sub = json.Substring(tcIdx, Math.Min(300, json.Length - tcIdx));
                string n = ExtractJsonString(sub, "name");
                if (!string.IsNullOrEmpty(n)) return n;
            }
            return ExtractFirst(json, "tool_name", "toolName");
        }

        private static string ExtractFirst(string json, params string[] keys)
        {
            if (string.IsNullOrEmpty(json)) return "";
            for (int i = 0; i < keys.Length; i++)
            {
                string v = ExtractJsonString(json, keys[i]);
                if (!string.IsNullOrEmpty(v)) return v;
            }
            return "";
        }

        private static string ExtractJsonString(string json, string key)
        {
            string needle = "\"" + key + "\"";
            int idx = json.IndexOf(needle, StringComparison.Ordinal);
            if (idx < 0) return "";
            int colon = json.IndexOf(':', idx + needle.Length);
            if (colon < 0) return "";
            int i = colon + 1;
            while (i < json.Length && (json[i] == ' ' || json[i] == '\t' || json[i] == '\r' || json[i] == '\n')) i++;
            if (i >= json.Length || json[i] != '"') return "";
            i++;
            var sb = new StringBuilder();
            while (i < json.Length)
            {
                char c = json[i++];
                if (c == '\\' && i < json.Length)
                {
                    sb.Append(json[i++]);
                }
                else if (c == '"')
                {
                    break;
                }
                else
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }

        private static void AppendEscaped(StringBuilder sb, string s)
        {
            if (string.IsNullOrEmpty(s)) return;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '"' || c == '\\') { sb.Append('\\'); sb.Append(c); }
                else if (c >= 32) { sb.Append(c); }
            }
        }
    }
}
