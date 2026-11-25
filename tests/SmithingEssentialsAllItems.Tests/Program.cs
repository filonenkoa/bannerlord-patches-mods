using System;
using System.Collections.Generic;

namespace SmithingEssentialsAllItems.Tests
{
    internal static class Program
    {
        private static int _failed;

        private static void Check(string name, bool expected, RangedItemFacts facts)
        {
            bool actual;
            try
            {
                actual = EligibilityRules.ShouldInclude(facts);
            }
            catch (Exception ex)
            {
                Console.WriteLine("FAIL  " + name + " threw " + ex.GetType().Name + ": " + ex.Message);
                _failed++;
                return;
            }

            if (actual == expected)
            {
                Console.WriteLine("ok    " + name + " -> " + actual);
                return;
            }

            Console.WriteLine("FAIL  " + name + " -> expected " + expected + ", got " + actual);
            _failed++;
        }

        private static void CheckBefore(string name, bool expected, RangedItemFacts facts)
        {
            bool actual;
            try
            {
                actual = EligibilityRules.WasEligibleBefore(facts);
            }
            catch (Exception ex)
            {
                Console.WriteLine("FAIL  before/" + name + " threw " + ex.GetType().Name + ": " + ex.Message);
                _failed++;
                return;
            }

            if (actual == expected)
            {
                Console.WriteLine("ok    before/" + name + " -> " + actual);
                return;
            }

            Console.WriteLine("FAIL  before/" + name + " -> expected " + expected + ", got " + actual);
            _failed++;
        }

        private static RangedItemFacts Ammo(string id, RangedItemKind kind, RangedWeaponClass weaponClass, int damage, bool merchandise = true)
        {
            return new RangedItemFacts
            {
                Id = id,
                Kind = kind,
                WeaponClass = weaponClass,
                NotMerchandise = !merchandise,
                ThrustDamage = damage
            };
        }

        private static RangedItemFacts Weapon(string id, RangedItemKind kind, RangedWeaponClass weaponClass, bool merchandise = true)
        {
            return new RangedItemFacts
            {
                Id = id,
                Kind = kind,
                WeaponClass = weaponClass,
                NotMerchandise = !merchandise
            };
        }

