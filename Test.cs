using System;
using System.Collections.Generic;
using MinerMods;

class Test
{
    class Player
    {
        public int index;
        public float player_acc_x = 3, player_jump_impulse = 120;
    }
    struct Weapon
    {
        public string name;
        public int manyshot, accuracyDeg, rec_time;
        public static Weapon Flintlock = new Weapon { name = "Base", manyshot = 1, accuracyDeg = 5, rec_time = 15 };
        public static List<Weapon> allWeapons = new List<Weapon> { Flintlock };
    }
    static void Main()
    {
        Host.Start(null);
        var scout = new Player { index = 0 };
        var other = new Player { index = 1 };
        Host.Player(scout);
        Host.Player(other);
        if (scout.player_acc_x != 4.5f || scout.player_jump_impulse != 145 || other.player_acc_x != 3)
            throw new Exception("Class assignment");
        var pool = new List<Weapon> { Weapon.Flintlock };
        Host.Pool(1, pool);
        if (pool.Count != 1) throw new Exception("Wrong tier");
        Host.Pool(0, pool);
        Host.Pool(0, pool);
        pool.RemoveAt(1);
        Host.Pool(0, pool);
        var catalog = Weapon.allWeapons;
        if (pool.Count != 2 || catalog.Count != 2 || catalog[1].name != "Scatterlock" ||
            catalog[1].manyshot != 3 || pool[1].rec_time != 28 || Weapon.Flintlock.manyshot != 1)
            throw new Exception("Crate registration");
        Console.WriteLine("Sample mod tests passed");
    }
}
