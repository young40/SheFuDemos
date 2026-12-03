using Godot;
using Shefu.Runtime;
using Shefu;
using Shefu.Fsm;
using System.Collections.Generic;
using Flower.Data;

namespace Flower
{
    /// <summary>
    /// 敌人实体基类：HP / FSM / 目标选择 / 攻击 / 死亡。
    /// 场景约定：根节点为本脚本；可选子节点 Targetter / Attacker / HPBar 锚点。
    /// </summary>
    public abstract partial class EntityEnemy : EntityTargetable, IPause
    {
        private EnemyData enemyData;
        private LevelPath path;
        private float currentHP;
        private bool pause;
        private IFsm<EntityEnemy> fsm;
        private Targetter targetter;
        private Attacker attacker;
        private EntityHPBar hpBar;
        private Node3D hpBarAnchor;
        private bool hpBarLoaded;
        private float speedDownTimer;
        private float speedDownRate;
        private int pathNodeIndex;

        public EnemyData EnemyData => enemyData;
        public LevelPath Path => path;
        public float CurrentHP => currentHP;
        public float MaxHP => enemyData?.MaxHP ?? 0f;
        public float HPRatio => MaxHP > 0f ? Mathf.Clamp(currentHP / MaxHP, 0f, 1f) : 0f;
        public bool IsDeath => currentHP <= 0f;
        public override bool IsTargetable => !IsDeath && Visible;
        public Targetter Targetter => targetter;
        public Attacker Attacker => attacker;
        public IFsm<EntityEnemy> Fsm => fsm;
        public bool IsPaused => pause;
        public float SpeedDownRate => speedDownTimer > 0f ? speedDownRate : 0f;
        public float EffectiveSpeed
        {
            get
            {
                float speed = enemyData?.Speed ?? 0f;
                return speed * (1f - SpeedDownRate);
            }
        }

        /// <summary>
        /// 初始状态集合（飞行敌人覆盖）。
        /// </summary>
        protected virtual IEnumerable<FsmState<EntityEnemy>> CreateFsmStates()
        {
            yield return new EnemyMoveState();
            yield return new EnemyAttackTowerState();
            yield return new EnemyAttackHomeBaseState();
        }

        /// <summary>
        /// 初始状态类型。
        /// </summary>
        protected virtual System.Type InitialStateType => typeof(EnemyMoveState);

        public override void OnShow(object userData)
        {
            base.OnShow(userData);

            if (userData is not EntityDataEnemy entityDataEnemy || entityDataEnemy.EnemyData == null)
            {
                Log.Error("EntityEnemy userData invalid. EntityId='{0}'", Id);
                return;
            }

            enemyData = entityDataEnemy.EnemyData;
            path = entityDataEnemy.Path;
            currentHP = MaxHP;
            speedDownTimer = 0f;
            speedDownRate = 0f;
            pause = false;
            pathNodeIndex = 0;
            hpBar = null;
            hpBarLoaded = false;
            hpBarAnchor = GetNodeOrNull<Node3D>("HealthBar");

            ResolveSceneNodes();

            if (fsm != null)
            {
                GameEntry.Fsm?.DestroyFsm(fsm);
                fsm = null;
            }

            List<FsmState<EntityEnemy>> states = new List<FsmState<EntityEnemy>>(CreateFsmStates());
            if (states.Count > 0 && GameEntry.Fsm != null)
            {
                fsm = GameEntry.Fsm.CreateFsm(string.Format("EntityEnemy-{0}", Id), this, states);
                fsm.Start(InitialStateType);
            }

            // 血条懒加载：Unity 语义 = 首次受伤才显示实体（见 EnsureHpBar）。
        }

        public override void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(elapseSeconds, realElapseSeconds);

            if (pause || enemyData == null)
            {
                return;
            }

            if (speedDownTimer > 0f)
            {
                speedDownTimer -= elapseSeconds;
                if (speedDownTimer <= 0f)
                {
                    speedDownTimer = 0f;
                    speedDownRate = 0f;
                }
            }

