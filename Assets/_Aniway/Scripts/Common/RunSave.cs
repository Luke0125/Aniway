using System;
using System.IO;
using UnityEngine;

namespace AniWay
{
    /// <summary>하던 판을 이 컴퓨터의 파일 하나에 적고 읽는다(타이틀의 '이어하기'). 판은 하나만 남는다: 새 판이 시작되면 그 판으로 바뀐다.
    /// 새 파일에 다 적은 뒤에 바꿔 넣는다 → 적는 도중에 꺼져도 앞서 저장한 판은 그대로다.
    /// 언제 저장하고 언제 지울지는 StageLabFlow가 정한다. 파일을 쓰거나 읽을 수 없는 컴퓨터에서도 게임은 계속된다(경고만 남긴다).</summary>
    internal static class RunSave
    {
        private static string FilePath => Path.Combine(Application.persistentDataPath, ProgressKey.Prefix + "Run.json");

        internal static bool Write(RunSnapshot run)
        {
            try
            {
                string fresh = FilePath + ".new";
                File.WriteAllText(fresh, JsonUtility.ToJson(run));
                if (File.Exists(FilePath)) File.Replace(fresh, FilePath, null);
                else File.Move(fresh, FilePath);
                return true;
            }
            catch (Exception error)
            {
                Debug.LogWarning($"[저장] 판을 저장하지 못했습니다: {error.Message}");
                return false;
            }
        }

        /// <summary>저장한 판을 읽는다. 없거나 이어 할 수 없는 파일이면 null.</summary>
        internal static RunSnapshot Read()
        {
            try
            {
                if (!File.Exists(FilePath)) return null;
                var run = JsonUtility.FromJson<RunSnapshot>(File.ReadAllText(FilePath));
                if (run != null && run.IsUsable()) return run;
                Debug.LogWarning("[저장] 이어 할 수 없는 저장 파일이라 쓰지 않습니다.");
            }
            catch (Exception error)
            {
                Debug.LogWarning($"[저장] 저장한 판을 읽지 못했습니다: {error.Message}");
            }
            return null;
        }

        internal static void Delete()
        {
            try { File.Delete(FilePath); }   // 없으면 아무 일도 없다
            catch (Exception error) { Debug.LogWarning($"[저장] 저장한 판을 지우지 못했습니다: {error.Message}"); }
        }
    }
}
