using Godot;
using Shefu.Runtime;
using Flower.Data;

namespace Flower
{
    /// <summary>
    /// 炮塔实体基类：运行时 Tower 数据、攻击、升级、出售、受击。
    /// 场景约定：根节点本脚本；子节点 Attacker / Targetter / Visual；可选 CollisionShape3D。
    /// </summary>
    public abstract partial class EntityTowerBase : EntityTargetable, IPause
    {
        [Export] public bool CanAttackAir { get; set; } = false;
        [Export] public bool CanAttackGround { get; set; } = true;

        private Tower tower;
        private float currentHP;
        private bool pause;
        private Attacker attacker;
        private Targetter targetter;
        private EntityTowerLevel towerLevelEntity;
        private int towerLevelEntitySerialId;
        private Node3D hpBarAnchor;
        private bool hpBarLoaded;

        public Tower Tower => tower;
        public Attacker Attacker => attacker;
        public Targetter Targetter => targetter;
        public float CurrentHP => currentHP;
        public float MaxHP => tower?.MaxHP ?? 0f;
        public bool IsDeath => currentHP <= 0f;
        public override bool IsTargetable => !IsDeath && Visible;
        public bool IsPaused => pause;

        /// <summary>
        /// 创建攻击器配置。
        /// </summary>
        protected abstract AttackerData CreateAttackerData(Tower tower);

        /// <summary>
        /// 创建发射器（子类可覆盖）。
        /// </summary>
        protected virtual ILauncher CreateLauncher()
        {
            return new CommonLauncher();
        }

        public override void OnShow(object userData)
        {
            base.OnShow(userData);

            if (userData is not EntityDataTower entityDataTower || entityDataTower.Tower == null)
            {
                Log.Error("EntityTowerBase userData invalid. EntityId='{0}'", Id);
                return;
            }

            tower = entityDataTower.Tower;
            currentHP = MaxHP > 0f ? MaxHP : 100f;
            pause = false;
            hpBarLoaded = false;
            hpBarAnchor = GetNodeOrNull<Node3D>("HealthBar");

            ResolveSceneNodes();

            AttackerData attackerData = CreateAttackerData(tower);
            attacker?.Configure(attackerData, CreateLauncher());
            if (targetter != null && attackerData != null)
            {
                targetter.DefaultRange = attackerData.Range;
                targetter.TargetAir = CanAttackAir;
                targetter.TargetGround = CanAttackGround;
            }

            ShowTowerLevelVisual();
            attacker?.StartFire();
        }

        public override void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(elapseSeconds, realElapseSeconds);

            if (pause || tower == null)
            {
                return;
            }

            // 能量塔等被动塔不攻击时由子类自行处理
        }

        public override void OnHide(bool isShutdown, object userData)
        {
            attacker?.StopFire();
            HideTowerLevelVisual();

            tower = null;
            attacker = null;
            targetter = null;
            currentHP = 0f;
            hpBarLoaded = false;
            hpBarAnchor = null;

            base.OnHide(isShutdown, userData);
        }

