using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using TaleWorlds.Core;

namespace SmithingEssentialsAllItems.Integration
{
    /// <summary>
    /// Manual integration check against the real SmithingEssentials 3.4.0 DLL.
    /// It builds synthetic ItemObjects (the same fields the game fills from XML),
    /// calls Bowyer.IsEligible before and after applying the patch, and verifies
    /// that eligibility only widens.
    /// </summary>
    internal static class Runner
    {
        private static int _failed;

        private sealed class Case
        {
            public string Name;
            public ItemObject Item;
            public bool Before;
            public bool After;
            public bool MustBecomeEligible;
        }

        internal static int Run(string[] args)
        {
            string smithingPath = Path.Combine(
                Program.GameDir,
                @"Modules\SmithingEssentials\bin\Win64_Shipping_Client\SmithingEssentials.dll");

            if (!File.Exists(smithingPath))
            {
                Console.WriteLine("SmithingEssentials.dll not found: " + smithingPath);
                return 2;
            }

            Assembly smithing = Assembly.LoadFrom(smithingPath);
            Type bowyer = smithing.GetType("SmithingEssentials.Bowyer", true);
            MethodInfo isEligible = bowyer.GetMethod(
                "IsEligible",
                BindingFlags.Public | BindingFlags.Static,
                null,
                new[] { typeof(ItemObject) },
                null);

            if (isEligible == null)
            {
                Console.WriteLine("Bowyer.IsEligible(ItemObject) not found.");
                return 2;
            }

            List<Case> cases = BuildCases();

            Console.WriteLine("Before patch (real SmithingEssentials 3.4.0):");
            foreach (Case test in cases)
            {
                test.Before = (bool)isEligible.Invoke(null, new object[] { test.Item });
                Console.WriteLine("  " + test.Name + " -> " + test.Before);
            }

            string patchPath = Path.GetFullPath(Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                @"..\..\..\..\SmithingEssentialsAllItems\bin\Release\SmithingEssentialsAllItems.dll"));

            if (!File.Exists(patchPath))
            {
                Console.WriteLine("Patch DLL not found: " + patchPath);
                return 2;
            }

            Assembly patchAssembly = Assembly.LoadFrom(patchPath);
            Type subModule = patchAssembly.GetType("SmithingEssentialsAllItems.SubModule", true);
            object subModuleInstance = Activator.CreateInstance(subModule);
            MethodInfo onSubModuleLoad = subModule.GetMethod(
                "OnSubModuleLoad",
                BindingFlags.Instance | BindingFlags.NonPublic);

            if (onSubModuleLoad == null)
            {
                Console.WriteLine("Patch SubModule.OnSubModuleLoad not found.");
                return 2;
            }

            onSubModuleLoad.Invoke(subModuleInstance, null);

            Console.WriteLine();
            Console.WriteLine("After patch:");
            foreach (Case test in cases)
            {
                test.After = (bool)isEligible.Invoke(null, new object[] { test.Item });
                bool expected = test.Before || test.MustBecomeEligible;
                Console.WriteLine("  " + test.Name + " -> " + test.After + " (expected " + expected + ")");
            }

            Console.WriteLine();
            foreach (Case test in cases)
            {
                bool expected = test.Before || test.MustBecomeEligible;

                if (test.Before != test.After && !(test.Before == false && test.After == true))
                {
                    Console.WriteLine("FAIL  " + test.Name + " changed from " + test.Before + " to " + test.After + "; the patch must only widen eligibility.");
                    _failed++;
                    continue;
                }

                if (test.After != expected)
                {
                    Console.WriteLine("FAIL  " + test.Name + " -> expected " + expected + ", got " + test.After);
                    _failed++;
                }
            }

            CheckDiagnosticSmoke(patchAssembly);

            Console.WriteLine();
            if (_failed == 0)
            {
                Console.WriteLine("Integration check passed: the patch widened exactly the intended items and changed nothing else.");
                return 0;
            }

            Console.WriteLine(_failed + " integration check(s) failed.");
            return 1;
        }

