//------------------------------------------------------------
// Shefu L3 demo. Port of StarForce's SoundExtension.
// Extension methods on the L2 SoundComponent that resolve a music/sound/UI-sound
// id through the data tables (DRMusic / DRSound / DRUISound) and play it via the
// GF sound manager. Faithful to upstream: the L2 audio-agent layer
// (SoundAgentHelper spawning AudioStreamPlayer nodes) is now instantiated by
// SoundComponent.AddSoundGroup, so PlayMusic/PlaySound/PlayUISound resolve a real
// agent and produce audio instead of logging 'Sound group has no sound agent'.
//------------------------------------------------------------

using Godot;
using Shefu;
using Shefu.DataTable;
using Shefu.Runtime;
using Shefu.Sound;

namespace StarForce
{
    /// <summary>
    /// 声音扩展。
    /// </summary>
    public static class SoundExtension
    {
        private const float FadeVolumeDuration = 1f;
        private static int? s_MusicSerialId = null;

        /// <summary>
        /// 播放背景音乐。
        /// </summary>
        public static int? PlayMusic(this SoundComponent soundComponent, int musicId, object userData = null)
        {
            soundComponent.StopMusic();

            IDataTable<DRMusic> dtMusic = Shefu.Runtime.GameEntry.GetComponent<DataTableComponent>().GetDataTable<DRMusic>();
            DRMusic drMusic = dtMusic.GetDataRow(musicId);
            if (drMusic == null)
            {
                Log.Warning("Can not load music '{0}' from data table.", musicId.ToString());
                return null;
            }

            PlaySoundParams playSoundParams = PlaySoundParams.Create();
            playSoundParams.Priority = 64;
            playSoundParams.Loop = true;
            playSoundParams.VolumeInSoundGroup = 1f;
            playSoundParams.FadeInSeconds = FadeVolumeDuration;
            playSoundParams.SpatialBlend = 0f;
            try
            {
                s_MusicSerialId = soundComponent.PlaySound(AssetUtility.GetMusicAsset(drMusic.AssetName), "Music", Constant.AssetPriority.MusicAsset, playSoundParams, userData);
            }
            catch (GameFrameworkException exception)
            {
                Log.Warning("PlayMusic skipped: {0}", exception.Message);
                s_MusicSerialId = null;
            }

            return s_MusicSerialId;
        }

        /// <summary>
        /// 停止背景音乐。
        /// </summary>
        public static void StopMusic(this SoundComponent soundComponent)
        {
            if (!s_MusicSerialId.HasValue)
            {
                return;
            }

            soundComponent.StopSound(s_MusicSerialId.Value, FadeVolumeDuration);
            s_MusicSerialId = null;
        }

        /// <summary>
        /// 播放音效。
        /// </summary>
        public static int? PlaySound(this SoundComponent soundComponent, int soundId, Node bindingEntity = null, object userData = null)
        {
            IDataTable<DRSound> dtSound = Shefu.Runtime.GameEntry.GetComponent<DataTableComponent>().GetDataTable<DRSound>();
            DRSound drSound = dtSound.GetDataRow(soundId);
            if (drSound == null)
            {
                Log.Warning("Can not load sound '{0}' from data table.", soundId.ToString());
                return null;
            }

            PlaySoundParams playSoundParams = PlaySoundParams.Create();
            playSoundParams.Priority = drSound.Priority;
            playSoundParams.Loop = drSound.Loop;
            playSoundParams.VolumeInSoundGroup = drSound.Volume;
            playSoundParams.SpatialBlend = drSound.SpatialBlend;
            try
            {
                return soundComponent.PlaySound(AssetUtility.GetSoundAsset(drSound.AssetName), "Sound", Constant.AssetPriority.SoundAsset, playSoundParams, userData);
            }
            catch (GameFrameworkException exception)
            {
                Log.Warning("PlaySound skipped (audio agent layer not ready): {0}", exception.Message);
                return null;
            }
        }

        /// <summary>
        /// 播放界面音效。
        /// </summary>
        public static int? PlayUISound(this SoundComponent soundComponent, int uiSoundId, object userData = null)
        {
            IDataTable<DRUISound> dtUISound = Shefu.Runtime.GameEntry.GetComponent<DataTableComponent>().GetDataTable<DRUISound>();
            DRUISound drUISound = dtUISound.GetDataRow(uiSoundId);
            if (drUISound == null)
            {
                Log.Warning("Can not load UI sound '{0}' from data table.", uiSoundId.ToString());
                return null;
            }

            PlaySoundParams playSoundParams = PlaySoundParams.Create();
            playSoundParams.Priority = drUISound.Priority;
            playSoundParams.Loop = false;
            playSoundParams.VolumeInSoundGroup = drUISound.Volume;
            playSoundParams.SpatialBlend = 0f;
            try
            {
                return soundComponent.PlaySound(AssetUtility.GetUISoundAsset(drUISound.AssetName), "UISound", Constant.AssetPriority.UISoundAsset, playSoundParams, userData);
            }
            catch (GameFrameworkException exception)
            {
                Log.Warning("PlayUISound skipped (audio agent layer not ready): {0}", exception.Message);
                return null;
            }
        }
    }
}
