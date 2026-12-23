using System;
using System.Globalization;

namespace AiDesktopPets
{
    public enum AppLanguage
    {
        Auto = 0,
        ZhCn = 1,
        EnUs = 2
    }

    /// <summary>
    /// Zero-overhead bilingual (Chinese / English) localization helper.
    /// Defaults to system UI culture when set to Auto; zero external satellite DLLs!
    /// </summary>
    public static class L10n
    {
        public static bool IsEnglish { get; private set; }

        static L10n()
        {
            Apply(AppLanguage.Auto);
        }

        public static void Apply(AppLanguage lang)
        {
            if (lang == AppLanguage.EnUs)
            {
                IsEnglish = true;
            }
            else if (lang == AppLanguage.ZhCn)
            {
                IsEnglish = false;
            }
            else
            {
                string ui = CultureInfo.CurrentUICulture != null ? CultureInfo.CurrentUICulture.Name : "zh-CN";
                IsEnglish = !ui.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
            }
        }

        public static string T(string zh, string en)
        {
            return IsEnglish ? en : zh;
        }

        public static string AgentFullName(AgentKind kind)
        {
            var d = AgentRegistry.Get(kind);
            return d.Brand + " " + (IsEnglish ? d.EnShort : d.ZhShort);
        }

        public static string AgentShortLabel(AgentKind kind)
        {
            var d = AgentRegistry.Get(kind);
            return IsEnglish ? d.EnShort : d.ZhShort;
        }

        public static string AgentBrand(AgentKind kind)
        {
            return AgentRegistry.Get(kind).Brand;
        }

        public static string AgentEmoji(AgentKind kind)
        {
            return AgentRegistry.Get(kind).Emoji;
        }

        public static string ShortState(PetActivity a)
        {
            switch (a)
            {
                case PetActivity.Offline:        return T("休眠", "Sleep");
                case PetActivity.Idle:           return T("待机", "Idle");
                case PetActivity.Thinking:       return T("思考", "Thinking");
                case PetActivity.Working:        return T("工作", "Working");
                case PetActivity.NeedsAttention: return T("待确认!", "Alert!");
                case PetActivity.Completed:      return T("完成", "Done");
                default:                         return T("待机", "Idle");
            }
        }

        public static string FormatDuration(double seconds)
        {
            int totalMin = (int)Math.Floor(seconds / 60.0);
            int sec = (int)Math.Floor(seconds % 60.0);
            if (totalMin >= 60)
            {
                return IsEnglish
                    ? ((totalMin / 60) + "h " + (totalMin % 60) + "m")
                    : ((totalMin / 60) + "小时 " + (totalMin % 60) + "分");
            }
            if (totalMin > 0)
            {
                return IsEnglish
                    ? (totalMin + "m " + sec + "s")
                    : (totalMin + "分 " + sec + "秒");
            }
            return IsEnglish ? (sec + "s") : (sec + "秒");
        }
    }
}