            hpBar?.Follow(FollowPoint, HPRatio);
        }

        /// <summary>
        /// 血条跟随点：敌人 prefab 的 HealthBar 子节点（Unity 各敌人高度不同）。
        /// </summary>
        public override Vector3 FollowPoint => hpBarAnchor != null
            ? hpBarAnchor.GlobalPosition
            : GlobalPosition;

        /// <summary>
        /// 死亡特效挂载偏移（Unity 敌人 prefab 的 DeadEffect.deadEffectOffset：
        /// buggy +0.5y / tank+boss +1.5y / copter 原点）。
        /// </summary>
        public virtual Vector3 DeathEffectOffset => Vector3.Zero;

        /// <summary>
        /// 首次受伤时才加载血条实体（Unity EntityTargetable.Damage 语义）。
        /// </summary>
        private void EnsureHpBar()
        {
            if (hpBarLoaded)
            {
                return;
            }

            hpBarLoaded = true;
            GameEntry.Event.FireNow(this, ShowEntityInLevelEventArgs.Create(
                (int)EnumEntity.HPBar,
                typeof(EntityHPBar),
                (entity) =>
                {
                    hpBar = entity as EntityHPBar;
                    hpBar?.Bind(this);
                },
                EntityData.Create(FollowPoint, Quaternion.Identity)));
        }

        public override void OnHide(bool isShutdown, object userData)
        {
            if (fsm != null)
            {
                GameEntry.Fsm?.DestroyFsm(fsm);
                fsm = null;
            }

            if (hpBar != null)
            {
                GameEntry.Event.FireNow(this, HideEntityInLevelEventArgs.Create(hpBar.Id));
                hpBar = null;
            }

            hpBarLoaded = false;
            hpBarAnchor = null;

            enemyData = null;
            path = null;
            currentHP = 0f;
            targetter = null;
            attacker = null;
            pathNodeIndex = 0;

            base.OnHide(isShutdown, userData);
        }

        private void ResolveSceneNodes()
        {
            targetter = EntityLogicEx.FindChildOfType<Targetter>(this) ?? GetNodeOrNull<Targetter>("Targetter");
            attacker = EntityLogicEx.FindChildOfType<Attacker>(this) ?? GetNodeOrNull<Attacker>("Attacker");

            // Placeholder scenes may omit combat nodes; create them so enemies can fight.
            if (targetter == null)
            {
                targetter = new Targetter();
                targetter.Name = "Targetter";
                targetter.CollisionMask = Constant.PhysicsLayer.Towers;
                AddChild(targetter);
            }

            if (attacker == null)
            {
                attacker = new Attacker();
                attacker.Name = "Attacker";
                AddChild(attacker);
            }

            attacker.EnsureInitialized(this);
        }

        /// <summary>
        /// 受击。
        /// </summary>
        public virtual void TakeDamage(float damage)
        {
            if (IsDeath)
            {
                return;
            }

            EnsureHpBar();

            currentHP -= damage;
            if (currentHP <= 0f)
            {
                currentHP = 0f;
                OnDeath();
            }
        }

        /// <summary>
        /// 施加减速。
        /// </summary>
        public void ApplySlow(float rate, float duration)
        {
            if (rate < 0f || rate > 1f)
            {
                return;
            }

            speedDownRate = Mathf.Max(speedDownRate, rate);
            speedDownTimer = Mathf.Max(speedDownTimer, duration);
        }

