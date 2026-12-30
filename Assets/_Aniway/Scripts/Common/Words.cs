using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace AniWay
{
    /// <summary>화면에 나오는 글을 지금 언어로 바꾼다. 한국어 글 자체가 찾는 말이라서, 코드·프리팹·데이터에는 한국어만 적는다.
    /// 번역은 표 하나(UI/Resources/Words.csv)에 모여 있고, 표에 없는 글은 한국어 그대로 나온다.
    /// 값이 들어가는 글은 Words.Of("웨이브 {0}/{1}", 지금, 전체)처럼 자리를 비워 적는다 → 언어마다 말의 순서가 달라도 된다.
    /// 같은 한국어가 자리에 따라 다른 말이 되면 뒤에 '|자리'를 붙여 나눈다("정화|수"). 한국어 화면에는 '|' 앞만 나온다.
    /// 언어는 ScreenWords.Use로 바꾼다. 그래야 이미 떠 있는 글도 함께 바뀐다.</summary>
    public static class Words
    {
        private const string TableName = "Words";
        private const char PlaceMark = '|';
        private static readonly object[] Samples = { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 };

        private static readonly Dictionary<string, string> Table = new Dictionary<string, string>();
        private static readonly HashSet<string> Reported = new HashSet<string>();   // 번역이 없다고 이미 알린 글

        /// <summary>지금 화면에 쓰는 언어.</summary>
        public static GameLanguage Language { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Use(GameLanguage.Korean);

        /// <summary>처음 켰을 때의 언어: 컴퓨터가 한국어면 한국어, 아니면 영어. Unity 에디터에서는 늘 한국어로 시작한다.</summary>
        public static GameLanguage Preferred => Application.isEditor || Application.systemLanguage == SystemLanguage.Korean
            ? GameLanguage.Korean
            : GameLanguage.English;

        /// <summary>언어를 고르는 칸에 보이는 이름. 어느 화면에서나 그 언어로 적는다. 번역표의 칸 제목도 이 이름이다.</summary>
        public static string NameOf(GameLanguage language) => language switch
        {
            GameLanguage.English => "English",
            _ => "한국어"
        };

        /// <summary>글을 지금 언어로.</summary>
        public static string Of(string korean)
        {
            if (string.IsNullOrEmpty(korean)) return korean;
            if (TryTranslate(korean, out string translated)) return translated;
            WarnMissing(korean);
            int mark = korean.IndexOf(PlaceMark);
            return mark >= 0 && mark + 1 < korean.Length && IsHangul(korean[mark + 1]) ? korean.Substring(0, mark) : korean;
        }

        /// <summary>표에 있으면 지금 언어로 바꾼다. 씬과 프리팹에는 실행하면 바뀌는 견본 글도 섞여 있어서, 없어도 알리지 않는다.</summary>
        internal static bool TryTranslate(string korean, out string translated) => Table.TryGetValue(korean, out translated);

        // 번역을 빠뜨린 글을 Console에 한 번씩 알린다. 에디터와 개발 빌드에서만 확인한다
        [System.Diagnostics.Conditional("UNITY_EDITOR"), System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
        private static void WarnMissing(string korean)
        {
            if (Table.Count == 0 || !Array.Exists(korean.ToCharArray(), IsHangul) || !Reported.Add(korean)) return;
            Debug.LogWarning($"[언어] 번역표에 없어 한국어로 보이는 글: {korean}");
        }

        // '|'라는 키 이름이 들어간 글을 자르지 않게, 바로 뒤가 한글일 때만 자리로 본다
        private static bool IsHangul(char letter) => letter >= '가' && letter <= '힣';

        /// <summary>자리({0}, {1}…)가 있는 글을 지금 언어로 바꾸고 값을 넣는다.</summary>
        public static string Of(string korean, params object[] values) => string.Format(Of(korean), values);

        /// <summary>언어를 바꾸고 그 언어의 글을 표에서 읽는다. 한국어는 표를 읽지 않는다. 떠 있는 화면은 바꾸지 않으므로 ScreenWords만 부른다.</summary>
        internal static void Use(GameLanguage language)
        {
            if (language == Language && (language == GameLanguage.Korean || Table.Count > 0)) return;
            Language = language;
            Table.Clear();
            Reported.Clear();
            if (language == GameLanguage.Korean) return;

            var file = Resources.Load<TextAsset>(TableName);
            if (file == null) Debug.LogError($"[언어] 번역표 {TableName}.csv를 찾지 못해 한국어로 보입니다.");
            else Fill(CsvReader.Read(file.text), NameOf(language));
        }

        private static void Fill(List<List<string>> rows, string languageName)
        {
            int column = rows.Count > 0 ? rows[0].IndexOf(languageName) : -1;
            if (column < 0)
            {
                Debug.LogError($"[언어] 번역표에 '{languageName}' 칸이 없어 한국어로 보입니다.");
                return;
            }
            for (int i = 1; i < rows.Count; i++)
            {
                List<string> row = rows[i];
                if (column >= row.Count || row[column].Length == 0) continue;   // 아직 번역하지 않은 글은 한국어로 보인다
                string korean = Unescape(row[0]), translated = Unescape(row[column]);
                if (HasSamePlaces(korean, translated)) Table[korean] = translated;
                else Debug.LogWarning($"[언어] 번역표의 '{row[0]}'은 자리({{0}} 등)가 한국어와 달라 한국어로 보입니다.");
            }
        }

        // 표에서는 줄 바꿈을 \n 두 글자로 적는다(한 칸이 한 줄로 보이게)
        private static string Unescape(string cell) => cell.Replace("\\n", "\n");

        // 값이 들어갈 자리가 한국어와 같은지. 다르면 값이 빠지거나 string.Format이 멈춘다
        private static bool HasSamePlaces(string korean, string translated)
        {
            try
            {
                string.Format(translated, Samples);
            }
            catch (FormatException)
            {
                return false;
            }
            return Places(korean).SetEquals(Places(translated));
        }

        private static HashSet<string> Places(string text)
        {
            var places = new HashSet<string>();
            foreach (Match match in Regex.Matches(text, @"\{(\d+)")) places.Add(match.Groups[1].Value);
            return places;
        }
    }
}
