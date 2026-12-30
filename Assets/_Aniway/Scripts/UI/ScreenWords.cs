using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AniWay
{
    /// <summary>화면의 언어를 바꾼다. 언어를 고르면 이미 떠 있는 글과 그림까지 그 자리에서 새 언어로 다시 보인다.
    /// 씬과 프리팹에 미리 적어 둔 글은 TranslatedScreen이 맡는다. 씬에 있는 것은 씬이 열릴 때 저절로 들어오고,
    /// 실행 중에 프리팹으로 만드는 창은 만든 쪽이 만들자마자 Apply를 부른다.
    /// 코드가 적는 글은 매 프레임이나 창을 열 때마다 적으면 저절로 따라온다. 한 번만 적는 글은 Write나 Keep으로 적는다.</summary>
    internal static class ScreenWords
    {
        private static readonly List<TranslatedScreen> Screens = new List<TranslatedScreen>();
        private static readonly List<(Object Owner, Action Write)> Kept = new List<(Object, Action)>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Install()
        {
            Screens.Clear();
            Kept.Clear();
            SceneManager.sceneLoaded -= OnSceneLoaded;   // 플레이를 여러 번 눌러도 한 번만 등록
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        // 씬의 Awake 뒤, Start 앞에 불린다
        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ForgetDestroyed();
            foreach (GameObject root in scene.GetRootGameObjects()) Apply(root);
        }

        /// <summary>언어를 바꾸고 떠 있는 화면을 모두 그 언어로 다시 보인다. 지금 언어와 같으면 아무것도 하지 않는다.</summary>
        internal static void Use(GameLanguage language)
        {
            if (language == Words.Language) return;
            Words.Use(language);
            ForgetDestroyed();
            foreach (TranslatedScreen screen in Screens) screen.Show();
            for (int i = 0; i < Kept.Count; i++) Kept[i].Write();   // 다시 적다가 새 글이 더해져도 멈추지 않게 번호로 돈다
        }

        /// <summary>root 아래에 한국어로 적혀 있는 글과 그림을 지금 언어로 보이고, 언어가 바뀌면 따라 바뀌게 한다. 꺼져 있는 것도 함께.</summary>
        internal static void Apply(GameObject root)
        {
            var screen = new TranslatedScreen(root);
            Screens.Add(screen);
            if (Words.Language != GameLanguage.Korean) screen.Show();   // 한국어는 적혀 있는 그대로 둔다
        }

        /// <summary>한 번만 적는 글: 지금 언어로 적고, 언어가 바뀔 때마다 다시 적는다.
        /// 같은 칸에 나중에 다른 글을 적을 때도 Write로 적는다(언어를 바꾸면 마지막에 Write로 적은 글이 남는다).</summary>
        internal static void Write(TMP_Text label, string korean) => Keep(label, () => label.text = Words.Of(korean));

        /// <summary>한 번만 하는 일 가운데 언어를 따르는 것: write를 지금 부르고, 언어가 바뀔 때마다 다시 부른다. owner가 없어지면 잊는다.</summary>
        internal static void Keep(Object owner, Action write)
        {
            write();
            Kept.Add((owner, write));
        }

        private static void ForgetDestroyed()
        {
            Screens.RemoveAll(screen => screen.IsDestroyed);
            Kept.RemoveAll(kept => kept.Owner == null);
        }
    }
}
