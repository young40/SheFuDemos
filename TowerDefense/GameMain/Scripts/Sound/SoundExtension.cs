using Godot;
using Shefu;
using Shefu.DataTable;
using Shefu.Runtime;
using Shefu.Sound;

namespace Flower
{
    /// <summary>
    /// 声音扩展：按 EnumSound / 数据表播放音乐与音效。
    /// </summary>
    public static class SoundExtension
    {
        private const float FadeVolumeDuration = 1f;
        private static int? s_MusicSerialId = null;

        public static int? PlayMusic(this SoundComponent soundComponent, int musicId, object userData = null)
        {
            soundComponent.StopMusic();

            Data.SoundData soundData = GameEntry.Data.GetData<Data.DataSound>().GetSoundData(musicId);
            if (soundData == null)
            {
                Log.Warning("Can not load music '{0}' from data table.", musicId.ToString());
                return null;
            }

            PlaySoundParams playSoundParams = PlaySoundParams.Create();
            playSoundParams.Priority = soundData.SoundPlayParamData?.Priority ?? 64;
            playSoundParams.Loop = true;
            playSoundParams.VolumeInSoundGroup = soundData.SoundPlayParamData?.Volume ?? 1f;
            playSoundParams.FadeInSeconds = FadeVolumeDuration;

            string assetName = soundData.AssetPath;
            if (!assetName.StartsWith("res://") && !assetName.StartsWith("user://"))
            {
                assetName = "res://" + assetName;
            }

            string groupName = soundData.SoundGroupData.Name;
            EnsureSoundGroup(soundComponent, groupName, soundData);

            try
            {
                s_MusicSerialId = soundComponent.PlaySound(assetName, groupName, Constant.AssetPriority.MusicAsset, playSoundParams, userData);
            }
            catch (System.Exception exception)
            {
                Log.Warning("PlayMusic skipped: {0}", exception.Message);
                s_MusicSerialId = null;
            }

            return s_MusicSerialId;
        }

        public static int? PlayMusic(this SoundComponent soundComponent, EnumSound soundId, object userData = null)
        {
            return soundComponent.PlayMusic((int)soundId, userData);
        }

        public static void StopMusic(this SoundComponent soundComponent)
        {
            if (!s_MusicSerialId.HasValue)
            {
                return;
            }

            soundComponent.StopSound(s_MusicSerialId.Value, FadeVolumeDuration);
            s_MusicSerialId = null;
        }

        public static int? PlaySound(this SoundComponent soundComponent, int soundId, Godot.Node bindingEntity = null, object userData = null)
        {
            Data.SoundData soundData = GameEntry.Data.GetData<Data.DataSound>().GetSoundData(soundId);
            if (soundData == null)
            {
                Log.Warning("Can not load sound '{0}' from data table.", soundId.ToString());
                return null;
            }

            string assetName = soundData.AssetPath;
            if (!assetName.StartsWith("res://") && !assetName.StartsWith("user://"))
            {
                assetName = "res://" + assetName;
            }

            string groupName = soundData.SoundGroupData.Name;
            EnsureSoundGroup(soundComponent, groupName, soundData);

            PlaySoundParams playSoundParams = PlaySoundParams.Create();
            if (soundData.SoundPlayParamData != null)
            {
                playSoundParams.Priority = soundData.SoundPlayParamData.Priority;
                playSoundParams.Loop = soundData.SoundPlayParamData.Loop;
                playSoundParams.VolumeInSoundGroup = soundData.SoundPlayParamData.Volume;
            }

            try
            {
                return soundComponent.PlaySound(assetName, groupName, Constant.AssetPriority.SoundAsset, playSoundParams, userData);
            }
            catch (System.Exception exception)
            {
                Log.Warning("PlaySound skipped: {0}", exception.Message);
                return null;
            }
        }

        public static int? PlaySound(this SoundComponent soundComponent, EnumSound soundId, Godot.Node bindingEntity = null, object userData = null)
        {
            return soundComponent.PlaySound((int)soundId, bindingEntity, userData);
        }

        private static void EnsureSoundGroup(SoundComponent soundComponent, string groupName, Data.SoundData soundData)
        {
            if (soundComponent.HasSoundGroup(groupName))
            {
                return;
            }

            SoundGroupHelper helper = new SoundGroupHelper();
            helper.Name = groupName;
            bool avoid = soundData.SoundGroupData.AvoidBeingReplacedBySamePriority;
            bool mute = soundData.SoundGroupData.Mute;
            float volume = soundData.SoundGroupData.Volume;
            int agents = soundData.SoundGroupData.SoundAgentCount;
            soundComponent.AddSoundGroup(groupName, avoid, mute, volume, agents, helper);
        }
    }
}
