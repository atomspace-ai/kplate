using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace KPlate
{
    /// <summary>A parsed South Korean licence plate. <see cref="Text"/> is the canonical form (no spaces).</summary>
    public sealed class Plate
    {
        public string Text { get; }
        /// <summary>"standard" | "regional" | "diplomatic"</summary>
        public string Format { get; }
        public string? Region { get; }
        public string TypeCode { get; }
        public string UsageChar { get; }
        public string Serial { get; }
        /// <summary>"passenger" | "van" | "truck" | "special" | "emergency" | null (diplomatic)</summary>
        public string? VehicleClass { get; }
        /// <summary>"private" | "commercial" | "delivery" | "rental" | "diplomatic"</summary>
        public string Usage { get; }
        public IReadOnlyList<string> Warnings { get; }

        internal Plate(string text, string format, string? region, string typeCode, string usageChar,
                       string serial, string? vehicleClass, string usage, IReadOnlyList<string> warnings)
        {
            Text = text; Format = format; Region = region; TypeCode = typeCode; UsageChar = usageChar;
            Serial = serial; VehicleClass = vehicleClass; Usage = usage; Warnings = warnings;
        }

        public override string ToString() => Text;
    }

    public sealed class ValidationResult
    {
        public bool IsValid { get; }
        /// <summary>empty, not_a_plate, unknown_region, bad_type_code, unknown_usage_char, serial_must_be_4_digits, trailing_garbage</summary>
        public string? Reason { get; }
        public Plate? Plate { get; }

        internal ValidationResult(bool valid, string? reason, Plate? plate)
        {
            IsValid = valid; Reason = reason; Plate = plate;
        }
    }

    /// <summary>Parser / validator for South Korean vehicle registration plates.</summary>
    public static class KoreanPlate
    {
        public static readonly IReadOnlyList<string> Regions = new[]
        {
            "서울", "부산", "대구", "인천", "광주", "대전", "울산", "세종",
            "경기", "강원", "충북", "충남", "전북", "전남", "경북", "경남", "제주",
        };

        public const string PrivateChars = "가나다라마거너더러머버서어저고노도로모보소오조구누두루무부수우주";
        public const string CommercialChars = "바사아자";
        public const string DeliveryChars = "배";
        public const string RentalChars = "하허호";

        public static readonly IReadOnlyList<string> DiplomaticPrefixes = new[]
        {
            "외교", "영사", "준외", "준영", "국기", "협정", "대표",
        };

        private static readonly Regex Separators = new Regex(@"[\s\-_.·ㆍ]+", RegexOptions.Compiled);

        private static readonly Regex DiplomaticRe = new Regex(
            "^(?<kind>" + string.Join("|", DiplomaticPrefixes) + @")(?<a>[0-9]{3})(?<b>[0-9]{3})$",
            RegexOptions.Compiled);

        private static readonly Regex LooseRe = new Regex(
            @"^(?<prefix>[가-힣]*)(?<type>[0-9]*)(?<use>[가-힣]?)(?<serial>[0-9]*)(?<rest>.*)$",
            RegexOptions.Compiled | RegexOptions.Singleline);

        private static readonly Regex FindRe = new Regex(
            @"(?<![0-9가-힣])(?:(?<region>" + string.Join("|", Regions) + @")\s?)?" +
            @"(?<type>[0-9]{2,3})\s?(?<use>[" + PrivateChars + CommercialChars + DeliveryChars + RentalChars +
            @"])\s?(?<serial>[0-9]{4})(?![0-9])",
            RegexOptions.Compiled);

        private static readonly Dictionary<char, char> OcrDigitMap = new Dictionary<char, char>
        {
            ['O'] = '0', ['o'] = '0', ['D'] = '0', ['Q'] = '0',
            ['I'] = '1', ['l'] = '1', ['i'] = '1', ['|'] = '1', ['!'] = '1',
            ['Z'] = '2', ['z'] = '2',
            ['S'] = '5', ['s'] = '5',
            ['G'] = '6', ['b'] = '6',
            ['T'] = '7',
            ['B'] = '8',
            ['g'] = '9', ['q'] = '9',
        };

        /// <summary>NFKC-normalise (full-width digits, decomposed Hangul) and remove separators.</summary>
        public static string Normalize(string? text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            return Separators.Replace(text!.Normalize(NormalizationForm.FormKC), string.Empty);
        }

        /// <summary>Normalise and replace Latin look-alikes (O→0, I→1, S→5, B→8 …) with digits.</summary>
        public static string FixOcr(string? text)
        {
            var s = Normalize(text);
            var sb = new StringBuilder(s.Length);
            foreach (var ch in s) sb.Append(OcrDigitMap.TryGetValue(ch, out var d) ? d : ch);
            return sb.ToString();
        }

        public static ValidationResult Validate(string? text, bool ocr = false)
        {
            var s = ocr ? FixOcr(text) : Normalize(text);
            if (s.Length == 0) return new ValidationResult(false, "empty", null);

            var dm = DiplomaticRe.Match(s);
            if (dm.Success)
            {
                string kind = dm.Groups["kind"].Value, a = dm.Groups["a"].Value, b = dm.Groups["b"].Value;
                return new ValidationResult(true, null, new Plate(
                    kind + a + "-" + b, "diplomatic", null, a, kind, b, null, "diplomatic", Array.Empty<string>()));
            }

            var m = LooseRe.Match(s);
            string prefix = m.Groups["prefix"].Value, typeCode = m.Groups["type"].Value,
                   use = m.Groups["use"].Value, serial = m.Groups["serial"].Value, rest = m.Groups["rest"].Value;

            if (prefix.Length > 0 && !Regions.Contains(prefix))
                return new ValidationResult(false, prefix.Length == 2 ? "unknown_region" : "not_a_plate", null);
            if (typeCode.Length == 0 || use.Length == 0)
                return new ValidationResult(false, "not_a_plate", null);
            if (rest.Length > 0)
                return new ValidationResult(false, "trailing_garbage", null);
            if ((typeCode.Length != 2 && typeCode.Length != 3)
                || (typeCode.Length == 2 && typeCode == "00")
                || (typeCode.Length == 3 && typeCode[0] == '0'))
                return new ValidationResult(false, "bad_type_code", null);

            var usage = UsageOf(use[0]);
            if (usage == null) return new ValidationResult(false, "unknown_usage_char", null);
            if (serial.Length != 4) return new ValidationResult(false, "serial_must_be_4_digits", null);

            string? region = prefix.Length > 0 ? prefix : null;
            var warnings = new List<string>();
            if (region != null && usage == "private") warnings.Add("legacy_regional_private");
            if (region != null && typeCode.Length == 3) warnings.Add("regional_with_3digit_type");
            if (region == null && (usage == "commercial" || usage == "delivery")) warnings.Add("missing_region");

            return new ValidationResult(true, null, new Plate(
                (region ?? "") + typeCode + use + serial,
                region != null ? "regional" : "standard",
                region, typeCode, use, serial, VehicleClassOf(typeCode), usage, warnings));
        }

        public static Plate? Parse(string? text, bool ocr = false) => Validate(text, ocr).Plate;

        public static bool IsValid(string? text, bool ocr = false) => Validate(text, ocr).IsValid;

        public static bool TryParse(string? text, out Plate? plate, bool ocr = false)
        {
            plate = Parse(text, ocr);
            return plate != null;
        }

        /// <summary>Find every valid plate inside free text such as logs or OCR dumps.</summary>
        public static IReadOnlyList<Plate> FindAll(string? text)
        {
            var result = new List<Plate>();
            if (string.IsNullOrEmpty(text)) return result;
            foreach (Match m in FindRe.Matches(text!.Normalize(NormalizationForm.FormKC)))
            {
                var p = Parse(m.Value);
                if (p != null) result.Add(p);
            }
            return result;
        }

        private static string? UsageOf(char c)
        {
            if (PrivateChars.IndexOf(c) >= 0) return "private";
            if (CommercialChars.IndexOf(c) >= 0) return "commercial";
            if (DeliveryChars.IndexOf(c) >= 0) return "delivery";
            if (RentalChars.IndexOf(c) >= 0) return "rental";
            return null;
        }

        private static string VehicleClassOf(string typeCode)
        {
            int n = int.Parse(typeCode);
            if (typeCode.Length == 2)
            {
                if (n <= 69) return "passenger";
                if (n <= 79) return "van";
                if (n <= 97) return "truck";
                return "special";
            }
            if (n <= 699) return "passenger";
            if (n <= 799) return "van";
            if (n <= 979) return "truck";
            if (n <= 997) return "special";
            return "emergency";
        }
    }
}
