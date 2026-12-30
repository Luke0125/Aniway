using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Video;

namespace AniWay
{
    /// <summary>메뉴 AniWay → 컷씬 데이터 만들기: 영상의 가져오기 설정을 맞추고, CutsceneData 에셋을 만들어(있으면 그것을 쓴다) 영상·음량·글자·글꼴을 채운다.
    /// 다시 눌러도 같은 경로의 같은 에셋이라 GUID가 그대로이고, Inspector에서 바꾼 음량·글자는 건드리지 않는다(비어 있는 칸만 채운다).</summary>
    public static class CutsceneDataBuilder
    {
        const string VideoFolder = "Assets/_Aniway/Video/Cutscenes";
        const string DataFolder = "Assets/_Aniway/ScriptableObjects/Cutscene/Resources";
        const string FontPath = "Assets/_Aniway/UI/Fonts/UI_Main.asset";

        // 이름 · 음량(시험값) · 멈출 시각(잰 값 — 그 뒤는 검은 화면) · 제목 · 한 줄
        static readonly (string id, float volume, float stopAt, string title, string line)[] Defaults =
        {
            ("Opening", 0.30f, 9.6f, "", ""),
        };

        [MenuItem("AniWay/컷씬 데이터 만들기")]
        static void Build()
        {
            EnsureFolder(DataFolder);
            string assetPath = DataFolder + "/" + CutsceneData.ResourceName + ".asset";
            var data = AssetDatabase.LoadAssetAtPath<CutsceneData>(assetPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<CutsceneData>();
                AssetDatabase.CreateAsset(data, assetPath);
            }
            var entries = new System.Collections.Generic.List<CutsceneData.Entry>(data.Entries);
            foreach (var (id, volume, stopAt, title, line) in Defaults)
            {
                string videoPath = $"{VideoFolder}/{id}.mp4";
                KeepOriginal(videoPath);
                CutsceneData.Entry entry = data.Find(id);
                if (entry == null)
                {
                    entry = new CutsceneData.Entry { Id = id, Volume = volume, StopAt = stopAt, Title = title, Line = line };
                    entries.Add(entry);
                    data.Entries = entries.ToArray();
                }
                if (entry.Clip == null) entry.Clip = AssetDatabase.LoadAssetAtPath<VideoClip>(videoPath);
                if (entry.StopAt <= 0f) entry.StopAt = stopAt;   // 비어 있을 때만(바꾼 숫자는 그대로)
                if (entry.Clip == null) Debug.LogWarning($"[컷씬] {videoPath}을(를) 찾지 못했다");
            }
            if (data.Font == null) data.Font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();
            Selection.activeObject = data;
            Debug.Log($"[컷씬] {assetPath} — 영상 {Count(data)}/{Defaults.Length}개 연결 · 글꼴 {(data.Font != null ? data.Font.name : "없음")}");
        }

        // 원본 H.264+AAC를 그대로 쓴다(변환 끔): 맥·윈도우가 바로 튼다. 설정은 .meta에 남아서 같은 이름으로 덮어쓴 영상에도 그대로다
        static void KeepOriginal(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is VideoClipImporter importer)) return;
            VideoImporterTargetSettings settings = importer.defaultTargetSettings;
            if (!settings.enableTranscoding && importer.importAudio) return;
            settings.enableTranscoding = false;
            importer.defaultTargetSettings = settings;
            importer.importAudio = true;
            importer.SaveAndReimport();
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }

        static int Count(CutsceneData data)
        {
            int linked = 0;
            foreach (CutsceneData.Entry entry in data.Entries)
                if (entry != null && entry.Clip != null) linked++;
            return linked;
        }
    }
}
