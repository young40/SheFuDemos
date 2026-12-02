//------------------------------------------------------------
// Shefu L3 demo (minimal). Validates the framework main loop:
// BaseComponent._Process -> GameFrameworkEntry.Update -> FsmManager.Update
// drives the procedure state machine created here.
//------------------------------------------------------------

using System;
using Godot;
using Shefu;
using Shefu.Fsm;
using Shefu.Localization;
using Shefu.Procedure;
using Shefu.Runtime;
using Shefu.Sound;

namespace StarForce.Procedure
{
    /// <summary>
    /// 启动流程：注册声音组，进入后立刻切到主流程，验证帧循环驱动状态机。
    /// </summary>
    public class ProcedureLaunch : ProcedureBase
    {
        private static readonly string[] SoundGroupNames = new string[] { "Music", "Sound", "UISound" };

        protected internal override void OnEnter(IFsm<IProcedureManager> procedureOwner)
        {
            base.OnEnter(procedureOwner);
            GD.Print("[Shefu Demo] ProcedureLaunch.OnEnter");

            // 注册声音组（Music/Sound/UISound），供 SoundExtension 播放使用。
            // AddSoundGroup 会一并实例化 AudioStreamPlayer 声音代理（L2 音频代理层）。
            SoundComponent soundComponent = Shefu.Runtime.GameEntry.GetComponent<SoundComponent>();
            if (soundComponent != null)
            {
                foreach (string soundGroupName in SoundGroupNames)
                {
                    if (!soundComponent.HasSoundGroup(soundGroupName))
                    {
                        soundComponent.AddSoundGroup(soundGroupName, new SoundGroupHelper());
                    }
                }
            }

            // 注册默认界面组（Default），供主菜单等表单打开使用。
            UIComponent uiComponent = Shefu.Runtime.GameEntry.GetComponent<UIComponent>();
            if (uiComponent != null && !uiComponent.HasUIGroup("Default"))
            {
                uiComponent.AddUIGroup("Default", 0);
            }

            // M6 设置持久化：启动后把已保存的音量 / 语言偏好应用到运行时（跨运行生效）。
            SettingComponent settingComponent = Shefu.Runtime.GameEntry.GetComponent<SettingComponent>();
            if (settingComponent != null)
            {
                // 音量：默认值 1.0，保存到 Setting 后下次启动仍生效。
                foreach (string soundGroupName in SoundGroupNames)
                {
                    ISoundGroup soundGroup = soundComponent.GetSoundGroup(soundGroupName);
                    if (soundGroup != null)
                    {
                        soundGroup.Volume = settingComponent.GetFloat(soundGroupName + "Volume", 1f);
                    }
                }

                // 语言：若玩家曾改过，则覆盖 LocalizationComponent 的 English 默认。
                if (settingComponent.HasSetting("Language"))
                {
                    string languageName = settingComponent.GetString("Language");
                    if (Enum.TryParse<Language>(languageName, out Language savedLanguage) && savedLanguage != Language.Unspecified)
                    {
                        ILocalizationManager localizationManager = GameFrameworkEntry.GetModule<ILocalizationManager>();
                        if (localizationManager != null)
                        {
                            localizationManager.Language = savedLanguage;
                        }
                    }
                }
            }
        }

        protected internal override void OnUpdate(IFsm<IProcedureManager> procedureOwner, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(procedureOwner, elapseSeconds, realElapseSeconds);
            ChangeState<ProcedureSplash>(procedureOwner);
        }

        protected internal override void OnLeave(IFsm<IProcedureManager> procedureOwner, bool isShutdown)
        {
            base.OnLeave(procedureOwner, isShutdown);
            GD.Print("[Shefu Demo] ProcedureLaunch.OnLeave");
        }
    }
}