        private void ResolveSceneNodes()
        {
            attacker = EntityLogicEx.FindChildOfType<Attacker>(this) ?? GetNodeOrNull<Attacker>("Attacker");
            targetter = EntityLogicEx.FindChildOfType<Targetter>(this) ?? GetNodeOrNull<Targetter>("Targetter");
            if (attacker != null && targetter == null)
            {
                targetter = attacker.GetNodeOrNull<Targetter>("Targetter");
            }

            if (targetter == null)
            {
                targetter = new Targetter();
                targetter.Name = "Targetter";
                targetter.CollisionMask = Constant.PhysicsLayer.Enemies;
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
        /// 打开炮塔控制面板。
        /// </summary>
        public virtual void ShowControlForm()
        {
            if (tower == null)
            {
                Log.Warning("ShowControlForm: tower is null");
                return;
            }

            GameEntry.UI.OpenUIForm(EnumUIForm.UITowerControllerForm, this);
        }

        /// <summary>
        /// 升级炮塔。
        /// </summary>
        public virtual void Upgrade()
        {
            if (tower == null || tower.IsMaxLevel)
            {
                return;
            }

            int lastLevel = tower.Level;
            tower.Upgrade();
            GameEntry.Sound?.PlaySound(EnumSound.TDTowerUpgrade);
            GameEntry.Event.FireNow(this, UpgradeTowerEventArgs.Create(tower, lastLevel));

            // 刷新攻击参数
            AttackerData attackerData = CreateAttackerData(tower);
            attacker?.Configure(attackerData);
            if (targetter != null && attackerData != null)
            {
                targetter.DefaultRange = attackerData.Range;
            }

            ShowTowerLevelVisual();
        }

        /// <summary>
        /// 出售炮塔。
        /// </summary>
        public virtual void Sell()
        {
            if (tower == null)
            {
                return;
            }

            DataPlayer dataPlayer = GameEntry.Data.GetData<DataPlayer>();
            if (dataPlayer != null)
            {
                float lastEnergy = dataPlayer.Energy;
                dataPlayer.Energy += tower.SellEnergy;
                GameEntry.Event.FireNow(this, PlayerEnergyChangeEventArgs.Create(lastEnergy, dataPlayer.Energy));
            }

            GameEntry.Event.FireNow(this, HideTowerInLevelEventArgs.Create(tower.SerialId));
        }

        /// <summary>
        /// 受击。首次受伤才加载血条实体（Unity EntityTargetable.Damage 语义）。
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
        /// 血条跟随点：塔 prefab 的 HealthBar 子节点（Unity 塔为原点上方 3m）。
        /// </summary>
        public override Vector3 FollowPoint => hpBarAnchor != null
            ? hpBarAnchor.GlobalPosition
            : GlobalPosition;

        /// <summary>
        /// 首次受伤时才加载血条实体。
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
                    EntityHPBar bar = entity as EntityHPBar;
                    bar?.Bind(this);
                },
                EntityData.Create(FollowPoint, Quaternion.Identity)));
        }

        protected virtual void OnDeath()
        {
            GameEntry.Event.FireNow(this, ShowEntityInLevelEventArgs.Create(
                (int)EnumEntity.TowerDeathExplosion,
                typeof(EntityParticleAutoHide),
                null,
                EntityData.Create(GlobalPosition, Quaternion.Identity)));

            GameEntry.Event.FireNow(this, HideTowerInLevelEventArgs.Create(tower?.SerialId ?? 0));
        }

        private void ShowTowerLevelVisual()
        {
            if (tower == null)
            {
                return;
            }

            HideTowerLevelVisual();

            int levelEntityId = tower.LevelEntityId;
            if (levelEntityId <= 0)
            {
                return;
            }

            GameEntry.Event.FireNow(this, ShowEntityInLevelEventArgs.Create(
                levelEntityId,
                typeof(EntityTowerLevel),
                (entity) =>
                {
                    towerLevelEntity = entity as EntityTowerLevel;
                    towerLevelEntitySerialId = entity?.Id ?? 0;
                    towerLevelEntity?.AttachToTower(this);
                },
                EntityData.Create(GlobalPosition, Quaternion.FromEuler(GlobalRotation))));
        }

        private void HideTowerLevelVisual()
        {
            if (towerLevelEntity != null)
            {
                GameEntry.Event.FireNow(this, HideEntityInLevelEventArgs.Create(towerLevelEntity.Id));
                towerLevelEntity = null;
                towerLevelEntitySerialId = 0;
            }
        }

        /// <summary>
        /// 触发当前塔等级视觉实体上的粒子特效爆发一次。
        /// 能量塔每次产出能量时调用，等价 Unity EntityEnergyPylon.RaiseEnergy
        /// 中的 entityLogicTowerLevel.effect.Play(true)。
        /// </summary>
        protected void PlayLevelEffect()
        {
            if (towerLevelEntity != null && GodotObject.IsInstanceValid(towerLevelEntity))
            {
                IntervalParticleSystemPlayer player =
                    EntityLogicEx.FindChildOfType<IntervalParticleSystemPlayer>(towerLevelEntity);
                player?.Trigger();
            }
        }

        public void Pause()
        {
            pause = true;
            attacker?.StopFire();
            ProcessMode = ProcessModeEnum.Disabled;
        }

        public void Resume()
        {
            pause = false;
            ProcessMode = ProcessModeEnum.Inherit;
            if (!IsDeath)
            {
                attacker?.StartFire();
            }
        }
    }
}
