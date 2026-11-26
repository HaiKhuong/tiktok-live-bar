using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace TikTokLiveGame
{
    public static class DragonNameFilter
    {
        private static readonly HashSet<string> BannedTokens = new()
        {
            "lồn", "lìn", "cặc", "buồi", "đéo", "địt", "đụ", "đĩ", "cứt",
            "đm", "đmm", "đcm", "đkm", "dm", "dmm", "dcm", "dkm",
            "vcl", "vkl", "vcc", "clgt", "loz", "dit", "ditme", "dume", "cmm",
            "fuck", "fck", "fuk", "shit", "bitch", "dick", "pussy",
            "sex", "sexy", "porn", "nude", "xxx", "cave",
            "giết", "chém", "casino", "scam"
        };

        private static readonly string[] BannedPhrases =
        {
            "địt mẹ", "đụ má", "đù má", "đéo mẹ", "con đĩ", "dit me", "du ma",
            "ma túy", "ma tuý", "thuốc lắc", "cần sa", "cá độ", "lô đề", "cờ bạc", "chuyển khoản", "lừa đảo"
        };

        private static readonly Dictionary<char, string> Digits = new()
        {
            ['0'] = "không", ['1'] = "một", ['2'] = "hai", ['3'] = "ba", ['4'] = "bốn",
            ['5'] = "năm", ['6'] = "sáu", ['7'] = "bảy", ['8'] = "tám", ['9'] = "chín"
        };

        private static readonly string[] NameStarts =
        {
            "hoang", "tuyet", "thanh", "trung", "quang", "minh", "ngoc", "phuc", "xuan", "quoc",
            "viet", "tien", "tuan", "hong", "duy", "van", "kim", "hai", "nam"
        };

        public static bool ContainsBanned(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return false;
            string norm = Regex.Replace(text.Normalize(NormalizationForm.FormC).ToLowerInvariant(), @"\s+", " ");
            MatchCollection matches = Regex.Matches(norm, @"[\p{L}\p{M}\p{N}]+");
            List<string> tokens = new(matches.Count);
            foreach (Match m in matches)
            {
                string t = m.Value;
                if (BannedTokens.Contains(t)) return true;
                tokens.Add(t);
            }
            string joined = $" {string.Join(" ", tokens)} ";
            foreach (string p in BannedPhrases)
            {
                if (joined.Contains($" {p} ")) return true;
            }
            return false;
        }

        public static string MaskBanned(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return text ?? string.Empty;
            if (!ContainsBanned(text)) return text;

            string masked = Regex.Replace(text, @"[\p{L}\p{M}\p{N}]+", m =>
                BannedTokens.Contains(m.Value.Normalize(NormalizationForm.FormC).ToLowerInvariant()) ? "***" : m.Value);

            foreach (string p in BannedPhrases)
            {
                string pattern = Regex.Escape(p).Replace(@"\ ", @"\s+");
                masked = Regex.Replace(masked, pattern, "***", RegexOptions.IgnoreCase);
            }
            return masked;
        }

        public static string SpeakableName(string nickname)
        {
            if (string.IsNullOrWhiteSpace(nickname)) return "bạn";

            string clean = nickname.Normalize(NormalizationForm.FormKC);
            clean = Regex.Replace(clean, @"[^\p{L}\p{M}\p{N}\s._-]", " ");
            clean = clean.Normalize(NormalizationForm.FormC);
            clean = Regex.Replace(clean, @"\s+", " ").Trim();

            if (string.IsNullOrEmpty(clean) || ContainsBanned(clean)) return "bạn";
            if (Regex.IsMatch(clean, @"^user\d{4,}$", RegexOptions.IgnoreCase)) return "bạn";

            clean = Regex.Replace(clean, @"(\p{Ll})(\p{Lu})", "$1 $2");
            clean = Regex.Replace(clean, @"(\p{L})(\d)", "$1 $2");
            clean = Regex.Replace(clean, @"(\d)(\p{L})", "$1 $2");
            clean = Regex.Replace(clean, @"[._-]+", " ");

            List<string> parts = new();
            foreach (string w in Regex.Split(clean.Trim(), @"\s+"))
            {
                if (string.IsNullOrEmpty(w)) continue;
                if (Regex.IsMatch(w, @"^\d+$"))
                {
                    if (w.Length <= 4)
                    {
                        List<string> ds = new(w.Length);
                        foreach (char c in w)
                            if (Digits.TryGetValue(c, out string word)) ds.Add(word);
                        if (ds.Count > 0) parts.Add(string.Join(" ", ds));
                    }
                    continue;
                }

                string splitWord = null;
                if (Regex.IsMatch(w, @"^[a-z]+$"))
                {
                    foreach (string p in NameStarts)
                    {
                        if (w.StartsWith(p) && w.Length - p.Length >= 2)
                        {
                            splitWord = $"{p} {w.Substring(p.Length)}";
                            break;
                        }
                    }
                }
                parts.Add(splitWord ?? w);
                if (parts.Count >= 5) break;
            }

            string spoken = string.Join(" ", parts).Trim();
            return string.IsNullOrEmpty(spoken) ? "bạn" : spoken;
        }
    }
}

