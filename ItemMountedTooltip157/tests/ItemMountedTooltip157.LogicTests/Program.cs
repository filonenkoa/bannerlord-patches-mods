using System;
using System.Collections.Generic;

namespace ItemMountedTooltip157
{
    internal static class Program
    {
        private static int _failures;

        internal static int Main()
        {
            Run("pike and bracing are foot only with pike reason", TestPikeFootOnly);
            Run("long bow is foot only", TestLongBowFootOnly);
            Run("regular bow is mounted but needs a free left hand", TestBowMountedNoShield);
            Run("one-handed shield weapon is mounted with shield allowed", TestOneHandedShieldMounted);
            Run("two-handed weapon is mounted without shield", TestTwoHandedMountedNoShield);
            Run("couched lance is mounted only", TestCouchMountedOnly);
            Run("pike plus bow is mounted", TestPikePlusBowMounted);
            Run("pike plus one-handed shield allows a shield when mounted", TestPikePlusShieldMounted);
            Run("pike reason wins over bracing", TestPikeReasonPriority);
            Run("empty usage list produces no line", TestEmptyUsageList);
            Run("composes a plain mounted line", TestComposeMounted);
            Run("composes a mounted line without shield", TestComposeMountedNoShield);
            Run("composes a foot-only pike line with reason", TestComposeFootOnlyPike);
            Run("composes a foot-only line without a known reason", TestComposeFootOnlyUnknown);
            Run("composes a mounted-only couch line", TestComposeMountedOnly);

            Console.WriteLine(_failures == 0 ? "ALL PASS" : _failures + " FAILURE(S)");
            return _failures == 0 ? 0 : 1;
        }

        private static void Run(string name, Action test)
        {
            try
            {
                test();
                Console.WriteLine("PASS: " + name);
            }
            catch (Exception ex)
            {
                _failures++;
                Console.WriteLine("FAIL: " + name + " -> " + ex.Message);
            }
        }

        private static void TestPikeFootOnly()
        {
            MountedUseResult result = MountedUsageEvaluator.Evaluate(new[]
            {
                Usage("polearm_bracing", requiresNoMount: true, requiresNoShield: true),
                Usage("polearm_pike", requiresNoMount: true, requiresNoShield: true)
            });

            AssertEqual(MountedUseKind.FootOnly, result.Kind, "kind");
            AssertEqual("polearm_pike", result.ReasonSetId, "reason");
            Assert(result.RequiresNoShield, "pike requires a free left hand");
        }

        private static void TestLongBowFootOnly()
        {
            MountedUseResult result = MountedUsageEvaluator.Evaluate(new[]
            {
                Usage("long_bow", requiresNoMount: true, requiresNoShield: true)
            });

            AssertEqual(MountedUseKind.FootOnly, result.Kind, "kind");
            AssertEqual("long_bow", result.ReasonSetId, "reason");
            Assert(result.RequiresNoShield, "long bow requires a free left hand");
        }

        private static void TestBowMountedNoShield()
        {
            MountedUseResult result = MountedUsageEvaluator.Evaluate(new[]
            {
                Usage("bow", requiresNoShield: true)
            });

            AssertEqual(MountedUseKind.Both, result.Kind, "kind");
            Assert(result.RequiresNoShield, "bow requires a free left hand");
        }

        private static void TestOneHandedShieldMounted()
        {
            MountedUseResult result = MountedUsageEvaluator.Evaluate(new[]
            {
                Usage("onehanded_block_shield_swing_thrust")
            });

            AssertEqual(MountedUseKind.Both, result.Kind, "kind");
            Assert(!result.RequiresNoShield, "one-handed weapon can be used with a shield");
        }

        private static void TestTwoHandedMountedNoShield()
        {
            MountedUseResult result = MountedUsageEvaluator.Evaluate(new[]
            {
                Usage("twohanded_block_swing_thrust", requiresNoShield: true)
            });

            AssertEqual(MountedUseKind.Both, result.Kind, "kind");
            Assert(result.RequiresNoShield, "two-handed weapon needs a free left hand");
        }

        private static void TestCouchMountedOnly()
        {
            MountedUseResult result = MountedUsageEvaluator.Evaluate(new[]
            {
                Usage("polearm_couch", requiresMount: true)
            });

            AssertEqual(MountedUseKind.MountedOnly, result.Kind, "kind");
            AssertEqual("polearm_couch", result.ReasonSetId, "reason");
            Assert(!result.RequiresNoShield, "couched lance does not require a free left hand");
        }

