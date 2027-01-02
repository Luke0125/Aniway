using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using static AniWay.EnemyTestDataBuilder;

namespace AniWay
{
    /// <summary>메뉴 'AniWay → 소리 데이터 만들기'(에디터 전용). 다시 눌러도 같은 결과다 — 빈 칸만 채워서 Inspector에서 바꾼 파일·음량은 그대로 둔다.
    /// ① Audio/Sfx·Audio/Music(*.ogg) 가져오기 설정(효과음 Decompress On Load, 배경 음악 Streaming, 싸울 때 얹는 소리가 있는 곡은 Compressed In Memory)
    /// → ② Resources의 SoundData를 만들고 빈 칸을 파일 이름으로 채운다 → ③ 믹서 그룹(SFX·BGM) → ④ 메뉴 데이터의 클릭 소리를 click으로.
    /// 같은 순간의 다른 소리는 이름 뒤에 _2, _3을 붙여 두면 함께 들어간다(예: hit, hit_2, hit_3).</summary>
    static class SoundDataBuilder
    {
        const string Title = "소리 데이터 만들기";
        const string SfxFolder = "Assets/_Aniway/Audio/Sfx";
        const string MusicFolder = "Assets/_Aniway/Audio/Music";
        const string FightSuffix = "_fight";   // 싸울 때만 얹는 소리의 이름 끝(bgm_lab.ogg + bgm_lab_fight.ogg)
        const string DataFolder = "Assets/_Aniway/Scenes/ScriptableObjects/Sound/Resources";
        const string EnemyFolder = "Assets/_Aniway/Scenes/ScriptableObjects/Enemies";
        const int MaxVariations = 6;
        const string OldClick = "Click_Temp";

        // 칸(SoundData의 이름) → 파일(Audio/Sfx/이름.ogg 또는 .wav). 더 좋은 소리로 바꿀 때는 같은 이름으로 파일만 갈아 끼운다
        static readonly (string slot, string file)[] Slots =
        {
            ("AttackFox", "atk_fox"), ("AttackRhino", "atk_rhino"), ("AttackCobra", "atk_cobra"),
            ("AttackTurtle", "atk_turtle"), ("AttackRoadrunner", "atk_roadrunner"), ("AttackPlatypus", "atk_platypus"),
            ("Hit", "hit"), ("HitHeavy", "hit_heavy"), ("PlayerHurt", "player_hurt"), ("EnemyDie", "enemy_die"),
            ("Weaken", "weaken"), ("DotTick", "poison_tick"),
            ("Dash", "dash"), ("WindStepDash", "skill_roadrunner"), ("Swap", "swap"), ("Telegraph", "telegraph"),
            ("Blocked", "blocked"), ("BossGuarded", "blocked"), ("Pierce", "pierce"), ("Cancel", "cancel"), ("Bind", "bind"), ("WallHit", "wall_hit"),
            ("FoxLeap", "skill_fox_leap"), ("FoxLand", "skill_fox_land"), ("RhinoCharge", "skill_rhino_charge"),
            ("RhinoSlam", "skill_rhino_slam"), ("WindGather", "skill_wind"), ("PlatypusZap", "skill_platypus_zap"),
            ("CobraFang", "skill_cobra_fang"), ("CobraPop", "skill_cobra_pop"),
            ("TurtleShield", "skill_turtle_shield"), ("ShieldHit", "shield_hit"), ("ShieldBreak", "shield_break"),
            ("PurifyStart", "purify_start"), ("PurifyPulse", "purify_pulse"), ("PurifyCancel", "purify_cancel"),
            ("Purified", "purified"), ("Eat", "eat"), ("Pickup", "pickup"),
            ("DoorLock", "door_lock"), ("DoorOpen", "door_open"), ("StageStart", "stage_start"),
            ("BossIntro", "boss_intro"), ("BossBreak", "boss_break"), ("BossDown", "boss_down"),
            ("DroneSpawn", "drone_spawn"), ("Explosion", "explosion"),
            ("Devour", "devour"), ("Homecoming", "homecoming"), ("Blessing", "blessing"), ("GameOver", "game_over"),
            ("Heal", "heal"), ("LowHp", "low_hp"), ("SkillSelect", "skill_select"), ("Deny", "deny"),
            ("WaveStart", "wave_start"), ("RoomClear", "room_clear"), ("EnemyAppear", "enemy_appear"),
            ("EnemySwing", "enemy_swing"), ("EnemyCharge", "enemy_charge"), ("EnemyShot", "enemy_shot"), ("EnemySpit", "enemy_spit"),
            ("EnemyThrow", "enemy_throw"), ("EnemyFire", "enemy_fire"), ("EnemySplash", "enemy_splash"), ("EnemyZap", "enemy_zap"),
            ("DroneLaser", "drone_laser"),
            ("UiHover", "ui_hover"), ("UiOpen", "ui_open"), ("UiBack", "ui_back"), ("UiConfirm", "ui_confirm"), ("Achievement", "achievement"),
        };

