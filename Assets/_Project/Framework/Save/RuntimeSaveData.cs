using System;

namespace FPSRougeLike.Framework.Save
{
    /// <summary>
    /// 运行时存档数据 —— 记录玩家游戏进度和状态。
    /// </summary>
    [Serializable]
    public class RuntimeSaveData
    {
        // ── 统计 ──
        public int TotalKills;
        public int TotalDeaths;
        public int TotalRuns;
        public int BestWave;
        public float TotalPlayTime;

        // ── 当前 Run ──
        public int CurrentWave;
        public int EnemiesRemaining;
        public int ChoicesRemaining;

        // ── 角色属性 ──
        public string CharacterClass;
        public float MaxHP;
        public float CurrentHP;
        public float Speed;

        // ── 技能 ──
        public string[] ActiveSkillIds;
        public int[] ActiveSkillLevels;

        // ── 设置 ──
        public float MouseSensitivity;
        public float MasterVolume;
        public float MusicVolume;
        public float SfxVolume;
        public int QualityLevel;
        public bool Fullscreen;

        /// <summary>从 ISaveStore 加载。</summary>
        public static RuntimeSaveData Load(ISaveStore store)
        {
            return new RuntimeSaveData
            {
                TotalKills = store.GetInt("stat_total_kills"),
                TotalDeaths = store.GetInt("stat_total_deaths"),
                TotalRuns = store.GetInt("stat_total_runs"),
                BestWave = store.GetInt("stat_best_wave"),
                TotalPlayTime = store.GetFloat("stat_play_time"),

                CurrentWave = store.GetInt("run_current_wave", 1),
                EnemiesRemaining = store.GetInt("run_enemies_remaining"),
                ChoicesRemaining = store.GetInt("run_choices_remaining", 3),

                CharacterClass = store.GetString("char_class", "Soldier"),
                MaxHP = store.GetFloat("char_max_hp", 100f),
                CurrentHP = store.GetFloat("char_current_hp", 100f),
                Speed = store.GetFloat("char_speed", 6f),

                ActiveSkillIds = SplitCsv(store.GetString("skills_ids")),
                ActiveSkillLevels = ParseIntCsv(store.GetString("skills_levels")),

                MouseSensitivity = store.GetFloat("set_mouse_sens", 2f),
                MasterVolume = store.GetFloat("set_master_vol", 1f),
                MusicVolume = store.GetFloat("set_music_vol", 0.8f),
                SfxVolume = store.GetFloat("set_sfx_vol", 1f),
                QualityLevel = store.GetInt("set_quality", 2),
                Fullscreen = store.GetInt("set_fullscreen", 1) == 1,
            };
        }

        /// <summary>保存到 ISaveStore。</summary>
        public void Save(ISaveStore store)
        {
            store.SetInt("stat_total_kills", TotalKills);
            store.SetInt("stat_total_deaths", TotalDeaths);
            store.SetInt("stat_total_runs", TotalRuns);
            store.SetInt("stat_best_wave", BestWave);
            store.SetFloat("stat_play_time", TotalPlayTime);

            store.SetInt("run_current_wave", CurrentWave);
            store.SetInt("run_enemies_remaining", EnemiesRemaining);
            store.SetInt("run_choices_remaining", ChoicesRemaining);

            store.SetString("char_class", CharacterClass ?? "Soldier");
            store.SetFloat("char_max_hp", MaxHP);
            store.SetFloat("char_current_hp", CurrentHP);
            store.SetFloat("char_speed", Speed);

            store.SetString("skills_ids", string.Join(",", ActiveSkillIds ?? Array.Empty<string>()));
            store.SetString("skills_levels", string.Join(",", Array.ConvertAll(ActiveSkillLevels ?? Array.Empty<int>(), x => x.ToString())));

            store.SetFloat("set_mouse_sens", MouseSensitivity);
            store.SetFloat("set_master_vol", MasterVolume);
            store.SetFloat("set_music_vol", MusicVolume);
            store.SetFloat("set_sfx_vol", SfxVolume);
            store.SetInt("set_quality", QualityLevel);
            store.SetInt("set_fullscreen", Fullscreen ? 1 : 0);

            store.Save();
        }

        private static string[] SplitCsv(string csv)
        {
            if (string.IsNullOrWhiteSpace(csv)) return Array.Empty<string>();
            return csv.Split(',', System.StringSplitOptions.RemoveEmptyEntries);
        }

        private static int[] ParseIntCsv(string csv)
        {
            var parts = SplitCsv(csv);
            var result = new int[parts.Length];
            for (int i = 0; i < parts.Length; i++)
                int.TryParse(parts[i], out result[i]);
            return result;
        }
    }
}
