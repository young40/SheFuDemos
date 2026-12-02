//------------------------------------------------------------
// Game Framework
// Copyright (c) 2013-2021 Jiang Yin. All rights reserved.
// Homepage: https://gameframework.cn/
//------------------------------------------------------------
// Ported to Shefu (StarForce -> Godot/.NET). L3 entity logic.

using Godot;
using Shefu.Runtime;

namespace StarForce
{
	/// <summary>
	/// 特效类。
	/// </summary>
	public partial class Effect : Entity
	{
		private EffectData m_EffectData = null;
		private float m_ElapseSeconds = 0f;
		private bool m_Hidden = false;

		public override void OnShow(object userData)
		{
			base.OnShow(userData);

			m_EffectData = userData as EffectData;
			if (m_EffectData == null)
			{
				Log.Error("Effect data is invalid.");
				return;
			}

			// Spawn the effect at the death/hit location carried by the effect data,
			// otherwise it would appear at the world origin.
			Entity.GlobalPosition = m_EffectData.Position;

			m_ElapseSeconds = 0f;
			m_Hidden = false;

			// Replay every particle system so the effect re-triggers on each show.
			// In Unity these explosions are one-shot (playOnAwake); a pooled entity
			// that is hidden and shown again must restart its particles, otherwise
			// the burst would only ever play the first time the node was emitted.
			foreach (Node child in Entity.GetChildren())
			{
				if (child is GpuParticles3D particles)
				{
					particles.Emitting = true;
					particles.Restart();
				}
			}
		}

		public override void OnUpdate(float elapseSeconds, float realElapseSeconds)
		{
			base.OnUpdate(elapseSeconds, realElapseSeconds);

			if (m_EffectData == null)
			{
				return;
			}

			m_ElapseSeconds += elapseSeconds;

			if (!m_Hidden && m_ElapseSeconds >= m_EffectData.KeepTime)
			{
				m_Hidden = true;
				EntityComponent entityComponent = Shefu.Runtime.GameEntry.GetComponent<EntityComponent>();
				if (entityComponent.HasEntity(this.Entity.Id))
				{
					entityComponent.HideEntity(this.Entity);
				}
			}
		}
	}
}