        // 보스 패턴(Enemies/Boss/이름.asset) → 순간(BossAttackSounds의 칸)과 파일
        static readonly (string pattern, (string moment, string file)[] sounds)[] BossAttacks =
        {
            ("Pattern_Syringe", new[] { ("Warn", "researcher_load"), ("Strike", "researcher_shot") }),
            ("Pattern_Barrage", new[] { ("Warn", "researcher_charge"), ("Strike", "researcher_device"), ("EachShot", "researcher_bullet") }),
            ("Pattern_GasCan", new[] { ("Warn", "researcher_can"), ("Strike", "enemy_throw"), ("Landed", "gas_can") }),
            ("Pattern_Drones", new[] { ("Warn", "researcher_call") }),
            ("Pattern_Crocodile_Mud", new[] { ("Warn", "croc_gulp"), ("Strike", "croc_mud"), ("Second", "mud_burst"), ("Landed", "enemy_splash") }),
            ("Pattern_Crocodile_Ambush", new[] { ("Warn", "croc_dive"), ("Strike", "croc_emerge") }),
            ("Pattern_Crocodile_Roll", new[] { ("Warn", "croc_growl"), ("Strike", "croc_roll") }),
            ("Pattern_Crocodile_Bite", new[] { ("Warn", "croc_gape"), ("Strike", "croc_bite") }),
            ("Pattern_Crocodile_Tail", new[] { ("Strike", "croc_tail") }),
            ("Pattern_Scorpion_Claws", new[] { ("Warn", "scorp_snap"), ("Strike", "scorp_claw"), ("Second", "scorp_claw") }),
            ("Pattern_Scorpion_StingFan", new[] { ("Warn", "scorp_rattle"), ("Strike", "scorp_sting"), ("Second", "scorp_sting") }),
            ("Pattern_Scorpion_SandRidge", new[] { ("Warn", "scorp_sift"), ("Strike", "scorp_dig"), ("Second", "scorp_erupt") }),
            ("Pattern_Scorpion_TailStomp", new[] { ("Warn", "scorp_raise"), ("Strike", "scorp_stomp"), ("Second", "scorp_stomp"), ("Third", "scorp_stomp_heavy") }),
            ("Pattern_Bird_Fan", new[] { ("Warn", "bird_rustle"), ("Strike", "bird_fan"), ("Second", "bird_fan") }),
            ("Pattern_Bird_Whip", new[] { ("Warn", "bird_wire"), ("Strike", "bird_whip"), ("Second", "bird_whip") }),
            ("Pattern_Bird_Swoop", new[] { ("Warn", "bird_flutter"), ("Strike", "bird_swoop") }),
            ("Pattern_Bird_Dance", new[] { ("Warn", "bird_dance"), ("Strike", "bird_charm") }),
            ("Pattern_Bird_Mask", new[] { ("Warn", "bird_veil"), ("Strike", "bird_smoke"), ("Second", "bird_pop") }),
            ("Pattern_Bear_Rush", new[] { ("Warn", "bear_snort"), ("Strike", "bear_rush"), ("Second", "bear_rush") }),
            ("Pattern_Bear_Swipe", new[] { ("Warn", "bear_growl"), ("Strike", "bear_swipe"), ("Second", "bear_swipe"), ("Third", "bear_swipe_heavy") }),
            ("Pattern_Bear_Roar", new[] { ("Warn", "bear_breath"), ("Strike", "bear_blast") }),
            ("Pattern_Bear_Quake", new[] { ("Warn", "bear_rise"), ("Strike", "bear_stomp"), ("Second", "bear_stomp") }),
            ("Pattern_Bear_Avalanche", new[] { ("Warn", "bear_inhale"), ("Strike", "bear_howl"), ("Landed", "bear_snow") }),
        };

        // 보스(Enemies/이름.asset) → 목소리 파일, 등장할 때 땅속에서 솟는 소리 파일(솟지 않으면 null), 습성 동작의 소리 파일(없으면 null), 벽에 부딪히는 소리 파일(없으면 null)
        static readonly (string boss, string voice, string emerge, string habit, string wallHit)[] BossVoices =
        {
            ("Enemy_Researcher", "researcher_alarm", null, null, null), ("Enemy_Crocodile", "croc_roar", "croc_emerge", null, null),
            ("Enemy_Scorpion", "scorp_hiss", "scorp_erupt", null, null), ("Enemy_BirdOfParadise", "bird_cry", null, "bird_sweep", null),
            ("Enemy_PolarBear", "bear_roar", null, "bear_sniff", "bear_crash"),
        };

