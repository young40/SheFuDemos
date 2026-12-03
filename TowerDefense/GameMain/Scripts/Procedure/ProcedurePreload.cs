using Godot;
using Shefu;
using Shefu.Fsm;
using Shefu.Procedure;
using Shefu.Runtime;
using Flower.Data;

namespace Flower.Procedure
{
    /// <summary>
    /// 预加载流程：加载配置、数据表、字典，并装配 UI/Item/Sound 组件。
    /// </summary>
    public class ProcedurePreload : ProcedureBase
    {
        protected internal override void OnEnter(IFsm<IProcedureManager> procedureOwner)
        {
            base.OnEnter(procedureOwner);
            GD.Print("[TowerDefense] ProcedurePreload.OnEnter");

            GameEntry.Config.ParseData(StorageUtility.ReadAllTextOverridable(AssetUtility.GetConfigAsset("DefaultConfig")) ?? string.Empty);

            DataComponent dataComponent = GameEntry.Data;
            dataComponent.PreLoadAllData();

            // Direct res:// load is synchronous; mark ready immediately.
            dataComponent.LoadAllData();
            SetComponents();

            int nextSceneId = GameEntry.Config.GetInt(Constant.Config.SceneMenu, 2);
            procedureOwner.SetData(Constant.ProcedureData.NextSceneId, new VarInt32() { Value = nextSceneId });
            GD.Print(string.Format("[TowerDefense] ProcedurePreload done. NextSceneId={0}", nextSceneId));
            ChangeState<ProcedureChangeScene>(procedureOwner);
        }

        private void SetComponents()
        {
            SetUIComponent();
            SetSoundComponent();
            SetPlayerDefaults();
        }

        private void SetUIComponent()
        {
            UIGroupData[] uiGroupDatas = GameEntry.Data.GetData<DataUI>().GetAllUIGroupData();
            foreach (UIGroupData item in uiGroupDatas)
            {
                if (!GameEntry.UI.HasUIGroup(item.Name))
                {
                    GameEntry.UI.AddUIGroup(item.Name, item.Depth);
                }
            }
        }

        private void SetSoundComponent()
        {
            SoundGroupData[] soundGroupDatas = GameEntry.Data.GetData<DataSound>().GetAllSoundGroupData();
            foreach (SoundGroupData item in soundGroupDatas)
            {
                if (GameEntry.Sound.HasSoundGroup(item.Name))
                {
                    continue;
                }

                SoundGroupHelper helper = new SoundGroupHelper();
                helper.Name = item.Name;
                float volume = GameEntry.Setting.GetFloat(string.Format(Constant.Setting.SoundGroupVolume, item.Name), item.Volume);
                GameEntry.Sound.AddSoundGroup(item.Name, item.AvoidBeingReplacedBySamePriority, item.Mute, volume, item.SoundAgentCount, helper);
            }

            ApplySavedVolumes();
        }

        private static void ApplySavedVolumes()
        {
            float musicVolume = GameEntry.Setting.GetFloat(Constant.Setting.MusicVolume, 1f);
            float soundVolume = GameEntry.Setting.GetFloat(Constant.Setting.SoundVolume, 1f);
            float uiVolume = GameEntry.Setting.GetFloat(Constant.Setting.UISoundVolume, 1f);

            ApplyGroupVolume("Music", musicVolume);
            ApplyGroupVolume("SFX", soundVolume);
            ApplyGroupVolume("SFX/UI", uiVolume);

            string[] combatGroups =
            {
                "SFX/GameSFX/Towers/TowerAttacks/MG",
                "SFX/GameSFX/Towers/TowerAttacks/Laser",
                "SFX/GameSFX/Towers/TowerAttacks/Rocket",
                "SFX/GameSFX/Towers/TowerAttacks/SuperTower",
                "SFX/GameSFX/Explosions/EnemyDeath",
                "SFX/GameSFX/EnemyFiring",
                "SFX/GameSFX/Explosions/BaseHit",
                "SFX/GameSFX/Towers/Passive/TowerIdle",
                "SFX/GameSFX/Towers/Passive/CurrencyEarning",
                "SFX/GameSFX/Explosions/TowerDeath",
            };

            foreach (string group in combatGroups)
            {
                ApplyGroupVolume(group, soundVolume);
            }
        }

        private static void ApplyGroupVolume(string groupName, float volume)
        {
            if (GameEntry.Sound == null || string.IsNullOrEmpty(groupName) || !GameEntry.Sound.HasSoundGroup(groupName))
            {
                return;
            }

            Shefu.Sound.ISoundGroup soundGroup = GameEntry.Sound.GetSoundGroup(groupName);
            if (soundGroup != null)
            {
                soundGroup.Volume = volume;
                soundGroup.Mute = volume <= 0f;
            }
        }

        private void SetPlayerDefaults()
        {
            int playerHp = GameEntry.Config.GetInt(Constant.Config.PlayerHP, 10);
            GameEntry.Data.GetData<DataPlayer>().Reset(playerHp, 0);
        }
    }
}
