using System;
using System.IO;
using System.Reflection;
using System.Collections;
using System.Collections.Generic;

namespace MinerMods
{
    public abstract class Mod
    {
        public virtual void Start(object game) {}
        public virtual void PlayerCreated(object player) {}
        public virtual void CratePool(int tier, IList weapons) {}
        public virtual void AfterUpdate(object game, object time) {}
        public virtual void AfterDraw(object game, object time) {}
    }

    public static class Fields
    {
        const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic;
        static FieldInfo Find(Type type, string name, BindingFlags kind)
        {
            var field = type.GetField(name, Flags | kind);
            if (field == null) throw new MissingFieldException(type.FullName, name);
            return field;
        }
        public static T Get<T>(object obj, string name)
        {
            return (T)Find(obj.GetType(), name, BindingFlags.Instance).GetValue(obj);
        }
        public static void Set(object obj, string name, object value)
        {
            Find(obj.GetType(), name, BindingFlags.Instance).SetValue(obj, value);
        }
        internal static void Register(IList pool)
        {
            var type = pool.GetType().GetGenericArguments()[0];
            var catalog = (IList)Find(type, "allWeapons", BindingFlags.Static).GetValue(null);
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (object item in catalog) names.Add(Get<string>(item, "name"));
            foreach (object item in pool)
            {
                string name = Get<string>(item, "name");
                if (String.IsNullOrWhiteSpace(name)) throw new InvalidOperationException("Missing weapon name");
                if (names.Add(name)) catalog.Add(item);
            }
        }

        // Reading a static WeaponData struct boxes a fresh copy.
        public static object Variant(IList pool, string template, string name)
        {
            var type = pool.GetType().GetGenericArguments()[0];
            var copy = Find(type, template, BindingFlags.Static).GetValue(null);
            Set(copy, "name", name);
            return copy;
        }
    }

    public static class Host
    {
        static readonly string Root = AppDomain.CurrentDomain.BaseDirectory;
        static readonly List<Mod> Active = new List<Mod>();
        public static void Log(string message)
        {
            try { File.AppendAllText(Path.Combine(Root, "MinerMods.log"),
                DateTime.Now.ToString("s") + " " + message + Environment.NewLine); }
            catch (IOException) {} catch (UnauthorizedAccessException) {}
        }

        public static void Start(object game)
        {
            Log("MinerMods starting");
            string dir = Path.Combine(Root, "Mods");
            if (!Directory.Exists(dir)) return;
            var files = Directory.GetFiles(dir, "*.dll");
            Array.Sort(files, StringComparer.OrdinalIgnoreCase);
            foreach (var file in files)
            {
                try
                {
                    foreach (Type type in Assembly.LoadFrom(file).GetExportedTypes())
                    {
                        if (type.IsAbstract || !typeof(Mod).IsAssignableFrom(type)) continue;
                        var mod = (Mod)Activator.CreateInstance(type);
                        mod.Start(game);
                        Active.Add(mod);
                        Log("Loaded " + type.FullName);
                    }
                }
                catch (Exception e) { Log(file + " " + e); }
            }
        }

        static void Disable(Mod mod, Exception e)
        {
            Active.Remove(mod);
            Log("Disabled " + mod.GetType().FullName + " " + e);
        }

        public static void Player(object player)
        {
            foreach (var mod in Active.ToArray())
                try { mod.PlayerCreated(player); } catch (Exception e) { Disable(mod, e); }
        }
        public static void Pool(int tier, IList weapons)
        {
            if (weapons == null) return;
            foreach (var mod in Active.ToArray())
            {
                var snapshot = new ArrayList(weapons);
                try
                {
                    mod.CratePool(tier, weapons);
                    if (snapshot.Count > 0 && weapons.Count == 0)
                        throw new InvalidOperationException("Empty crate pool");
                    Fields.Register(weapons);
                }
                catch (Exception e)
                {
                    weapons.Clear();
                    foreach (var item in snapshot) weapons.Add(item);
                    Disable(mod, e);
                }
            }
        }
        // Avoid allocating delegates or snapshots on the frame path.
        public static void Tick(object game, object time)
        {
            for (int i = 0; i < Active.Count; i++)
                try { Active[i].AfterUpdate(game, time); } catch (Exception e) { Disable(Active[i--], e); }
        }
        public static void Frame(object game, object time)
        {
            for (int i = 0; i < Active.Count; i++)
                try { Active[i].AfterDraw(game, time); } catch (Exception e) { Disable(Active[i--], e); }
        }
    }
}