        private static void TestPikePlusBowMounted()
        {
            MountedUseResult result = MountedUsageEvaluator.Evaluate(new[]
            {
                Usage("polearm_pike", requiresNoMount: true, requiresNoShield: true),
                Usage("bow", requiresNoShield: true)
            });

            AssertEqual(MountedUseKind.Both, result.Kind, "kind");
            Assert(result.RequiresNoShield, "bow requires a free left hand");
        }

        private static void TestPikePlusShieldMounted()
        {
            MountedUseResult result = MountedUsageEvaluator.Evaluate(new[]
            {
                Usage("polearm_pike", requiresNoMount: true, requiresNoShield: true),
                Usage("onehanded_block_shield_swing_thrust")
            });

            AssertEqual(MountedUseKind.Both, result.Kind, "kind");
            Assert(!result.RequiresNoShield, "mounted one-handed usage allows a shield");
        }

        private static void TestPikeReasonPriority()
        {
            MountedUseResult result = MountedUsageEvaluator.Evaluate(new[]
            {
                Usage("polearm_bracing", requiresNoMount: true, requiresNoShield: true),
                Usage("polearm_pike", requiresNoMount: true, requiresNoShield: true)
            });

            AssertEqual("polearm_pike", result.ReasonSetId, "pike wins over bracing");
        }

        private static void TestEmptyUsageList()
        {
            MountedUseResult result = MountedUsageEvaluator.Evaluate(new ItemUsageInfo[0]);
            AssertEqual(MountedUseKind.None, result.Kind, "kind");
        }

        private static void TestComposeMounted()
        {
            string value = MountedTooltipComposer.Compose(
                new MountedUseResult(MountedUseKind.Both, null, false),
                new FakeLabels());

            AssertEqual("YES", value, "value");
        }

        private static void TestComposeMountedNoShield()
        {
            string value = MountedTooltipComposer.Compose(
                new MountedUseResult(MountedUseKind.Both, null, true),
                new FakeLabels());

            AssertEqual("YES (NOSHIELD)", value, "value");
        }

        private static void TestComposeFootOnlyPike()
        {
            string value = MountedTooltipComposer.Compose(
                new MountedUseResult(MountedUseKind.FootOnly, "polearm_pike", true),
                new FakeLabels());

            AssertEqual("NO \u2014 PIKE (FOOT, NOSHIELD)", value, "value");
        }

        private static void TestComposeFootOnlyUnknown()
        {
            string value = MountedTooltipComposer.Compose(
                new MountedUseResult(MountedUseKind.FootOnly, "unknown_set", true),
                new FakeLabels());

            AssertEqual("NO (FOOT, NOSHIELD)", value, "value");
        }

        private static void TestComposeMountedOnly()
        {
            string value = MountedTooltipComposer.Compose(
                new MountedUseResult(MountedUseKind.MountedOnly, "polearm_couch", false),
                new FakeLabels());

            AssertEqual("MOUNT (COUCH)", value, "value");
        }

        private static ItemUsageInfo Usage(
            string setId,
            bool requiresMount = false,
            bool requiresNoMount = false,
            bool requiresNoShield = false)
        {
            return new ItemUsageInfo(setId, requiresMount, requiresNoMount, requiresNoShield);
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new Exception(message);
            }
        }

        private static void AssertEqual<T>(T expected, T actual, string message)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
            {
                throw new Exception(message + ": expected " + expected + ", got " + actual);
            }
        }

        private sealed class FakeLabels : IMountedTooltipLabels
        {
            public string Yes
            {
                get { return "YES"; }
            }

            public string No
            {
                get { return "NO"; }
            }

            public string FootOnly
            {
                get { return "FOOT"; }
            }

            public string MountedOnly
            {
                get { return "MOUNT"; }
            }

            public string NoShield
            {
                get { return "NOSHIELD"; }
            }

            public string Reason(string usageSetId)
            {
                switch (usageSetId)
                {
                    case "polearm_pike":
                        return "PIKE";
                    case "polearm_couch":
                        return "COUCH";
                    default:
                        return null;
                }
            }
        }
    }
}