        /// <summary>
        /// 沿路径顺序前进到下一个点。返回是否到达终点。
        /// </summary>
        public bool MoveTowardsNextPoint(float delta)
        {
            if (path == null || path.PathNodes == null || path.PathNodes.Length == 0)
            {
                return true;
            }

            Node3D[] nodes = path.PathNodes;
            const float arriveDistance = 0.5f;
            Vector3 pos = GlobalPosition;

            // Skip already-reached nodes.
            while (pathNodeIndex < nodes.Length)
            {
                Node3D node = nodes[pathNodeIndex];
                if (node == null)
                {
                    pathNodeIndex++;
                    continue;
                }

                float d = new Vector2(pos.X - node.GlobalPosition.X, pos.Z - node.GlobalPosition.Z).Length();
                if (d > arriveDistance)
                {
                    break;
                }

                pathNodeIndex++;
            }

            if (pathNodeIndex >= nodes.Length)
            {
                return true;
            }

            Node3D target = nodes[pathNodeIndex];
            if (target == null)
            {
                return true;
            }

            Vector3 to = target.GlobalPosition - pos;
            to.Y = 0f;
            float dist = to.Length();
            if (dist <= arriveDistance)
            {
                pathNodeIndex++;
                return pathNodeIndex >= nodes.Length;
            }

            Vector3 dir = to / dist;
            float step = EffectiveSpeed * delta;
            if (step >= dist)
            {
                GlobalPosition = new Vector3(target.GlobalPosition.X, GlobalPosition.Y, target.GlobalPosition.Z);
                pathNodeIndex++;
                return pathNodeIndex >= nodes.Length;
            }

            GlobalPosition += dir * step;
            if (dir.LengthSquared() > 0.0001f)
            {
                GlobalRotation = EntityLogicEx.LookRotationY(GlobalPosition, GlobalPosition + dir);
            }

            return false;
        }

        /// <summary>
        /// 抵达基地：扣玩家 HP 后隐藏。
        /// </summary>
        public void ReachHomeBase()
        {
            DataPlayer dataPlayer = GameEntry.Data.GetData<DataPlayer>();
            if (dataPlayer != null && enemyData != null)
            {
                int lastHP = dataPlayer.HP;
                dataPlayer.HP = Mathf.Max(0, dataPlayer.HP - enemyData.Damage);
                GameEntry.Sound?.PlaySound(EnumSound.base_attack, this);
                GameEntry.Event.FireNow(this, PlayerHPChangeEventArgs.Create(lastHP, dataPlayer.HP));
                if (dataPlayer.HP <= 0)
                {
                    GameEntry.Data.GetData<DataLevel>()?.GameFail();
                }
            }

            GameEntry.Event.FireNow(this, HideEnemyEventArgs.Create(Id));
        }

        protected virtual void OnDeath()
        {
            // 击杀奖励能量
            DataPlayer dataPlayer = GameEntry.Data.GetData<DataPlayer>();
            if (dataPlayer != null && enemyData != null)
            {
                float lastEnergy = dataPlayer.Energy;
                dataPlayer.Energy += (int)enemyData.AddEnergy;
                GameEntry.Event.FireNow(this, PlayerEnergyChangeEventArgs.Create(lastEnergy, dataPlayer.Energy));
            }

            // 死亡特效 + 音效（音效挂在特效实体上，随爆炸位置播放）
            EnumEntity deathPfx = enemyData != null && enemyData.MaxHP >= 100f
                ? EnumEntity.BigDeathExplosionPfx
                : EnumEntity.SmallDeathExplosionPfx;
            GameEntry.Event.FireNow(this, ShowEntityInLevelEventArgs.Create(
                (int)deathPfx,
                typeof(EntityParticleAutoHide),
                null,
                EntityDataFollower.Create(DeathSound, GlobalPosition + DeathEffectOffset, Quaternion.Identity)));

            GameEntry.Event.FireNow(this, HideEnemyEventArgs.Create(Id));
        }

        /// <summary>
        /// 死亡爆炸音效（子类可覆盖）。
        /// </summary>
        protected virtual EnumSound DeathSound
        {
            get
            {
                int index = (Id % 5);
                return index switch
                {
                    0 => EnumSound.EnemiesExploding1,
                    1 => EnumSound.EnemiesExploding2,
                    2 => EnumSound.EnemiesExploding3,
                    3 => EnumSound.EnemiesExploding4,
                    _ => EnumSound.EnemiesExploding5,
                };
            }
        }

        public void Pause()
        {
            pause = true;
            ProcessMode = ProcessModeEnum.Disabled;
        }

        public void Resume()
        {
            pause = false;
            ProcessMode = ProcessModeEnum.Inherit;
        }
    }
}
