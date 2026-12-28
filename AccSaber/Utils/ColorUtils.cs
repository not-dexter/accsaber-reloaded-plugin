using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace AccSaber.Utils
{
    public static class ColorUtils
    {
        private static readonly Dictionary<string, Color> ColorCache = [];

        public const string GLOBAL = "#89D0F5";

        public const string COUNTRY = "#FFA893";

        public const string GLOBAL_DIM = "#347BA0"; // dim by 5
        public const string COUNTRY_DIM = "#AA533E"; // dim by 5

        public const string RANK = "#FA0";
        public const string AP = "#A763C4";
        public const string ACC = "#22C55E";

        public const string TECH = "#E65454";
        public const string STANDARD = "#53B6FF";
        public const string TRUE = "#39DD85";
        public const string OVERALL = "#A855F7";

        public const string TECH_DIM = "#600000"; // dim by 8
        public const string STANDARD_DIM = "#003077"; // dim by 8
        public const string TRUE_DIM = "#015500"; // dim by 8
        public const string OVERALL_DIM = "#775004"; // dim by 8

        public const string HIGHLIGHT = "#5643A499";

        public const string LEVEL = "#0F0";
        public const string LEVEL_DIM = "#070"; // dim by 8

        public const string GREY = "#AAA";
        public const string GREY_DIM = "#666";
        public const string GREYED_OUT = "#9999";
        public const string DARK_BLUE = "#012";

        public const string DIMMER = "#0009";

        public const string STEAM = "#008ABB";
        public const string RELOADED = "#86633F";
        public const string TARGETED = "#941010";
        public const string BLOCKED = "#333";

        public const string RELATIONS_STEAM = STEAM + "4F";
        public const string RELATIONS_ACC = "#674F354F";
        public const string RELATIONS_TARGETED = TARGETED + "4F";

        public const string DEFAULT_COLOR = "#000f";

        public static string GetTitleColor(string title) => title switch
        {
            "Newcomer" => "#6b7280",
            "Apprentice" => "#3b82f6",
            "Adept" => "#10b981",
            "Skilled" => "#cd7f32",
            "Expert" => "#c0c0d0",
            "Master" => "#fbbf24",
            "Grandmaster" => "#8b5cf6",
            "Legend" => "#f97316",
            "Transcendent" => "#22d3ee",
            "Mythic" => "#ef4444",
            "Ascendant" => "#f472b6",
            _ => DEFAULT_COLOR,
        };

        public static string GetMilestoneRankColor(string rank) => rank switch
        {
            "bronze" => "#cd7f32",
            "silver" => "#c0c0c0",
            "gold" => "#ffd700",
            "platinum" => "#36cfb0",
            "diamond" => "#b9f2ff",
            "apex" => "#a855f7",
            _ => "#FFF",
        };

        public static string ToColor(this APCategory? category) => category switch
        {
            APCategory.True => TRUE,
            APCategory.Standard => STANDARD,
            APCategory.Tech => TECH,
            _ => OVERALL
        };

        public static Color Color(this string hex)
        {
            if (hex.Length != 9)
            {
                hex = hex.ToProperColor();
            }

            if (ColorCache.TryGetValue(hex, out Color color))
            {
                return color;
            }

            if (ColorUtility.TryParseHtmlString(hex, out color))
            {
                ColorCache.Add(hex, color);
                return color;
            }

            Plugin.Log.Warn($"The color \"{hex}\" could not be parsed!");
            return default;
        }

        public static Color Color(this string hex, int red = -255, int green = -255, int blue = -255, int alpha = -255) =>
            Color(hex, red / 255f, green / 255f, blue / 255f, alpha / 255f);

        public static Color Color(this string hex, float red = -1f, float green = -1f, float blue = -1f, float alpha = -1f)
        {
            Color c = hex.Color();

            return new(
                red >= 0f ? red : c.r,
                green >= 0f ? green : c.g,
                blue >= 0f ? blue : c.b,
                alpha >= 0f ? alpha : c.a);
        }

        public static string Color(this Color color) => Color((Color32)color);

        public static string Color(this Color32 color) => $"#{color.r:X2}{color.g:X2}{color.b:X2}{color.a:X2}";

        public static string ToProperColor(this string hex)
        {
            if (string.IsNullOrEmpty(hex) || hex.Length == 9)
            {
                return hex.ToUpper();
            }

            if (hex[0] == '#')
            {
                hex = hex[1..];
            }

            if (hex.Length == 6)
            {
                return $"#{hex.ToUpper()}FF";
            }

            string outp = "#";
            foreach (char c in hex)
            {
                outp += new string(char.ToUpper(c), 2);
            }

            if (outp.Length != 9)
            {
                outp += "FF";
            }

            return outp;
        }

        public static string DimColor(this string hex, int dimAmount, bool dimAlpha = false)
        {
            static int ConvertCharFromHex(char c) => c > '9' ? char.ToUpper(c) - 'A' + 10 : c - '0';

            if (Math.Abs(dimAmount) > 15)
            {
                throw new ArgumentException("Given dimAmount must be between [-15, 15], was given " + dimAmount + ".");
            }

            if (dimAmount < 0)
            {
                return BrightenColor(hex, -dimAmount, dimAlpha);
            }

            hex = hex.ToProperColor();

            bool hasHashtag = hex[0] == '#';
            if (hasHashtag)
            {
                hex = hex[1..];
            }

            int leadingZeros = 0;
            while (hex[leadingZeros] == '0')
            {
                leadingZeros++;
            }

            int dimNum = 0;
            for (int i = 0, len = dimAlpha ? hex.Length : Math.Min(6, hex.Length); i < len; i++)
            {
                dimNum <<= 4;

                int val = ConvertCharFromHex(hex[i]);

                dimNum += Math.Min(val, dimAmount);
            }

            if (!dimAlpha && hex.Length > 6)
            {
                dimNum <<= 4 * (hex.Length - 6);
            }

            int givenNum = int.Parse(hex, System.Globalization.NumberStyles.HexNumber);
            string outp = new string('0', leadingZeros) + (givenNum - dimNum).ToString("X");

            if (outp.Length < hex.Length)
            {
                outp = new string('0', hex.Length - outp.Length) + outp;
            }

            return (hasHashtag ? "#" : string.Empty) + outp;
        }

        public static string BrightenColor(this string hex, int brightenAmount, bool brightenAlpha = false)
        {
            static int ConvertCharFromHex(char c) => c > '9' ? char.ToUpper(c) - 'A' + 10 : c - '0';

            if (Math.Abs(brightenAmount) > 15)
            {
                throw new ArgumentException("Given brightenAmount must be between [-15, 15], was given " + brightenAmount + ".");
            }

            if (brightenAmount < 0)
            {
                return DimColor(hex, -brightenAmount, brightenAlpha);
            }

            hex = hex.ToProperColor();

            bool hasHashtag = hex[0] == '#';
            if (hasHashtag)
            {
                hex = hex[1..];
            }

            int trueBrightenAmount = 15 - brightenAmount;

            int brightenNum = 0;
            for (int i = 0, len = brightenAlpha ? hex.Length : Math.Min(6, hex.Length); i < len; i++)
            {
                brightenNum <<= 4;

                int val = ConvertCharFromHex(hex[i]);

                brightenNum += 15 - Math.Max(val, trueBrightenAmount);
            }

            if (!brightenAlpha && hex.Length > 6)
            {
                brightenNum <<= 4 * (hex.Length - 6);
            }

            int givenNum = int.Parse(hex, System.Globalization.NumberStyles.HexNumber);
            string outp = (givenNum + brightenNum).ToString("X");

            if (outp.Length < hex.Length)
            {
                outp = new string('0', hex.Length - outp.Length) + outp;
            }

            return (hasHashtag ? "#" : string.Empty) + outp;
        }

        public static VertexGradient ColorToGradient(this string hex, int dimBase = 4)
        {
            Color c1 = hex.Color(), c2 = DimColor(hex, dimBase).Color(), c3 = DimColor(hex, dimBase * 2).Color();
            return new(c1, c2, c2, c3);
        }

        public static string GetColor(APCategory? category) => category switch
        {
            APCategory.True => TRUE,
            APCategory.Standard => STANDARD,
            APCategory.Tech => TECH,
            APCategory.Overall or null => OVERALL,
            _ => "#FFF",
        };

        public static string GetColorDim(APCategory? category) => category switch
        {
            APCategory.True => TRUE_DIM,
            APCategory.Standard => STANDARD_DIM,
            APCategory.Tech => TECH_DIM,
            APCategory.Overall or null => OVERALL_DIM,
            _ => "#FFF7",
        };
    }
}