        private static int Main()
        {
            Console.WriteLine("RBM arrows/bolts that the old >100 damage cap rejected:");
            Check("range_arrows (115)", true, Ammo("range_arrows", RangedItemKind.Arrows, RangedWeaponClass.Arrow, 115));
            Check("steppe_arrows (100)", true, Ammo("steppe_arrows", RangedItemKind.Arrows, RangedWeaponClass.Arrow, 100));
            Check("heavy_steppe_arrows (100)", true, Ammo("heavy_steppe_arrows", RangedItemKind.Arrows, RangedWeaponClass.Arrow, 100));
            Check("vlandic_arrows (100)", true, Ammo("vlandic_arrows", RangedItemKind.Arrows, RangedWeaponClass.Arrow, 100));
            Check("piercing_arrows (100)", true, Ammo("piercing_arrows", RangedItemKind.Arrows, RangedWeaponClass.Arrow, 100));
            Check("bodkin_arrows_c (100)", true, Ammo("bodkin_arrows_c", RangedItemKind.Arrows, RangedWeaponClass.Arrow, 100));
            Check("bolt_e (100)", true, Ammo("bolt_e", RangedItemKind.Bolts, RangedWeaponClass.Bolt, 100));
            Check("high damage bolt (150)", true, Ammo("test_bolt_150", RangedItemKind.Bolts, RangedWeaponClass.Bolt, 150));

            Console.WriteLine();
            Console.WriteLine("RBM blunt arrows were rejected by the old name filter:");
            Check("blunt_arrows", true, Ammo("blunt_arrows", RangedItemKind.Arrows, RangedWeaponClass.Arrow, 100));
            Check("GRE_blunt_arrows", true, Ammo("GRE_blunt_arrows", RangedItemKind.Arrows, RangedWeaponClass.Arrow, 100));

            Console.WriteLine();
            Console.WriteLine("Ordinary bows/crossbows must keep working:");
            Check("hunting_bow", true, Weapon("hunting_bow", RangedItemKind.Bow, RangedWeaponClass.Bow));
            Check("crossbow_f", true, Weapon("crossbow_f", RangedItemKind.Crossbow, RangedWeaponClass.Crossbow));
            Check("RBM bow", true, Weapon("long_bow", RangedItemKind.Bow, RangedWeaponClass.Bow));

            Console.WriteLine();
            Console.WriteLine("Special, non-merchandise and multiplayer items stay out:");
            Check("tournament_arrows", false, Ammo("tournament_arrows", RangedItemKind.Arrows, RangedWeaponClass.Arrow, 100));
            Check("GRE_tournament_bolts", false, Ammo("GRE_tournament_bolts", RangedItemKind.Bolts, RangedWeaponClass.Bolt, 100));
            Check("practice_arrows", false, Ammo("practice_arrows", RangedItemKind.Arrows, RangedWeaponClass.Arrow, 20));
            Check("training_arrows", false, Ammo("training_arrows", RangedItemKind.Arrows, RangedWeaponClass.Arrow, 20));
            Check("ballista_projectile", false, Ammo("ballista_projectile", RangedItemKind.Arrows, RangedWeaponClass.Arrow, 130, merchandise: false));
            Check("boulder_arrow", false, Ammo("boulder_arrow", RangedItemKind.Arrows, RangedWeaponClass.Arrow, 130));
            Check("fire_arrows", false, Ammo("fire_arrows", RangedItemKind.Arrows, RangedWeaponClass.Arrow, 20, merchandise: false));
            Check("burning_arrows", false, Ammo("burning_arrows", RangedItemKind.Arrows, RangedWeaponClass.Arrow, 150, merchandise: false));
            Check("calradian_fire_RBM", false, Ammo("calradian_fire_RBM", RangedItemKind.Bolts, RangedWeaponClass.Bolt, 1500, merchandise: false));
            Check("stealth_bow", false, Weapon("stealth_bow", RangedItemKind.Bow, RangedWeaponClass.Bow, merchandise: false));
            Check("training_bow", false, Weapon("training_bow", RangedItemKind.Bow, RangedWeaponClass.Bow, merchandise: false));
            Check("Flamethrower_RBM", false, Weapon("Flamethrower_RBM", RangedItemKind.Crossbow, RangedWeaponClass.Crossbow, merchandise: false));
            Check("mp_arrows", false, Ammo("mp_arrows", RangedItemKind.Arrows, RangedWeaponClass.Arrow, 100));
            Check("multiplayer_bow", false, new RangedItemFacts { Id = "multiplayer_bow", Kind = RangedItemKind.Bow, WeaponClass = RangedWeaponClass.Bow, IsMultiplayer = true });
            Check("unique_bow", false, new RangedItemFacts { Id = "unique_bow", Kind = RangedItemKind.Bow, WeaponClass = RangedWeaponClass.Bow, IsUnique = true });
            Check("crafted_weapon", false, new RangedItemFacts { Id = "crafted_weapon", Kind = RangedItemKind.Bow, WeaponClass = RangedWeaponClass.Bow, IsCraftedWeapon = true });
            Check("crafted_by_player", false, new RangedItemFacts { Id = "crafted_by_player", Kind = RangedItemKind.Bow, WeaponClass = RangedWeaponClass.Bow, IsCraftedByPlayer = true });

            Console.WriteLine();
            Console.WriteLine("Structural guards:");
            Check("null item", false, null);
            Check("empty id", false, new RangedItemFacts { Id = "", Kind = RangedItemKind.Arrows, WeaponClass = RangedWeaponClass.Arrow });
            Check("wrong kind", false, new RangedItemFacts { Id = "sword", Kind = RangedItemKind.Other, WeaponClass = RangedWeaponClass.Arrow });
            Check("arrow type with siege class", false, new RangedItemFacts { Id = "siege_arrow", Kind = RangedItemKind.Arrows, WeaponClass = RangedWeaponClass.Other });
            Check("bow type with crossbow class", false, new RangedItemFacts { Id = "mismatch", Kind = RangedItemKind.Bow, WeaponClass = RangedWeaponClass.Crossbow });

            Console.WriteLine();
            Console.WriteLine("Logging baseline (what the original method accepted):");
            CheckBefore("range_arrows (115)", false, Ammo("range_arrows", RangedItemKind.Arrows, RangedWeaponClass.Arrow, 115));
            CheckBefore("steppe_arrows (100)", true, Ammo("steppe_arrows", RangedItemKind.Arrows, RangedWeaponClass.Arrow, 100));
            CheckBefore("blunt_arrows", false, Ammo("blunt_arrows", RangedItemKind.Arrows, RangedWeaponClass.Arrow, 100));
            CheckBefore("tournament_arrows", false, Ammo("tournament_arrows", RangedItemKind.Arrows, RangedWeaponClass.Arrow, 100));
            CheckBefore("hunting_bow", true, Weapon("hunting_bow", RangedItemKind.Bow, RangedWeaponClass.Bow));
            CheckBefore("stealth_bow", false, Weapon("stealth_bow", RangedItemKind.Bow, RangedWeaponClass.Bow, merchandise: false));

            Console.WriteLine();
            if (_failed == 0)
            {
                Console.WriteLine("All eligibility tests passed.");
                return 0;
            }

            Console.WriteLine(_failed + " eligibility test(s) failed.");
            return 1;
        }
    }
}
