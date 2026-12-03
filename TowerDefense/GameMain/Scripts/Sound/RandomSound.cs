using Godot;

namespace Flower
{
    /// <summary>
    /// 按权重随机挑选一枚音效（移植自 Unity RandomSound）。
    /// </summary>
    public partial class RandomSound : Node
    {
        [Export] public int[] Sounds { get; set; } = System.Array.Empty<int>();
        [Export] public int[] Weights { get; set; } = System.Array.Empty<int>();

        public void Configure(System.Collections.Generic.IEnumerable<EnumSound> sounds)
        {
            System.Collections.Generic.List<int> list = new System.Collections.Generic.List<int>();
            if (sounds != null)
            {
                foreach (EnumSound sound in sounds)
                {
                    if (sound != EnumSound.None)
                    {
                        list.Add((int)sound);
                    }
                }
            }

            Sounds = list.ToArray();
            Weights = new int[Sounds.Length];
            for (int i = 0; i < Weights.Length; i++)
            {
                Weights[i] = 1;
            }
        }

        public EnumSound GetRandomSound()
        {
            if (Sounds == null || Sounds.Length == 0)
            {
                return EnumSound.None;
            }

            int totalWeight = 0;
            for (int i = 0; i < Sounds.Length; i++)
            {
                totalWeight += GetWeight(i);
            }

            if (totalWeight <= 0)
            {
                return (EnumSound)Sounds[0];
            }

            float random = GD.Randf() * totalWeight;
            int sum = 0;
            for (int i = 0; i < Sounds.Length; i++)
            {
                sum += GetWeight(i);
                if (sum > random)
                {
                    return (EnumSound)Sounds[i];
                }
            }

            return (EnumSound)Sounds[Sounds.Length - 1];
        }

        private int GetWeight(int index)
        {
            if (Weights != null && index < Weights.Length && Weights[index] > 0)
            {
                return Weights[index];
            }

            return 1;
        }
    }
}