        private static void CheckDiagnosticSmoke(Assembly patchAssembly)
        {
            Console.WriteLine();
            Console.WriteLine("Diagnostic postfix smoke test (must not throw):");
            try
            {
                Type diagType = patchAssembly.GetType("SmithingEssentialsAllItems.SmeltListDiagnosticPatch", true);
                MethodInfo postfix = diagType.GetMethod(
                    "SmeltListPostfix",
                    BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

                if (postfix == null)
                {
                    Console.WriteLine("FAIL  SmeltListPostfix not found.");
                    _failed++;
                    return;
                }

                postfix.Invoke(null, new object[] { null });
                Console.WriteLine("  null instance -> ok (no throw)");

                postfix.Invoke(null, new object[] { new object() });
                Console.WriteLine("  fake VM instance -> ok (no throw)");
            }
            catch (Exception ex)
            {
                Console.WriteLine("FAIL  diagnostic postfix threw " + ex.GetType().Name + ": " + ex.Message);
                _failed++;
            }
        }

        private static List<Case> BuildCases()
        {
            return new List<Case>
            {
                MakeCase("range_arrows (115)", "range_arrows", ItemObject.ItemTypeEnum.Arrows, WeaponClass.Arrow, 115, true, mustBecomeEligible: true),
                MakeCase("steppe_arrows (100)", "steppe_arrows", ItemObject.ItemTypeEnum.Arrows, WeaponClass.Arrow, 100, true),
                MakeCase("blunt_arrows", "blunt_arrows", ItemObject.ItemTypeEnum.Arrows, WeaponClass.Arrow, 100, true, mustBecomeEligible: true),
                MakeCase("high damage bolt (150)", "test_bolt_150", ItemObject.ItemTypeEnum.Bolts, WeaponClass.Bolt, 150, true, mustBecomeEligible: true),
                MakeCase("tournament_arrows", "tournament_arrows", ItemObject.ItemTypeEnum.Arrows, WeaponClass.Arrow, 100, true),
                MakeCase("ballista_projectile", "ballista_projectile", ItemObject.ItemTypeEnum.Arrows, WeaponClass.Arrow, 130, false),
                MakeCase("fire_arrows", "fire_arrows", ItemObject.ItemTypeEnum.Arrows, WeaponClass.Arrow, 20, false),
                MakeCase("stealth_bow", "stealth_bow", ItemObject.ItemTypeEnum.Bow, WeaponClass.Bow, 0, false),
                MakeCase("training_bow", "training_bow", ItemObject.ItemTypeEnum.Bow, WeaponClass.Bow, 0, false),
                MakeCase("crossbow_f", "crossbow_f", ItemObject.ItemTypeEnum.Crossbow, WeaponClass.Crossbow, 0, true),
                MakeCase("hunting_bow", "hunting_bow", ItemObject.ItemTypeEnum.Bow, WeaponClass.Bow, 0, true),
                MakeCase("mp_arrows", "mp_arrows", ItemObject.ItemTypeEnum.Arrows, WeaponClass.Arrow, 100, true),
                MakeCase("unique_bow", "unique_bow", ItemObject.ItemTypeEnum.Bow, WeaponClass.Bow, 0, true, unique: true),
                MakeCase("crafted_by_player", "crafted_by_player", ItemObject.ItemTypeEnum.Bow, WeaponClass.Bow, 0, true, craftedByPlayer: true)
            };
        }

        private static Case MakeCase(
            string name,
            string id,
            ItemObject.ItemTypeEnum type,
            WeaponClass weaponClass,
            int damage,
            bool merchandise,
            bool unique = false,
            bool craftedByPlayer = false,
            bool multiplayer = false,
            bool mustBecomeEligible = false)
        {
            ItemObject item = new ItemObject(id);
            SetField(item, "Type", type);
            SetField(item, "<NotMerchandise>k__BackingField", !merchandise);
            SetField(item, "<IsUniqueItem>k__BackingField", unique);
            SetField(item, "<IsCraftedByPlayer>k__BackingField", craftedByPlayer);
            SetField(item, "<MultiplayerItem>k__BackingField", multiplayer);

            WeaponComponent component = new WeaponComponent(item);
            SetField(item, "<ItemComponent>k__BackingField", component);

            WeaponComponentData data = new WeaponComponentData(item, weaponClass, WeaponFlags.Consumable);
            SetField(data, "<ThrustDamage>k__BackingField", damage);
            component.AddWeapon(data, null);

            return new Case
            {
                Name = name,
                Item = item,
                MustBecomeEligible = mustBecomeEligible
            };
        }

        private static void SetField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(
                name,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

            if (field == null)
            {
                throw new MissingFieldException(target.GetType().FullName, name);
            }

            field.SetValue(target, value);
        }
    }
}
