namespace Flower.Data
{
    /// <summary>
    /// 玩家运行时状态（能量、基地血量等），非数据表驱动。
    /// </summary>
    public sealed class DataPlayer : DataBase
    {
        public int HP { get; set; }
        public int MaxHP { get; set; }
        public int Energy { get; set; }

        protected override void OnInit()
        {
            MaxHP = 10;
            HP = MaxHP;
            Energy = 0;
        }

        public void Reset(int maxHp, int energy)
        {
            MaxHP = maxHp;
            HP = maxHp;
            Energy = energy;
        }
    }
}
