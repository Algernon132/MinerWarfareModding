using System;
using System.Collections;
using System.Reflection;
using MinerMods;

public sealed class ClassArmory : Mod
{
    const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    readonly Random random = new Random();
    Delegate pickup;
    Type player;
    IList catalog;
    object[] guns;
    int[] classes;
    bool failed;

    public override void Start(object game)
    {
        var a = game.GetType().Assembly;
        player = a.GetType("FarseerPhysics.Player", true);
        var field = a.GetType("FarseerPhysics.Globals", true).GetField("collect_crate", Static);
        var data = a.GetType("FarseerPhysics.WeaponData", true);
        // Defer access to game statics until the first update.
        install = delegate {
            classes = (int[])AppDomain.CurrentDomain.GetData("MW.Classes");
            if (classes == null) { Host.Log("ClassArmory needs MinerClasses"); return; }
            catalog = (IList)data.GetField("allWeapons", Static).GetValue(null);
            if (catalog == null) catalog = (IList)Activator.CreateInstance(data.GetField("allWeapons",Static).FieldType);
            guns = new object[] {
                Gun("Mini", "Iron Rain", 5, 8, 10, 48, 72),
                Gun("BoomStick", "Quarry Breaker", 15, 11, 38, 12, 54),
                Gun("GlockParty", "Quickstep", 2, 4, 7, 36, 82),
                Gun("Spread", "Dust Devil", 6, 16, 14, 24, 64),
                Gun("Gauss", "Longshot", 1, 0, 46, 6, 125),
                Gun("Assault", "Twin Sight", 2, 1, 19, 22, 105),
                Gun("Photon", "Sunbeam", 2, 2, 16, 24, 100),
                Gun("Mirrow", "Chapel Bell", 4, 8, 24, 18, 65)
            };
            pickup = (Delegate)field.GetValue(null);
            if (pickup == null) throw new InvalidOperationException("Missing crate handler");
            field.SetValue(null, Delegate.CreateDelegate(field.FieldType, this, GetType().GetMethod("Collect")));
            catalogField = data.GetField("allWeapons", Static);
            AppDomain.CurrentDomain.SetData("MW.Armory", true);
            Host.Log("ClassArmory ready: eight weapons");
        };
    }
    FieldInfo catalogField;
    Action install;
    public override void AfterUpdate(object game, object time)
    {
        if (install != null) { install(); install = null; }
    }
    object Gun(string template, string name, int shots, int spread, int delay, int capacity, float speed)
    {
        var gun = Fields.Variant(catalog, template, name);
        Fields.Set(gun, "manyshot", shots);
        Fields.Set(gun, "accuracyDeg", spread);
        Fields.Set(gun, "rec_time", delay);
        Fields.Set(gun, "clipCapacity", capacity);
        Fields.Set(gun, "exitSpeed", speed);
        return gun;
    }
    static object User(object fixture)
    {
        var body = fixture.GetType().GetProperty("Body").GetValue(fixture, null);
        return body.GetType().GetProperty("UserData").GetValue(body, null);
    }
    public bool Collect(object crate, object other, object contact)
    {
        int index = -1;
        object saved = null;
        IList list = null;
        try
        {
            if (!failed && player.IsInstanceOfType(User(other)))
            {
                int slot = Fields.Get<int>(User(other), "index");
                int id = Fields.Get<int[]>(User(crate), "props")[1];
                list = (IList)catalogField.GetValue(null);
                object original = list[id];
                if (Fields.Get<string>(original, "name") != "Gold")
                {
                    saved = original;
                    list[id] = guns[classes[slot] * 2 + random.Next(2)];
                    index = id;
                }
            }
        }
        catch (Exception e)
        {
            failed = true;
            AppDomain.CurrentDomain.SetData("MW.Armory", false);
            Host.Log("Armory disabled: " + e);
        }
        // Vanilla code handles UI, weapon disposal, score and event removal.
        try { return (bool)pickup.DynamicInvoke(crate, other, contact); }
        finally { if (index >= 0) list[index] = saved; }
    }
}
