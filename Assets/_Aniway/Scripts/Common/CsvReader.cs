using System.Collections.Generic;
using System.Text;

namespace AniWay
{
    /// <summary>쉼표로 칸을 나눈 표(CSV)를 읽는다. 엑셀·구글 시트·Numbers가 저장하는 모양 그대로다.
    /// 큰따옴표로 묶은 칸에는 쉼표와 줄 바꿈이 들어갈 수 있고, 그 안의 큰따옴표는 두 번("") 적혀 있다.</summary>
    internal static class CsvReader
    {
        private const char ByteOrderMark = '\uFEFF';   // 엑셀이 한글을 알아보도록 파일 맨 앞에 붙는 보이지 않는 글자

        /// <summary>표 전체를 줄 단위로. 빈 줄은 건너뛴다.</summary>
        internal static List<List<string>> Read(string text)
        {
            var rows = new List<List<string>>();
            var row = new List<string>();
            var cell = new StringBuilder();
            bool quoted = false;
            for (int i = text.Length > 0 && text[0] == ByteOrderMark ? 1 : 0; i < text.Length; i++)
            {
                char letter = text[i];
                if (quoted)
                {
                    if (letter != '"') cell.Append(letter);
                    else if (i + 1 < text.Length && text[i + 1] == '"') cell.Append(text[++i]);
                    else quoted = false;
                }
                else if (letter == '"') quoted = true;
                else if (letter == ',') EndCell(row, cell);
                else if (letter == '\n' || letter == '\r') EndRow(rows, ref row, cell);
                else cell.Append(letter);
            }
            EndRow(rows, ref row, cell);
            return rows;
        }

        private static void EndCell(List<string> row, StringBuilder cell)
        {
            row.Add(cell.ToString());
            cell.Clear();
        }

        private static void EndRow(List<List<string>> rows, ref List<string> row, StringBuilder cell)
        {
            if (row.Count == 0 && cell.Length == 0) return;
            EndCell(row, cell);
            rows.Add(row);
            row = new List<string>();
        }
    }
}
