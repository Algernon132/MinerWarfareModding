using System.Collections;
using MinerMods;

public sealed class ScoutAndScattergun : Mod
{
    public override void PlayerCreated(object player)
    {
        if (Fields.Get<int>(player, "index") != 0) return;
        Fields.Set(player, "player_acc_x", 4.5f);
        Fields.Set(player, "player_jump_impulse", 145f);
        Host.Log("Scout applied to player index 0");
    }

    public override void CratePool(int tier, IList weapons)
    {
        const string name = "Scatterlock";
        if (tier != 0 || weapons.Count == 0) return;
        foreach (object entry in weapons)
            if (Fields.Get<string>(entry, "name") == name) return;
        var gun = Fields.Variant(weapons, "Flintlock", name);
        Fields.Set(gun, "manyshot", 3);
        Fields.Set(gun, "accuracyDeg", 16);
        Fields.Set(gun, "rec_time", 28);
        weapons.Add(gun);
        Host.Log("Scatterlock added to first crate tier");
    }
}
