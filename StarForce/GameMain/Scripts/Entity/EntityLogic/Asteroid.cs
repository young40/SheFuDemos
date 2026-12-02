//------------------------------------------------------------
// Game Framework
// Copyright (c) 2013-2021 Jiang Yin. All rights reserved.
// Homepage: https://gameframework.cn/
//------------------------------------------------------------
// Ported to Shefu (StarForce -> Godot/.NET). L3 entity logic.
// MonoBehaviour -> Godot Node3D (via L2 Entity). OnTriggerEnter -> Area3D signal
// (wired by entity scenes); movement uses Node3D transforms on the owning Entity.

using Godot;
using Shefu.Runtime;

namespace StarForce
{
    /// <summary>
    /// 小行星类。
    /// </summary>
    public partial class Asteroid : TargetableObject
    {
        private AsteroidData m_AsteroidData = null;
        private Vector3 m_RotateSphere = Vector3.Zero;

        public override void OnShow(object userData)
        {
            base.OnShow(userData);

            m_AsteroidData = userData as AsteroidData;
            if (m_AsteroidData == null)
            {
                Log.Error("Asteroid data is invalid.");
                return;
            }

            // 上游用 Random.insideUnitSphere：立方体内取点会把模长放大到 √3，
            // 少数小行星会明显转得过快，这里改成球内均匀取样。
            Vector3 axis = new Vector3(GD.Randf() * 2f - 1f, GD.Randf() * 2f - 1f, GD.Randf() * 2f - 1f);
            if (axis.LengthSquared() < 1e-6f)
            {
                axis = Vector3.Up;
            }

            m_RotateSphere = axis.Normalized() * Mathf.Pow(GD.Randf(), 1f / 3f);

            ApplyAsteroidTexture();
        }

        private void ApplyAsteroidTexture()
        {
            // The exported glb carries no base colour texture and imports with metallic 1,
            // so the rock renders as a bare metal blob. The original _dff/_nrm pair is
            // still shipped under Textures/, keyed by the entity asset name ("Asteroid01").
            string assetName = System.IO.Path.GetFileNameWithoutExtension(EntityAssetName);
            string textureName = assetName.Replace("Asteroid", "prop_asteroid_");
            Texture2D albedo = ResourceLoader.Load<Texture2D>(string.Format("res://GameMain/Textures/{0}_dff.png", textureName));
            if (albedo == null)
            {
                return;
            }

            MeshInstance3D mesh = FindMeshInstance(Entity);
            if (mesh == null)
            {
                return;
            }

            StandardMaterial3D material = new StandardMaterial3D();
            material.AlbedoTexture = albedo;
            Texture2D normal = ResourceLoader.Load<Texture2D>(string.Format("res://GameMain/Textures/{0}_nrm.png", textureName));
            if (normal != null)
            {
                material.NormalEnabled = true;
                material.NormalTexture = normal;
            }

            material.Roughness = 0.684f;
            material.Metallic = 0f;

            mesh.MaterialOverride = material;
        }

        public override void OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(elapseSeconds, realElapseSeconds);

            if (m_AsteroidData == null)
            {
                return;
            }

            Entity.GlobalPosition += new Vector3(0f, 0f, -m_AsteroidData.Speed * elapseSeconds);
            Entity.Rotation += m_RotateSphere * Mathf.DegToRad(m_AsteroidData.AngularSpeed) * elapseSeconds;
        }

        protected override void OnDead(Entity attacker)
        {
            base.OnDead(attacker);

            EntityComponent entityComponent = Shefu.Runtime.GameEntry.GetComponent<EntityComponent>();
            entityComponent.ShowEffect(new EffectData(entityComponent.GenerateSerialId(), m_AsteroidData.DeadEffectId)
            {
                Position = Entity.Position,
            });
            Shefu.Runtime.GameEntry.GetComponent<SoundComponent>().PlaySound(m_AsteroidData.DeadSoundId);
        }

        public override ImpactData GetImpactData()
        {
            return new ImpactData(m_AsteroidData.Camp, m_AsteroidData.HP, m_AsteroidData.Attack, 0);
        }
    }
}