        // 배경 음악 칸 → 파일(Audio/Music/이름.ogg)
        static readonly (string field, string file)[] Music =
        {
            ("MusicTitle", "bgm_title"), ("MusicLab", "bgm_lab"), ("MusicSwamp", "bgm_swamp"),
            ("MusicDesert", "bgm_desert"), ("MusicForest", "bgm_forest"), ("MusicSnow", "bgm_snow"),
            ("MusicBoss", "bgm_boss"), ("MusicEnding", "bgm_ending"),
            ("FightLab", "bgm_lab" + FightSuffix), ("FightSwamp", "bgm_swamp" + FightSuffix),
            ("FightDesert", "bgm_desert" + FightSuffix), ("FightForest", "bgm_forest" + FightSuffix),
            ("FightSnow", "bgm_snow" + FightSuffix),
            ("FightBoss", "bgm_boss" + FightSuffix),
        };

        [MenuItem("AniWay/" + Title)]
        static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog(Title, "플레이를 멈춘 뒤에 다시 눌러 주세요.", "확인");
                return;
            }
            try
            {
                ImportSettings();
                EnsureFolder(DataFolder);
                SoundData data = LoadOrCreate<SoundData>(DataFolder, SoundData.ResourceName, d => { });
                var so = new SerializedObject(data);
                int linked = 0;
                foreach (var (slot, file) in Slots) linked += LinkSlot(so.FindProperty(slot), file, slot);
                linked += LinkBossAttacks(so.FindProperty("BossAttacks")) + LinkBossVoices(so.FindProperty("BossVoices"));
                foreach (var (field, file) in Music) linked += Link(so.FindProperty(field), $"{MusicFolder}/{file}.ogg", field);
                var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(UiAssetBuilder.MixerPath);
                if (mixer == null) throw new System.InvalidOperationException("믹서가 없다: " + UiAssetBuilder.MixerPath);
                linked += Link(so.FindProperty("SfxGroup"), UiAssetBuilder.FindGroup(mixer, "SFX"), "SfxGroup");
                linked += Link(so.FindProperty("BgmGroup"), UiAssetBuilder.FindGroup(mixer, "BGM"), "BgmGroup");
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(data);
                AssetDatabase.SaveAssetIfDirty(data);
                bool click = SetClickSound();
                Debug.Log($"[{Title}] 완료 — 칸 {Slots.Length}개·음악 파일 {Music.Length}개 · 빈 칸 {linked}개 채움 · 클릭 소리 {(click ? "click으로 바꿈" : "그대로")} · 데이터 {AssetDatabase.GetAssetPath(data)}", data);
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                EditorUtility.DisplayDialog(Title, "만들지 못했습니다: " + e.Message, "확인");
            }
        }

        // 효과음은 짧아서 미리 풀어 두고(Decompress On Load), 배경 음악은 길어서 읽으며 튼다(Streaming).
        // 싸울 때 얹는 소리가 있는 곡은 두 파일을 같은 순간에 시작해야 해서 압축한 채 메모리에 올려 둔다(Compressed In Memory). 이미 맞으면 다시 가져오지 않는다
        static void ImportSettings()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { SfxFolder, MusicFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is AudioImporter importer)) continue;
                bool music = path.StartsWith(MusicFolder);
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                AudioClipLoadType load = !music ? AudioClipLoadType.DecompressOnLoad
                    : HasFightLayer(path) ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.Streaming;
                if (settings.loadType == load && importer.loadInBackground == music) continue;
                settings.loadType = load;
                importer.defaultSampleSettings = settings;
                importer.loadInBackground = music;
                importer.SaveAndReimport();
            }
        }

        // 싸울 때 얹는 소리 자신이거나, 그런 짝이 있는 곡인가
        static bool HasFightLayer(string path)
        {
            string name = Path.GetFileNameWithoutExtension(path);
            return name.EndsWith(FightSuffix) || File.Exists($"{MusicFolder}/{name}{FightSuffix}.ogg");
        }

        // 칸의 파일이 비어 있을 때만 이름.ogg와 이름_2, 이름_3 …을 채운다(채웠으면 1)
        static int LinkSlot(SerializedProperty slot, string file, string name)
        {
            if (slot == null) throw new System.InvalidOperationException("SoundData에 칸이 없다: " + name);
            if (Link(slot.FindPropertyRelative("Clip"), FindSfx(file), name, file) == 0) return 0;
            SerializedProperty more = slot.FindPropertyRelative("Variations");
            more.ClearArray();
            for (int i = 2; i <= MaxVariations; i++)
            {
                AudioClip clip = FindSfx(file + "_" + i);
                if (clip == null) break;
                more.InsertArrayElementAtIndex(more.arraySize);
                more.GetArrayElementAtIndex(more.arraySize - 1).objectReferenceValue = clip;
            }
            return 1;
        }

        static AudioClip FindSfx(string file)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{SfxFolder}/{file}.ogg");
            return clip != null ? clip : AssetDatabase.LoadAssetAtPath<AudioClip>($"{SfxFolder}/{file}.wav");
        }

        static int LinkBossAttacks(SerializedProperty attacks)
        {
            int linked = 0;
            foreach (var (pattern, sounds) in BossAttacks)
            {
                SerializedProperty item = FindOrAdd(attacks, "Pattern", $"{EnemyFolder}/Boss/{pattern}.asset", "Warn", "Strike", "Second", "Third", "EachShot", "Landed");
                foreach (var (moment, file) in sounds) linked += LinkSlot(item.FindPropertyRelative(moment), file, pattern + "." + moment);
            }
            return linked;
        }

        static int LinkBossVoices(SerializedProperty voices)
        {
            int linked = 0;
            foreach (var (boss, voice, emerge, habit, wallHit) in BossVoices)
            {
                SerializedProperty item = FindOrAdd(voices, "Boss", $"{EnemyFolder}/{boss}.asset", "Voice", "Emerge", "Habit", "WallHit");
                linked += LinkSlot(item.FindPropertyRelative("Voice"), voice, boss);
                if (emerge != null) linked += LinkSlot(item.FindPropertyRelative("Emerge"), emerge, boss + ".Emerge");
                if (habit != null) linked += LinkSlot(item.FindPropertyRelative("Habit"), habit, boss + ".Habit");
                if (wallHit != null) linked += LinkSlot(item.FindPropertyRelative("WallHit"), wallHit, boss + ".WallHit");
            }
            return linked;
        }

        // 목록에서 그 데이터의 줄을 찾고, 없으면 빈 줄을 하나 늘린다. 늘린 줄은 앞줄을 그대로 베끼므로 소리 칸을 비우고 기본값을 넣는다
        static SerializedProperty FindOrAdd(SerializedProperty list, string key, string assetPath, params string[] slots)
        {
            var target = AssetDatabase.LoadAssetAtPath<ScriptableObject>(assetPath);
            if (target == null) throw new System.InvalidOperationException("찾지 못했다: " + assetPath);
            for (int i = 0; i < list.arraySize; i++)
                if (list.GetArrayElementAtIndex(i).FindPropertyRelative(key).objectReferenceValue == target) return list.GetArrayElementAtIndex(i);
            list.InsertArrayElementAtIndex(list.arraySize);
            SerializedProperty added = list.GetArrayElementAtIndex(list.arraySize - 1);
            foreach (string name in slots)
            {
                SerializedProperty slot = added.FindPropertyRelative(name);
                slot.FindPropertyRelative("Clip").objectReferenceValue = null;
                slot.FindPropertyRelative("Variations").ClearArray();
                slot.FindPropertyRelative("Volume").floatValue = 1f;
                slot.FindPropertyRelative("MinGap").floatValue = 0.03f;
            }
            added.FindPropertyRelative(key).objectReferenceValue = target;
            return added;
        }

        // 칸이 비어 있을 때만 채운다(채웠으면 1)
        static int Link(SerializedProperty property, string clipPath, string name) =>
            Link(property, AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath), name, clipPath);

        static int Link(SerializedProperty property, Object value, string name, string from = null)
        {
            if (property == null) throw new System.InvalidOperationException("SoundData에 칸이 없다: " + name);
            if (property.objectReferenceValue != null) return 0;
            if (value == null) throw new System.InvalidOperationException("찾지 못했다: " + (from ?? name));
            property.objectReferenceValue = value;
            return 1;
        }

        // 메뉴 데이터의 클릭 소리: 비었거나 예전 임시 소리(Click_Temp)일 때만 click으로 바꾼다(Inspector에서 고른 다른 소리는 그대로)
        static bool SetClickSound()
        {
            MenuData menu = UiAssetBuilder.LoadOrCreateMenuData();
            AudioClip click = FindSfx("click");
            if (click == null || menu.ClickSound == click) return false;
            if (menu.ClickSound != null && menu.ClickSound.name != OldClick) return false;
            var so = new SerializedObject(menu);
            so.FindProperty("ClickSound").objectReferenceValue = click;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(menu);
            AssetDatabase.SaveAssetIfDirty(menu);
            return true;
        }

        // Assets/_Aniway/ScriptableObjects/Sound/Resources처럼 여러 단계 폴더를 차례로 만든다
        static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
