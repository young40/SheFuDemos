//------------------------------------------------------------
// Shefu L3 demo (StarForce -> Godot/.NET). See ProcedureLaunch.cs header.
//
// T31/T32: drives the SurvivalGame gameplay loop. OnEnter spawns the player aircraft
// via GameBase (which uses EntityExtension.ShowMyAircraft) and ticks the game each
// frame; when the player dies the procedure returns to the menu after a short delay.
//============================================================

using Godot;
using Shefu;
using Shefu.Event;
using Shefu.Fsm;
using Shefu.Procedure;
using Shefu.Runtime;
using StarForce;
using System.Collections.Generic;

namespace StarForce.Procedure
{
    /// <summary>
    /// 主流程：驱动生存玩法主循环（生成玩家机、刷小行星、死亡回菜单）。
    /// </summary>
    public class ProcedureMain : ProcedureBase
    {
        private const float GameOverDelayedSeconds = 2f;

        private readonly Dictionary<GameMode, GameBase> m_Games = new Dictionary<GameMode, GameBase>();
        private GameBase m_CurrentGame = null;
        private bool m_GotoMenu = false;
        private float m_GotoMenuDelaySeconds = 0f;

        protected internal override void OnInit(IFsm<IProcedureManager> procedureOwner)
        {
            base.OnInit(procedureOwner);
            m_Games.Add(GameMode.Survival, new SurvivalGame());
        }

        protected internal override void OnEnter(IFsm<IProcedureManager> procedureOwner)
        {
            base.OnEnter(procedureOwner);

            m_GotoMenu = false;

            EntityComponent entityComponent = Shefu.Runtime.GameEntry.GetComponent<EntityComponent>();
            string[] entityGroups = new string[] { "Aircraft", "Bullet", "Asteroid", "Effect", "Armor", "Weapon", "Thruster" };
            foreach (string group in entityGroups)
            {
                if (!entityComponent.HasEntityGroup(group))
                {
                    entityComponent.AddEntityGroup(group, new DefaultEntityGroupHelper());
                }
            }

            m_CurrentGame = m_Games[GameMode.Survival];
            m_CurrentGame.Initialize();
            GD.Print("[Shefu Demo] ProcedureMain.OnEnter: SurvivalGame started.");
        }

        protected internal override void OnUpdate(IFsm<IProcedureManager> procedureOwner, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(procedureOwner, elapseSeconds, realElapseSeconds);

            if (m_CurrentGame != null && !m_CurrentGame.GameOver)
            {
                m_CurrentGame.Update(elapseSeconds, realElapseSeconds);
                return;
            }

            if (!m_GotoMenu)
            {
                m_GotoMenu = true;
                m_GotoMenuDelaySeconds = 0f;
                GD.Print("[Shefu Demo] ProcedureMain: player dead — returning to menu.");
            }

            m_GotoMenuDelaySeconds += elapseSeconds;
            if (m_GotoMenuDelaySeconds >= GameOverDelayedSeconds)
            {
                // 交回菜单场景而不是只切流程：直接切流程会把菜单界面叠在已经清空的战斗场景上。
                int menuSceneId = Shefu.Runtime.GameEntry.GetComponent<ConfigComponent>().GetInt("Scene.Menu");
                procedureOwner.SetData("NextSceneId", new VarInt32() { Value = menuSceneId });
                ChangeState<ProcedureChangeScene>(procedureOwner);
            }
        }

        protected internal override void OnLeave(IFsm<IProcedureManager> procedureOwner, bool isShutdown)
        {
            if (m_CurrentGame != null)
            {
                m_CurrentGame.Shutdown();
                m_CurrentGame = null;
            }

            base.OnLeave(procedureOwner, isShutdown);
            GD.Print("[Shefu Demo] ProcedureMain.OnLeave");
        }
    }
}
